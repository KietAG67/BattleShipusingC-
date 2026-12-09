using System.Windows.Input;
using BattleShip.Wpf.Commands;
using BattleShip.Wpf.Services;

namespace BattleShip.Wpf.ViewModels;

public class SettingsViewModel : ViewModelBase
{
    public SettingsViewModel(NavigationStore navigationStore)
    {
        BackCommand = new RelayCommand(_ => navigationStore.CurrentViewModel = new MainMenuViewModel(navigationStore));
        ResetCommand = new RelayCommand(_ => Reset());
    }

    private static GameSettings S => SettingsService.Current;

    public ICommand BackCommand { get; }

    public ICommand ResetCommand { get; }

    public bool IsVietnamese
    {
        get => S.Language == "vi";
        set { if (value) SetLanguage("vi"); }
    }

    public bool IsEnglish
    {
        get => S.Language == "en";
        set { if (value) SetLanguage("en"); }
    }

    public bool Muted { get => S.Muted; set { S.Muted = value; Changed(); } }

    public double Master { get => S.Master; set { S.Master = value; Changed(); } }

    public double Music { get => S.Music; set { S.Music = value; Changed(); } }

    public double Effects { get => S.Effects; set { S.Effects = value; Changed(); } }

    private void Reset()
    {
        SettingsService.Reset();
        MusicService.UpdateVolume();
        Refresh();
    }

    private void SetLanguage(string language)
    {
        S.Language = language;
        SettingsService.ApplyLanguage();
        Changed();
    }

    private void Changed()
    {
        SettingsService.Save();
        MusicService.UpdateVolume();
        Refresh();
    }

    // Chuỗi rỗng: mọi binding đọc lại giá trị.
    private void Refresh() => OnPropertyChanged(string.Empty);
}
