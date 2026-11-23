namespace BattleShip.Wpf.Services
{
<<<<<<< HEAD
    
=======
    /// <summary>
    /// Nơi duy nhất để thay các service "giả" bằng service thật khi các thành viên khác bàn giao.
    /// Ví dụ khi Sỹ xong UserRepository: AppServices.Auth = new SqlAuthService(...);
    /// </summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
    public static class AppServices
    {
        public static IAuthService Auth { get; set; } = new FakeAuthService();
    }
}
