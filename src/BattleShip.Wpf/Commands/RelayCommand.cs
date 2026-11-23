using System.Windows.Input;

namespace BattleShip.Wpf.Commands
{
    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        private readonly Predicate<object?>? _canExecute;

        public RelayCommand(Action<object?> execute, Predicate<object?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute(parameter);

        public void Execute(object? parameter) => _execute(parameter);

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

<<<<<<< HEAD
    
=======
        /// <summary>Báo cho WPF kiểm tra lại CanExecute của mọi nút.</summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
        public static void Refresh() => CommandManager.InvalidateRequerySuggested();
    }
}
