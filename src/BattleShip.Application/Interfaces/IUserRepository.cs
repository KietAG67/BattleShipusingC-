namespace BattleShip.Application.Interfaces;

public sealed record UserRecord(
    int Id,
    string Username,
    string PasswordHash,
    DateTime CreatedAtUtc,
    string? Email = null);

public sealed record AuthResult(
    bool Success,
    string Message,
    UserRecord? User = null);

public sealed record PasswordResetCodeResult(
    bool Success,
    string Message,
    string? VerificationCode = null,
    DateTime? ExpiresAtUtc = null);

public sealed record RememberSessionResult(
    bool Success,
    string Message,
    UserRecord? User = null,
    string? Token = null,
    DateTime? ExpiresAtUtc = null);

public interface IUserRepository
{
    Task<UserRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<UserRecord?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<UserRecord?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<int> CreateAsync(
        string username,
        string passwordHash,
        DateTime createdAtUtc,
        string? email = null,
        CancellationToken cancellationToken = default);

    Task<AuthResult> RegisterAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthResult> RegisterAsync(
        string username,
        string? email,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthResult> LoginAsync(
        string usernameOrEmail,
        string password,
        CancellationToken cancellationToken = default);

    Task<PasswordResetCodeResult> CreatePasswordResetCodeAsync(
        string email,
        CancellationToken cancellationToken = default);

    Task<AuthResult> ResetPasswordAsync(
        string email,
        string verificationCode,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<RememberSessionResult> CreateRememberTokenAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<AuthResult> LoginWithRememberTokenAsync(
        string usernameOrEmail,
        string token,
        CancellationToken cancellationToken = default);

    Task RevokeRememberTokenAsync(
        string token,
        CancellationToken cancellationToken = default);
}
