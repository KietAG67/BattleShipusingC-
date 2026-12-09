using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BattleShip.Application.Interfaces;
using Microsoft.Data.SqlClient;

namespace BattleShip.Infrastructure;

public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;
    private const string Prefix = "v1";

    public static string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        Span<byte> salt = stackalloc byte[SaltSize];
        RandomNumberGenerator.Fill(salt);

        Span<byte> hash = stackalloc byte[KeySize];
        Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password),
            salt,
            hash,
            Iterations,
            HashAlgorithmName.SHA256);

        return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(storedHash))
            return false;

        var parts = storedHash.Split('$');
        if (parts.Length == 4 && parts[0] == Prefix && int.TryParse(parts[1], out var iterations))
        {
            byte[] salt;
            byte[] expectedHash;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expectedHash = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        // Hỗ trợ tương thích ngược với SHA-256 hex (nếu có dữ liệu cũ)
        var legacyHex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(legacyHex),
            Encoding.UTF8.GetBytes(storedHash));
    }

    public static string HashToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));
    }

    public static string GenerateRememberToken()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public static string GenerateVerificationCode() =>
        RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString("D6");
}

public sealed record SmtpSettings(
    string Host,
    int Port,
    bool EnableSsl,
    string? Username,
    string? Password,
    string From);

public static class DatabaseConfig
{
    public const string DefaultConnectionString =
        "Server=.\\SQLEXPRESS;Database=BattleShipDb;Trusted_Connection=True;TrustServerCertificate=True;";

    public static string LoadConnectionString(string? basePath = null)
    {
        var targetFile = ResolveSettingsFile(basePath);
        if (targetFile is null)
            return DefaultConnectionString;

        using var stream = File.OpenRead(targetFile);
        using var document = JsonDocument.Parse(stream);
        if (document.RootElement.TryGetProperty("ConnectionStrings", out var connSection) &&
            connSection.TryGetProperty("BattleShip", out var connElement) &&
            connElement.GetString() is { Length: > 0 } connectionString)
        {
            return connectionString;
        }

        return DefaultConnectionString;
    }

    public static SmtpSettings? LoadSmtpSettings(string? basePath = null)
    {
        var targetFile = ResolveSettingsFile(basePath);
        if (targetFile is null)
            return null;

        using var stream = File.OpenRead(targetFile);
        using var document = JsonDocument.Parse(stream);
        if (!document.RootElement.TryGetProperty("Smtp", out var smtp))
            return null;

        var host = smtp.TryGetProperty("Host", out var hostEl) ? hostEl.GetString() : null;
        var from = smtp.TryGetProperty("From", out var fromEl) ? fromEl.GetString() : null;
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            return null;

        var port = smtp.TryGetProperty("Port", out var portEl) && portEl.TryGetInt32(out var parsedPort)
            ? parsedPort
            : 587;
        var enableSsl = !smtp.TryGetProperty("EnableSsl", out var sslEl) || sslEl.GetBoolean();
        var username = smtp.TryGetProperty("Username", out var userEl) ? userEl.GetString() : null;
        var password = smtp.TryGetProperty("Password", out var passEl) ? passEl.GetString() : null;

        return new SmtpSettings(host.Trim(), port, enableSsl, username, password, from.Trim());
    }

    private static string? ResolveSettingsFile(string? basePath)
    {
        var directory = basePath ?? AppContext.BaseDirectory;
        var devSettings = Path.Combine(directory, "appsettings.Development.json");
        var appSettings = Path.Combine(directory, "appsettings.json");

        if (File.Exists(devSettings))
            return devSettings;

        return File.Exists(appSettings) ? appSettings : null;
    }
}

public sealed class UserRepository : IUserRepository
{
    public const int MinUsernameLength = 3;
    public const int MaxUsernameLength = 50;
    public const int MaxEmailLength = 255;
    public const int MinPasswordLength = 6;
    public const int ResetCodeLifetimeMinutes = 15;
    public const int MaxResetCodeAttempts = 5;
    public const int RememberTokenLifetimeDays = 30;

    private static readonly Regex EmailPattern = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    private readonly string _connectionString;

    public UserRepository(string? connectionString = null)
    {
        _connectionString = string.IsNullOrWhiteSpace(connectionString)
            ? DatabaseConfig.LoadConnectionString()
            : connectionString;
    }

