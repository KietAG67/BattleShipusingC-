using BattleShip.Wpf.ViewModels;
using Xunit;

namespace BattleShip.Wpf.Tests;

public class SettingsNavigationTests
{
    [Fact]
    public void MainMenuOpensSettingsAndSettingsGoesBack()
    {
        var navigation = new NavigationStore();

        new MainMenuViewModel(navigation).SettingsCommand.Execute(null);
        var settings = Assert.IsType<SettingsViewModel>(navigation.CurrentViewModel);
        settings.BackCommand.Execute(null);

        Assert.IsType<MainMenuViewModel>(navigation.CurrentViewModel);
    }
}
