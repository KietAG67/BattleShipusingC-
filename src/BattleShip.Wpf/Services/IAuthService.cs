namespace BattleShip.Wpf.Services
{
    public sealed record AuthResult(bool Success, string Message);

    /// <summary>
    /// Giao diện đăng nhập, đăng ký và duy trì phiên (Remember me) mà LoginViewModel / SignUpViewModel cần.
    /// </summary>
    public interface IAuthService
    {
        AuthResult Login(string usernameOrEmail, string password);

        AuthResult Register(string username, string email, string password);

        AuthResult LoginWithRememberToken(string usernameOrEmail, string token);

        string? CreateRememberToken();

        void RevokeRememberToken(string token);
    }
}
