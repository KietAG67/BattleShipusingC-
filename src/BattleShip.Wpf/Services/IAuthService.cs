namespace BattleShip.Wpf.Services
{
    /// <param name="IsUnavailable">True khi không hỏi được database, khác với việc bị từ chối.</param>
    public sealed record AuthResult(bool Success, string Message, bool IsUnavailable = false);

    /// <summary>
    /// Giao diện đăng nhập, đăng ký và duy trì phiên (Remember me) mà LoginViewModel / SignUpViewModel cần.
    /// </summary>
    public interface IAuthService
    {
        Task<AuthResult> LoginAsync(string usernameOrEmail, string password);

        Task<AuthResult> RegisterAsync(string username, string email, string password);

        Task<AuthResult> LoginWithRememberTokenAsync(string usernameOrEmail, string token);

        Task<string?> CreateRememberTokenAsync();

        Task RevokeRememberTokenAsync(string token);
    }
}
