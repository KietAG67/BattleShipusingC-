using System.Windows.Controls;
using BattleShip.Wpf.Services;

namespace BattleShip.Wpf.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        SettingsService.ApplyLanguage();
        InitializeComponent();
    }
}
