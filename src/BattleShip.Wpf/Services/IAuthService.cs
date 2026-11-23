namespace BattleShip.Wpf.Services
{
    public sealed record AuthResult(bool Success, string Message);

<<<<<<< HEAD
    
=======
    /// <summary>
    /// Giao diện đăng nhập/đăng ký mà LoginViewModel cần.
    /// Phần SQL Server là của Sỹ; trong lúc chờ, WPF dùng FakeAuthService (lưu trong RAM).
    /// </summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
    public interface IAuthService
    {
        AuthResult Login(string username, string password);

        AuthResult Register(string username, string password);
    }
}
