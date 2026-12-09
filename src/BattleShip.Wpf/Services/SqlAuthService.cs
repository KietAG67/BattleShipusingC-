using System.Diagnostics;
using BattleShip.Application.Interfaces;
using Microsoft.Data.SqlClient;
using RepositoryResult = BattleShip.Application.Interfaces.AuthResult;

namespace BattleShip.Wpf.Services
{
    /// <summary>
    /// Đăng nhập/đăng ký và duy trì phiên (Remember me) bằng SQL Server (UserRepository, mật khẩu được hash).
    /// Truy vấn chạy trên luồng nền; lỗi kết nối được báo lại cho người dùng thay vì làm app crash.
    /// </summary>
    public sealed class SqlAuthService : IAuthService
    {
        private readonly IUserRepository _users;

        public SqlAuthService(IUserRepository users)
        {
            _users = users;
        }

        /// <summary>Id người dùng đang đăng nhập; null khi chưa đăng nhập.</summary>
        public int? CurrentUserId { get; private set; }

        public async Task<AuthResult> LoginAsync(string usernameOrEmail, string password)
        {
            var (result, user) = await RunAsync(() => _users.LoginAsync(usernameOrEmail, password));
            CurrentUserId = user?.Id;
            return result;
        }

        public async Task<AuthResult> RegisterAsync(string username, string email, string password)
        {
            var (result, _) = await RunAsync(() => _users.RegisterAsync(username, email, password));
            return result;
        }

        public async Task<AuthResult> LoginWithRememberTokenAsync(string usernameOrEmail, string token)
        {
            var (result, user) = await RunAsync(() => _users.LoginWithRememberTokenAsync(usernameOrEmail, token));
            CurrentUserId = user?.Id;
            return result;
        }

        public async Task<string?> CreateRememberTokenAsync()
        {
            if (CurrentUserId is not int userId)
            {
                return null;
            }

            try
            {
                var session = await Task.Run(() => _users.CreateRememberTokenAsync(userId));
                return session.Success ? session.Token : null;
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
                return null;
            }
        }

        public async Task RevokeRememberTokenAsync(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            try
            {
                await Task.Run(() => _users.RevokeRememberTokenAsync(token));
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
            }
        }

        private static async Task<(AuthResult Result, UserRecord? User)> RunAsync(Func<Task<RepositoryResult>> action)
        {
            try
            {
                var result = await Task.Run(action);
                return (new AuthResult(result.Success, result.Message), result.Success ? result.User : null);
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
                return (new AuthResult(false, DatabaseErrors.Describe(ex), IsUnavailable: true), null);
            }
        }
    }
}
