using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using BattleShip.Application.Interfaces;
using BattleShip.Infrastructure;
using Microsoft.Data.SqlClient;

namespace BattleShip.Wpf.Services
{
    /// <summary>
    /// Luồng quên mật khẩu kết nối SQL Server (dbo.PasswordResetTokens).
    /// Nếu appsettings(.Development).json có mục Smtp hợp lệ thì gửi email thật;
    /// ngược lại hoạt động ở chế độ local/demo và hiển thị mã xác minh để kiểm thử đầy đủ luồng.
    /// </summary>
    public sealed class SqlPasswordRecoveryService : IPasswordRecoveryService
    {
        private const string DbUnavailableMessage = "Cannot connect to the database. Check that SQL Server is running.";

        private readonly IUserRepository _users;

        public SqlPasswordRecoveryService(IUserRepository users)
        {
            _users = users;
        }

        public AuthResult SendVerificationCode(string email)
        {
            try
            {
                var result = Task.Run(() => _users.CreatePasswordResetCodeAsync(email)).GetAwaiter().GetResult();
                if (!result.Success || string.IsNullOrEmpty(result.VerificationCode))
                {
                    return new AuthResult(false, result.Message);
                }

                var smtp = DatabaseConfig.LoadSmtpSettings();
                if (smtp is not null)
                {
                    SendEmail(smtp, email.Trim(), result.VerificationCode);
                    return new AuthResult(
                        true,
                        $"Verification code sent to {email.Trim()} (valid for {UserRepository.ResetCodeLifetimeMinutes} minutes).");
                }

                return new AuthResult(
                    true,
                    $"Verification code (local mode): {result.VerificationCode} (valid for {UserRepository.ResetCodeLifetimeMinutes} minutes).");
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
                return new AuthResult(false, DbUnavailableMessage);
            }
            catch (SmtpException ex)
            {
                Trace.TraceError(ex.ToString());
                return new AuthResult(false, "Could not send verification email. Check your SMTP settings.");
            }
        }

        public AuthResult ResetPassword(string email, string verificationCode, string newPassword)
        {
            try
            {
                var result = Task.Run(() => _users.ResetPasswordAsync(email, verificationCode, newPassword))
                    .GetAwaiter()
                    .GetResult();
                return new AuthResult(result.Success, result.Message);
            }
            catch (SqlException ex)
            {
                Trace.TraceError(ex.ToString());
                return new AuthResult(false, DbUnavailableMessage);
            }
        }

        private static void SendEmail(SmtpSettings smtp, string toEmail, string verificationCode)
        {
            using var message = new MailMessage(smtp.From, toEmail)
            {
                Subject = "BattleShip - Password Reset Verification Code",
                Body = $"Your BattleShip password reset code is: {verificationCode}\n\n"
                     + $"This code expires in {UserRepository.ResetCodeLifetimeMinutes} minutes. "
                     + "If you did not request a password reset, you can ignore this email.",
            };

            using var client = new SmtpClient(smtp.Host, smtp.Port)
            {
                EnableSsl = smtp.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
            };

            if (!string.IsNullOrWhiteSpace(smtp.Username))
            {
                client.Credentials = new NetworkCredential(smtp.Username, smtp.Password ?? string.Empty);
            }

            client.Send(message);
        }
    }
}
