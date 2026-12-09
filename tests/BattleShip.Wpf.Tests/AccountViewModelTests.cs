using System.IO;
using BattleShip.Wpf.Helpers;
using BattleShip.Wpf.Services;
using BattleShip.Wpf.ViewModels;
using Xunit;

namespace BattleShip.Wpf.Tests;

/// <summary>Các test này đổi service dùng chung trong AppServices nên nằm chung một class để chạy tuần tự.</summary>
public sealed class AccountViewModelTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("battleship-tests-").FullName;
    private readonly string _originalDirectory = RememberedUsernameStore.BaseDirectory;
    private readonly IAuthService _originalAuth = AppServices.Auth;
    private readonly IPasswordRecoveryService _originalRecovery = AppServices.PasswordRecovery;
    private readonly FakeAuth _auth = new();
    private readonly FakeRecovery _recovery = new();
    private readonly NavigationStore _navigation = new();

    public AccountViewModelTests()
    {
        RememberedUsernameStore.BaseDirectory = _directory;
        AppServices.Auth = _auth;
        AppServices.PasswordRecovery = _recovery;
    }

    public void Dispose()
    {
        RememberedUsernameStore.BaseDirectory = _originalDirectory;
        AppServices.Auth = _originalAuth;
        AppServices.PasswordRecovery = _originalRecovery;
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void SignUpSendsTheEmailToTheAuthService()
    {
        var signUp = new SignUpViewModel(_navigation)
        {
            Username = "player",
            Email = " player@example.test ",
            Password = "test-password",
            ConfirmPassword = "test-password",
            AgreeTerms = true,
        };

        signUp.SignUpCommand.Execute(null);

        Assert.Equal("player@example.test", _auth.RegisteredEmail);
    }

    [Fact]
    public void ForgotPasswordUsesTheRealServiceAndShowsItsNotice()
    {
        new LoginViewModel(_navigation).ForgotPasswordCommand.Execute(null);
        var forgot = Assert.IsType<ForgotPasswordViewModel>(_navigation.CurrentViewModel);
        forgot.Email = "player@example.test";

        forgot.SendResetLinkCommand.Execute(null);

        var reset = Assert.IsType<ResetPasswordViewModel>(_navigation.CurrentViewModel);
        Assert.Equal(FakeRecovery.Notice, reset.Message);
    }

    [Fact]
    public void RememberMeLogsInAgainWithTheSavedTokenAndNoPassword()
    {
        var first = new LoginViewModel(_navigation) { Username = "player", Password = "test-password", RememberMe = true };
        first.LoginCommand.Execute(null);

        var second = new LoginViewModel(_navigation);
        second.LoginCommand.Execute(null);

        Assert.Equal("player", second.Username);
        Assert.Equal(FakeAuth.Token, _auth.UsedToken);
        Assert.IsType<MainMenuViewModel>(_navigation.CurrentViewModel);
    }

    private sealed class FakeAuth : IAuthService
    {
        public const string Token = "test-token";

        public string? RegisteredEmail { get; private set; }

        public string? UsedToken { get; private set; }

        public AuthResult Login(string usernameOrEmail, string password) => new(true, "ok");

        public AuthResult Register(string username, string email, string password)
        {
            RegisteredEmail = email;
            return new AuthResult(true, "ok");
        }

        public AuthResult LoginWithRememberToken(string usernameOrEmail, string token)
        {
            UsedToken = token;
            return new AuthResult(true, "ok");
        }

        public string? CreateRememberToken() => Token;

        public void RevokeRememberToken(string token)
        {
        }
    }

    private sealed class FakeRecovery : IPasswordRecoveryService
    {
        public const string Notice = "Verification code (local mode): 000000";

        public AuthResult SendVerificationCode(string email) => new(true, Notice);

        public AuthResult ResetPassword(string email, string verificationCode, string newPassword) => new(true, "ok");
    }
}
