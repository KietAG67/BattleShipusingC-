namespace BattleShip.Wpf
{
    // Lưu ý: có namespace BattleShip.Application nên luôn viết
    // System.Windows.Application khi cần dùng class Application.
    public partial class App : System.Windows.Application
    {
        protected override void OnStartup(System.Windows.StartupEventArgs e)
        {
            base.OnStartup(e);
            BattleShip.Wpf.Services.SettingsService.ApplyLanguage();
            BattleShip.Wpf.Services.MusicService.Start();
        }
    }
}
