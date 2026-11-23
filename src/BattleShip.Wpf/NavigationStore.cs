<<<<<<< HEAD
using System;

namespace BattleShip.Wpf.ViewModels
{
    
=======
namespace BattleShip.Wpf.ViewModels
{
    /// <summary>Giữ ViewModel đang hiển thị. MainWindow chỉ việc hiển thị CurrentViewModel.</summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
    public class NavigationStore
    {
        private ViewModelBase? _currentViewModel;

        public ViewModelBase? CurrentViewModel
        {
            get => _currentViewModel;
            set
            {
                _currentViewModel = value;
                CurrentViewModelChanged?.Invoke();
            }
        }

        public event Action? CurrentViewModelChanged;
    }
}
