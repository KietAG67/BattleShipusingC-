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

    [Fact]
    public void LoginButtonsAreLockedWhileWaitingForTheDatabase()
    {
        _auth.PendingLogin = new TaskCompletionSource<AuthResult>();
        var login = new LoginViewModel(_navigation) { Username = "player", Password = "test-password" };

        login.LoginCommand.Execute(null);

        Assert.False(login.LoginCommand.CanExecute(null));
        Assert.False(login.SignUpCommand.CanExecute(null));
        Assert.Null(_navigation.CurrentViewModel);

        // xunit chờ lệnh async void xong mới kết thúc test, nên phải trả lời nốt yêu cầu đang treo.
        _auth.PendingLogin.SetResult(new AuthResult(false, "wrong password"));
        Assert.True(login.LoginCommand.CanExecute(null));
    }

    [Fact]
    public void AConnectionFailureKeepsTheRememberedSession()
    {
        RememberedUsernameStore.SaveSession("player", FakeAuth.Token);
        _auth.TokenResult = new AuthResult(false, "offline", IsUnavailable: true);

        new LoginViewModel(_navigation).LoginCommand.Execute(null);

        Assert.Equal(FakeAuth.Token, RememberedUsernameStore.LoadSession()?.RememberToken);
    }

    private sealed class FakeAuth : IAuthService
    {
        public const string Token = "test-token";

        public string? RegisteredEmail { get; private set; }

        public string? UsedToken { get; private set; }

        public TaskCompletionSource<AuthResult>? PendingLogin { get; set; }

        public AuthResult TokenResult { get; set; } = new(true, "ok");

        public Task<AuthResult> LoginAsync(string usernameOrEmail, string password) =>
            PendingLogin?.Task ?? Task.FromResult(new AuthResult(true, "ok"));

        public Task<AuthResult> RegisterAsync(string username, string email, string password)
        {
            RegisteredEmail = email;
            return Task.FromResult(new AuthResult(true, "ok"));
        }

        public Task<AuthResult> LoginWithRememberTokenAsync(string usernameOrEmail, string token)
        {
            UsedToken = token;
            return Task.FromResult(TokenResult);
        }

        public Task<string?> CreateRememberTokenAsync() => Task.FromResult<string?>(Token);

        public Task RevokeRememberTokenAsync(string token) => Task.CompletedTask;
    }

    private sealed class FakeRecovery : IPasswordRecoveryService
    {
        public const string Notice = "Verification code (local mode): 000000";

        public Task<AuthResult> SendVerificationCodeAsync(string email) => Task.FromResult(new AuthResult(true, Notice));

        public Task<AuthResult> ResetPasswordAsync(string email, string verificationCode, string newPassword) =>
            Task.FromResult(new AuthResult(true, "ok"));
    }
}
