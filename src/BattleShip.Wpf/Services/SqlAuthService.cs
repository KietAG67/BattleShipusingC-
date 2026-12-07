using System.Diagnostics;
using BattleShip.Application.Interfaces;
using Microsoft.Data.SqlClient;

namespace BattleShip.Wpf.Services
{
    /// <summary>
    /// Đăng nhập/đăng ký và duy trì phiên (Remember me) bằng SQL Server (UserRepository, mật khẩu được hash).
    /// Lỗi kết nối được báo lại cho người dùng thay vì làm app crash.
    /// </summary>
    public sealed class SqlAuthService : IAuthService
    {
        private const string DbUnavailableMessage = "Cannot connect to the database. Check that SQL Server is running.";

        private readonly IUserRepository _users;

        public SqlAuthService(IUserRepository users)
        {
            _users = users;
        }

        /// <summary>Id người dùng đang đăng nhập; null khi chưa đăng nhập.</summary>
        public int? CurrentUserId { get; private set; }

        public AuthResult Login(string usernameOrEmail, string password)
        {
            var result = RunAuth(() => _users.LoginAsync(usernameOrEmail, password));
            CurrentUserId = result.Success ? result.User?.Id : null;
            return new AuthResult(result.Success, result.Message);
        }

        public AuthResult Register(string username, string email, string password)
        {
            var result = RunAuth(() => _users.RegisterAsync(username, email, password));
            return new AuthResult(result.Success, result.Message);
        }

        public AuthResult LoginWithRememberToken(string usernameOrEmail, string token)
        {
            var result = RunAuth(() => _users.LoginWithRememberTokenAsync(usernameOrEmail, token));
            CurrentUserId = result.Success ? result.User?.Id : null;
            return new AuthResult(result.Success, result.Message);
        }

        public string? CreateRememberToken()
        {
            if (CurrentUserId is not int userId)
            {
                return null;
            }

            try
            {
                var session = Task.Run(() => _users.CreateRememberTokenAsync(userId)).GetAwaiter().GetResult();
                return session.Success ? session.Token : null;
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
                return null;
            }
        }

        public void RevokeRememberToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            try
            {
                Task.Run(() => _users.RevokeRememberTokenAsync(token)).GetAwaiter().GetResult();
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
            }
        }

        private static BattleShip.Application.Interfaces.AuthResult RunAuth(
            Func<Task<BattleShip.Application.Interfaces.AuthResult>> action)
        {
            try
            {
                return Task.Run(action).GetAwaiter().GetResult();
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
                return new BattleShip.Application.Interfaces.AuthResult(false, DbUnavailableMessage);
            }
        }
    }
}
