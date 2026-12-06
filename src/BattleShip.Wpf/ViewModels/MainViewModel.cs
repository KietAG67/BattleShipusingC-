using System.Windows.Input;
using BattleShip.Wpf.Commands;
using BattleShip.Wpf.Resources;

namespace BattleShip.Wpf.ViewModels
{
    public class MainViewModel : ViewModelBase
    {
        private readonly NavigationStore _navigationStore;

        public ViewModelBase? CurrentViewModel => _navigationStore.CurrentViewModel;

        public bool IsSoundOn
        {
            get => Sound.IsSoundEnabled;
            set
            {
                if (Sound.IsSoundEnabled == value) return;
                Sound.IsSoundEnabled = value;
                OnPropertyChanged(nameof(IsSoundOn));
                OnPropertyChanged(nameof(SoundLabel));
            }
        }

        public string SoundLabel => IsSoundOn ? "🔊 Sound: On" : "🔇 Sound: Off";

        public ICommand ToggleSoundCommand { get; }

        public MainViewModel(NavigationStore navigationStore)
        {
            _navigationStore = navigationStore;
            _navigationStore.CurrentViewModelChanged += () => OnPropertyChanged(nameof(CurrentViewModel));

            ToggleSoundCommand = new RelayCommand(_ => IsSoundOn = !IsSoundOn);
        }
    }
}