namespace BattleShip.Wpf.Services
{
    /// <summary>
    /// Luồng quên mật khẩu: tạo mã xác minh (lưu hash trong dbo.PasswordResetTokens) rồi đặt lại mật khẩu.
    /// Mặc định dùng SqlPasswordRecoveryService qua AppServices.PasswordRecovery.
    /// </summary>
    public interface IPasswordRecoveryService
    {
        AuthResult SendVerificationCode(string email);

        AuthResult ResetPassword(string email, string verificationCode, string newPassword);
    }
}
