using System.Diagnostics;
using System.Windows.Input;
using BattleShip.Wpf.Commands;
using BattleShip.Wpf.Helpers;
using BattleShip.Wpf.Services;

namespace BattleShip.Wpf.ViewModels
{
    public class LoginViewModel : ViewModelBase
    {
        private readonly NavigationStore _navigationStore;
        private readonly IPasswordRecoveryService _passwordRecovery;
        private string _username = string.Empty;
        private string _password = string.Empty;
        private string? _rememberedUsername;
        private string? _rememberedToken;
        private bool _rememberMe;
        private string _message = string.Empty;
        private bool _isError;

        /// <param name="notice">Thông báo hiện sẵn, ví dụ sau khi đăng ký hoặc đổi mật khẩu thành công.</param>
        public LoginViewModel(NavigationStore navigationStore, string? notice = null)
        {
            _navigationStore = navigationStore;
            _passwordRecovery = AppServices.PasswordRecovery;

            var remembered = RememberedUsernameStore.LoadSession();
            if (!string.IsNullOrEmpty(remembered?.Username))
            {
                _username = remembered.Username;
                _rememberedUsername = remembered.Username;
                _rememberedToken = remembered.RememberToken;
                _rememberMe = true;
            }

            var login = new AsyncRelayCommand(LoginAsync, ShowUnexpectedError);
            LoginCommand = login;
            ToggleRememberCommand = new RelayCommand(_ => RememberMe = !RememberMe);
            ForgotPasswordCommand = new RelayCommand(
                _ => _navigationStore.CurrentViewModel = new ForgotPasswordViewModel(_navigationStore, _passwordRecovery),
                _ => !login.IsRunning);
            SignUpCommand = new RelayCommand(
                _ => _navigationStore.CurrentViewModel = new SignUpViewModel(_navigationStore),
                _ => !login.IsRunning);

            if (!string.IsNullOrEmpty(notice))
            {
                Show(notice, isError: false);
            }
            else if (!string.IsNullOrEmpty(_rememberedToken))
            {
                Show("Session remembered — press LOGIN to continue.", isError: false);
            }
        }

        public string Username
        {
            get => _username;
            set
            {
                var next = value ?? string.Empty;
                if (SetField(ref _username, next) &&
                    !string.Equals(next.Trim(), _rememberedUsername, StringComparison.OrdinalIgnoreCase))
                {
                    _rememberedToken = null;
                }
            }
        }

        /// <summary>Được PasswordBoxAssist đồng bộ từ PasswordBox. Không bao giờ hiển thị lại ra giao diện.</summary>
        public string Password
        {
            get => _password;
            set
            {
                if (SetField(ref _password, value ?? string.Empty))
                {
                    OnPropertyChanged(nameof(HasPassword));
                }
            }
        }

        public bool HasPassword => _password.Length > 0;

        /// <summary>Ghi nhớ phiên đăng nhập trên máy này bằng token đã hash trong SQL Server (không lưu mật khẩu).</summary>
        public bool RememberMe
        {
            get => _rememberMe;
            set => SetField(ref _rememberMe, value);
        }

        public string Message
        {
            get => _message;
            private set => SetField(ref _message, value);
        }

        public bool IsError
        {
            get => _isError;
            private set => SetField(ref _isError, value);
        }

        public ICommand LoginCommand { get; }

        public ICommand ToggleRememberCommand { get; }

        public ICommand ForgotPasswordCommand { get; }

        public ICommand SignUpCommand { get; }

        private async Task LoginAsync()
        {
            var identifier = Username.Trim();

            var canUseRememberedToken =
                string.IsNullOrEmpty(Password)
                && RememberMe
                && !string.IsNullOrEmpty(_rememberedToken)
                && string.Equals(identifier, _rememberedUsername, StringComparison.OrdinalIgnoreCase);

            if (canUseRememberedToken)
            {
                var tokenResult = await AppServices.Auth.LoginWithRememberTokenAsync(identifier, _rememberedToken!);
                if (tokenResult.Success)
                {
                    _navigationStore.CurrentViewModel = new MainMenuViewModel(_navigationStore);
                    return;
                }

                // Chỉ bỏ phiên đã nhớ khi database thật sự từ chối token, không phải khi mất kết nối.
                if (!tokenResult.IsUnavailable)
                {
                    _rememberedToken = null;
                    RememberedUsernameStore.SaveSession(identifier, rememberToken: null);
                }

                Show(tokenResult.Message, isError: true);
                return;
            }

            var result = await AppServices.Auth.LoginAsync(identifier, Password);
            if (!result.Success)
            {
                Show(result.Message, isError: true);
                return;
            }

            if (RememberMe)
            {
                if (!string.IsNullOrEmpty(_rememberedToken))
                {
                    await AppServices.Auth.RevokeRememberTokenAsync(_rememberedToken);
                }

                var newToken = await AppServices.Auth.CreateRememberTokenAsync();
                RememberedUsernameStore.SaveSession(identifier, newToken);
            }
            else
            {
                if (!string.IsNullOrEmpty(_rememberedToken))
                {
                    await AppServices.Auth.RevokeRememberTokenAsync(_rememberedToken);
                }

                RememberedUsernameStore.Clear();
            }

            _navigationStore.CurrentViewModel = new MainMenuViewModel(_navigationStore);
        }

        private void ShowUnexpectedError(Exception exception)
        {
            Trace.TraceError(exception.ToString());
            Show("Something went wrong. Please try again.", isError: true);
        }

        private void Show(string message, bool isError)
        {
            IsError = isError;
            Message = message;
        }
    }
}
