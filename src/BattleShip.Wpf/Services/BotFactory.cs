using BattleShip.Application;

namespace BattleShip.Wpf.Services
{
<<<<<<< HEAD
<<<<<<< HEAD
    
=======
    /// <summary>Chọn bot theo độ khó người chơi đã chọn. Thuật toán bot nằm trong Application (Kiệt).</summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
=======
    /// <summary>Chọn bot theo độ khó người chơi đã chọn. Thuật toán bot nằm trong Application (Kiệt).</summary>
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
    public static class BotFactory
    {
        public static IBotStrategy Create(string difficulty) => difficulty switch
        {
            "Easy" => new EasyBot(),
            "Hard" => new HardBot(),
            _ => new MediumBot(),
        };
    }
}
