using BattleShip.Application;

namespace BattleShip.Wpf.Services
{
<<<<<<< HEAD
    
=======
    /// <summary>Chọn bot theo độ khó người chơi đã chọn. Thuật toán bot nằm trong Application (Kiệt).</summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
    public static class BotFactory
    {
        public static IBotStrategy Create(string difficulty) => difficulty switch
        {
            "Easy" => new RandomBot(),
            "Hard" => new ProbabilityBot(),
            _ => new HuntTargetBot(),
        };
    }
}
