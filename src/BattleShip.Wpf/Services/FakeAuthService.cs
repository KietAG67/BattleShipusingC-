using System.Security.Cryptography;
using System.Text;

namespace BattleShip.Wpf.Services
{
    /// <summary>
    /// DỮ LIỆU GIẢ (lưu trong RAM) dùng cho kiểm thử offline không cần SQL Server.
    /// Mặc định ứng dụng dùng SqlAuthService trong AppServices.
    /// </summary>
    public sealed class FakeAuthService : IAuthService
    {
        private const int MinUsernameLength = 3;
        private const int MaxUsernameLength = 50;
        private const int MinPasswordLength = 6;

        private sealed record FakeUser(string Username, string Email, string PasswordHash);

        private readonly Dictionary<string, FakeUser> _users = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _rememberTokens = new(StringComparer.Ordinal);
        private string? _currentUsername;

        public AuthResult Login(string usernameOrEmail, string password)
        {
            if (string.IsNullOrWhiteSpace(usernameOrEmail) || string.IsNullOrEmpty(password))
            {
                return new AuthResult(false, "Please enter your username and password.");
            }

            var user = FindUser(usernameOrEmail.Trim());
            if (user is null || user.PasswordHash != Hash(password))
            {
                _currentUsername = null;
                return new AuthResult(false, "Incorrect username or password.");
            }

            _currentUsername = user.Username;
            return new AuthResult(true, "Login successful.");
        }

        public AuthResult Register(string username, string email, string password)
        {
            var name = username?.Trim() ?? string.Empty;
            var normalizedEmail = email?.Trim().ToLowerInvariant() ?? string.Empty;

            if (name.Length < MinUsernameLength || name.Length > MaxUsernameLength)
            {
                return new AuthResult(false, $"Username must be {MinUsernameLength}-{MaxUsernameLength} characters.");
            }

            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            {
                return new AuthResult(false, $"Password must be at least {MinPasswordLength} characters.");
            }

            if (_users.ContainsKey(name))
            {
                return new AuthResult(false, "This username is already taken.");
            }

            if (normalizedEmail.Length > 0 && _users.Values.Any(u => u.Email.Equals(normalizedEmail, StringComparison.OrdinalIgnoreCase)))
            {
                return new AuthResult(false, "This email address is already registered.");
            }

            _users[name] = new FakeUser(name, normalizedEmail, Hash(password));
            return new AuthResult(true, "Account created! Press LOGIN to continue.");
        }

        public AuthResult LoginWithRememberToken(string usernameOrEmail, string token)
        {
            var user = FindUser(usernameOrEmail?.Trim() ?? string.Empty);
            if (user is null || string.IsNullOrWhiteSpace(token) ||
                !_rememberTokens.TryGetValue(token, out var owner) ||
                !owner.Equals(user.Username, StringComparison.OrdinalIgnoreCase))
            {
                return new AuthResult(false, "Saved session has expired. Please enter your password.");
            }

            _currentUsername = user.Username;
            return new AuthResult(true, "Login successful.");
        }

        public string? CreateRememberToken()
        {
            if (string.IsNullOrEmpty(_currentUsername))
            {
                return null;
            }

            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            _rememberTokens[token] = _currentUsername;
            return token;
        }

        public void RevokeRememberToken(string token)
        {
            if (!string.IsNullOrWhiteSpace(token))
            {
                _rememberTokens.Remove(token);
            }
        }

        private FakeUser? FindUser(string identifier)
        {
            if (_users.TryGetValue(identifier, out var byName))
            {
                return byName;
            }

            return _users.Values.FirstOrDefault(u =>
                u.Email.Length > 0 && u.Email.Equals(identifier, StringComparison.OrdinalIgnoreCase));
        }

        private static string Hash(string password)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
    }
}
