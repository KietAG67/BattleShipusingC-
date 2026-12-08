using System.ComponentModel;
using BattleShip.Wpf.Services;

namespace BattleShip.Wpf.ViewModels;

public class SettingsViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private static GameSettings S => SettingsService.Current;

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

    public void Reset()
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

    private void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}