    public async Task<UserRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, Username, PasswordHash, CreatedAt, Email
            FROM dbo.Users
            WHERE Id = @Id;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return MapUser(reader);
    }

    public async Task<UserRecord?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            return null;

        const string sql = """
            SELECT Id, Username, PasswordHash, CreatedAt, Email
            FROM dbo.Users
            WHERE Username = @Username;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, MaxUsernameLength)
        {
            Value = username.Trim()
        });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return MapUser(reader);
    }

    public async Task<UserRecord?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        const string sql = """
            SELECT Id, Username, PasswordHash, CreatedAt, Email
            FROM dbo.Users
            WHERE Email = @Email;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, MaxEmailLength)
        {
            Value = NormalizeEmail(email)
        });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return MapUser(reader);
    }

    public async Task<int> CreateAsync(
        string username,
        string passwordHash,
        DateTime createdAtUtc,
        string? email = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        const string sql = """
            INSERT INTO dbo.Users (Username, Email, PasswordHash, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Username, @Email, @PasswordHash, @CreatedAt);
            """;

        var utcTime = NormalizeUtc(createdAtUtc);
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : NormalizeEmail(email);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, MaxUsernameLength)
        {
            Value = username.Trim()
        });
        command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, MaxEmailLength)
        {
            Value = (object?)normalizedEmail ?? DBNull.Value
        });
        command.Parameters.Add(new SqlParameter("@PasswordHash", SqlDbType.NVarChar, 255)
        {
            Value = passwordHash
        });
        command.Parameters.Add(new SqlParameter("@CreatedAt", SqlDbType.DateTime2)
        {
            Value = utcTime
        });

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public Task<AuthResult> RegisterAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default) =>
        RegisterAsync(username, email: null, password, cancellationToken);

    public async Task<AuthResult> RegisterAsync(
        string username,
        string? email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var trimmedUsername = username?.Trim() ?? string.Empty;
        if (trimmedUsername.Length < MinUsernameLength || trimmedUsername.Length > MaxUsernameLength)
        {
            return new AuthResult(
                false,
                $"Username must be {MinUsernameLength}-{MaxUsernameLength} characters.");
        }

        string? normalizedEmail = null;
        if (!string.IsNullOrWhiteSpace(email))
        {
            normalizedEmail = NormalizeEmail(email);
            if (normalizedEmail.Length > MaxEmailLength || !EmailPattern.IsMatch(normalizedEmail))
            {
                return new AuthResult(false, "Please enter a valid email address.");
            }
        }

        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            return new AuthResult(
                false,
                $"Password must be at least {MinPasswordLength} characters.");
        }

        var existingUsername = await GetByUsernameAsync(trimmedUsername, cancellationToken);
        if (existingUsername is not null)
        {
            return new AuthResult(false, "This username is already taken.");
        }

        if (normalizedEmail is not null)
        {
            var existingEmail = await GetByEmailAsync(normalizedEmail, cancellationToken);
            if (existingEmail is not null)
            {
                return new AuthResult(false, "This email address is already registered.");
            }
        }

        var passwordHash = PasswordHasher.Hash(password);
        var createdAtUtc = DateTime.UtcNow;
        var userId = await CreateAsync(trimmedUsername, passwordHash, createdAtUtc, normalizedEmail, cancellationToken);
        var user = new UserRecord(userId, trimmedUsername, passwordHash, createdAtUtc, normalizedEmail);

        return new AuthResult(true, "Account created! Please log in.", user);
    }

    public async Task<AuthResult> LoginAsync(
        string usernameOrEmail,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrEmpty(password))
        {
            return new AuthResult(false, "Please enter your username and password.");
        }

        var identifier = usernameOrEmail.Trim();
        var user = await GetByUsernameOrEmailAsync(identifier, cancellationToken);
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            return new AuthResult(false, "Incorrect username or password.");
        }

        return new AuthResult(true, "Login successful.", user);
    }

    public async Task<PasswordResetCodeResult> CreatePasswordResetCodeAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new PasswordResetCodeResult(false, "Please enter a valid email address.");
        }

        var normalizedEmail = NormalizeEmail(email);
        if (!EmailPattern.IsMatch(normalizedEmail))
        {
            return new PasswordResetCodeResult(false, "Please enter a valid email address.");
        }

        var user = await GetByEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
        {
            return new PasswordResetCodeResult(false, "No account found with this email address.");
        }

        var code = PasswordHasher.GenerateVerificationCode();
        var codeHash = PasswordHasher.Hash(code);
        var nowUtc = DateTime.UtcNow;
        var expiresAtUtc = nowUtc.AddMinutes(ResetCodeLifetimeMinutes);

        const string invalidateOldSql = """
            UPDATE dbo.PasswordResetTokens
            SET UsedAt = @NowUtc
            WHERE UserId = @UserId AND UsedAt IS NULL;
            """;

        const string insertTokenSql = """
            INSERT INTO dbo.PasswordResetTokens (UserId, CodeHash, ExpiresAt, UsedAt, CreatedAt)
            VALUES (@UserId, @CodeHash, @ExpiresAt, NULL, @CreatedAt);
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await using (var invalidateCommand = new SqlCommand(invalidateOldSql, connection, transaction))
            {
                invalidateCommand.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });
                invalidateCommand.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = user.Id });
                await invalidateCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var insertCommand = new SqlCommand(insertTokenSql, connection, transaction))
            {
                insertCommand.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = user.Id });
                insertCommand.Parameters.Add(new SqlParameter("@CodeHash", SqlDbType.NVarChar, 255) { Value = codeHash });
                insertCommand.Parameters.Add(new SqlParameter("@ExpiresAt", SqlDbType.DateTime2) { Value = expiresAtUtc });
                insertCommand.Parameters.Add(new SqlParameter("@CreatedAt", SqlDbType.DateTime2) { Value = nowUtc });
                await insertCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return new PasswordResetCodeResult(true, "Verification code created.", code, expiresAtUtc);
    }

    public async Task<AuthResult> ResetPasswordAsync(
        string email,
        string verificationCode,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return new AuthResult(false, "Please enter a valid email address.");
        }

        var trimmedCode = verificationCode?.Trim() ?? string.Empty;
        if (trimmedCode.Length == 0)
        {
            return new AuthResult(false, "Please enter the verification code.");
        }

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < MinPasswordLength)
        {
            return new AuthResult(false, $"Password must be at least {MinPasswordLength} characters.");
        }

        var user = await GetByEmailAsync(email, cancellationToken);
        if (user is null)
        {
            return new AuthResult(false, "No account found with this email address.");
        }

        var nowUtc = DateTime.UtcNow;

        const string findLatestTokenSql = """
            SELECT TOP (1) Id, CodeHash, FailedAttempts
            FROM dbo.PasswordResetTokens WITH (UPDLOCK)
            WHERE UserId = @UserId
              AND UsedAt IS NULL
              AND ExpiresAt > @NowUtc
            ORDER BY CreatedAt DESC, Id DESC;
            """;

        const string updatePasswordSql = """
            UPDATE dbo.Users
            SET PasswordHash = @PasswordHash
            WHERE Id = @UserId;
            """;

        const string markUsedSql = """
            UPDATE dbo.PasswordResetTokens
            SET UsedAt = @NowUtc
            WHERE Id = @TokenId;
            """;

        const string recordFailureSql = """
            UPDATE dbo.PasswordResetTokens
            SET FailedAttempts = FailedAttempts + 1,
                UsedAt = CASE WHEN FailedAttempts + 1 >= @MaxAttempts THEN @NowUtc ELSE NULL END
            WHERE Id = @TokenId;
            """;

        const string revokeRememberTokensSql = """
            UPDATE dbo.UserRememberTokens
            SET RevokedAt = @NowUtc
            WHERE UserId = @UserId AND RevokedAt IS NULL;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            long? tokenId = null;
            var storedCodeHash = string.Empty;
            var failedAttempts = 0;

            await using (var findCommand = new SqlCommand(findLatestTokenSql, connection, transaction))
            {
                findCommand.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = user.Id });
                findCommand.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });

                await using var reader = await findCommand.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    tokenId = reader.GetInt64(0);
                    storedCodeHash = reader.GetString(1);
                    failedAttempts = reader.GetInt32(2);
                }
            }

            // Chỉ rollback sau khi reader đã đóng, nếu không SqlClient ném InvalidOperationException.
            if (tokenId is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new AuthResult(false, "Verification code has expired or does not exist. Request a new code.");
            }

            if (!PasswordHasher.Verify(trimmedCode, storedCodeHash))
            {
                await using (var failureCommand = new SqlCommand(recordFailureSql, connection, transaction))
                {
                    failureCommand.Parameters.Add(new SqlParameter("@MaxAttempts", SqlDbType.Int) { Value = MaxResetCodeAttempts });
                    failureCommand.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });
                    failureCommand.Parameters.Add(new SqlParameter("@TokenId", SqlDbType.BigInt) { Value = tokenId });
                    await failureCommand.ExecuteNonQueryAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
                return new AuthResult(
                    false,
                    failedAttempts + 1 >= MaxResetCodeAttempts
                        ? "Too many wrong codes. Request a new code."
                        : "Invalid verification code.");
            }

            var newPasswordHash = PasswordHasher.Hash(newPassword);

            await using (var updatePasswordCommand = new SqlCommand(updatePasswordSql, connection, transaction))
            {
                updatePasswordCommand.Parameters.Add(new SqlParameter("@PasswordHash", SqlDbType.NVarChar, 255) { Value = newPasswordHash });
                updatePasswordCommand.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = user.Id });
                await updatePasswordCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var markUsedCommand = new SqlCommand(markUsedSql, connection, transaction))
            {
                markUsedCommand.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });
                markUsedCommand.Parameters.Add(new SqlParameter("@TokenId", SqlDbType.BigInt) { Value = tokenId });
                await markUsedCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var revokeCommand = new SqlCommand(revokeRememberTokensSql, connection, transaction))
            {
                revokeCommand.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });
                revokeCommand.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = user.Id });
                await revokeCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return new AuthResult(true, "Password changed. Please log in with your new password.", user with { PasswordHash = newPasswordHash });
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<RememberSessionResult> CreateRememberTokenAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var token = PasswordHasher.GenerateRememberToken();
        var tokenHash = PasswordHasher.HashToken(token);
        var nowUtc = DateTime.UtcNow;
        var expiresAtUtc = nowUtc.AddDays(RememberTokenLifetimeDays);

        const string insertSql = """
            INSERT INTO dbo.UserRememberTokens (UserId, TokenHash, ExpiresAt, RevokedAt, CreatedAt)
            VALUES (@UserId, @TokenHash, @ExpiresAt, NULL, @CreatedAt);
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(insertSql, connection);
        command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
        command.Parameters.Add(new SqlParameter("@TokenHash", SqlDbType.NVarChar, 128) { Value = tokenHash });
        command.Parameters.Add(new SqlParameter("@ExpiresAt", SqlDbType.DateTime2) { Value = expiresAtUtc });
        command.Parameters.Add(new SqlParameter("@CreatedAt", SqlDbType.DateTime2) { Value = nowUtc });

        await command.ExecuteNonQueryAsync(cancellationToken);
        return new RememberSessionResult(true, "Remember-me session saved.", User: null, Token: token, ExpiresAtUtc: expiresAtUtc);
    }

    public async Task<AuthResult> LoginWithRememberTokenAsync(
        string usernameOrEmail,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrWhiteSpace(token))
        {
            return new AuthResult(false, "Saved session is invalid. Please enter your password.");
        }

        var identifier = usernameOrEmail.Trim();
        var normalizedEmail = NormalizeEmail(identifier);
        var tokenHash = PasswordHasher.HashToken(token);
        var nowUtc = DateTime.UtcNow;

        const string sql = """
            SELECT TOP (1) u.Id, u.Username, u.PasswordHash, u.CreatedAt, u.Email
            FROM dbo.UserRememberTokens t
            INNER JOIN dbo.Users u ON u.Id = t.UserId
            WHERE t.TokenHash = @TokenHash
              AND t.RevokedAt IS NULL
              AND t.ExpiresAt > @NowUtc
              AND (u.Username = @Username OR u.Email = @Email);
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@TokenHash", SqlDbType.NVarChar, 128) { Value = tokenHash });
        command.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = nowUtc });
        command.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, MaxUsernameLength) { Value = identifier });
        command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, MaxEmailLength) { Value = normalizedEmail });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return new AuthResult(false, "Saved session has expired. Please enter your password.");
        }

        return new AuthResult(true, "Login successful.", MapUser(reader));
    }

    public async Task RevokeRememberTokenAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return;

        const string sql = """
            UPDATE dbo.UserRememberTokens
            SET RevokedAt = @NowUtc
            WHERE TokenHash = @TokenHash AND RevokedAt IS NULL;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@NowUtc", SqlDbType.DateTime2) { Value = DateTime.UtcNow });
        command.Parameters.Add(new SqlParameter("@TokenHash", SqlDbType.NVarChar, 128) { Value = PasswordHasher.HashToken(token) });

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<UserRecord?> GetByUsernameOrEmailAsync(string identifier, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT TOP (1) Id, Username, PasswordHash, CreatedAt, Email
            FROM dbo.Users
            WHERE Username = @Username OR Email = @Email;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Username", SqlDbType.NVarChar, MaxUsernameLength)
        {
            Value = identifier
        });
        command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, MaxEmailLength)
        {
            Value = NormalizeEmail(identifier)
        });

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return MapUser(reader);
    }

    private static UserRecord MapUser(SqlDataReader reader)
    {
        var id = reader.GetInt32(0);
        var username = reader.GetString(1);
        var passwordHash = reader.GetString(2);
        var createdAt = DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc);
        var email = reader.IsDBNull(4) ? null : reader.GetString(4);
        return new UserRecord(id, username, passwordHash, createdAt, email);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
}
