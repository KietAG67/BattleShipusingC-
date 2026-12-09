using System.Windows.Input;

namespace BattleShip.Wpf.Commands
{
    /// <summary>Lệnh chạy bất đồng bộ: tự khóa nút khi đang chạy để giao diện không đơ và không bấm trùng.</summary>
    public sealed class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Action<Exception> _onError;

        public AsyncRelayCommand(Func<Task> execute, Action<Exception> onError)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _onError = onError ?? throw new ArgumentNullException(nameof(onError));
        }

        public bool IsRunning { get; private set; }

        public bool CanExecute(object? parameter) => !IsRunning;

        public async void Execute(object? parameter)
        {
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            RelayCommand.Refresh();
            try
            {
                await _execute();
            }
            catch (Exception ex)
            {
                _onError(ex);
            }
            finally
            {
                IsRunning = false;
                RelayCommand.Refresh();
            }
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}
