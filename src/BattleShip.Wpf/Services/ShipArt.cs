using System.Windows.Media;
using BattleShip.Wpf.Helpers;

namespace BattleShip.Wpf.Services
{
<<<<<<< HEAD
<<<<<<< HEAD
    
=======
=======
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
    /// <summary>
    /// Ghép tên tàu trong Domain (Fleet.Default có 5 tàu) với 4 hình tàu đang có.
    /// Submarine (3 ô) dùng chung hình Cruiser vì cùng dài 3 ô.
    /// </summary>
<<<<<<< HEAD
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
=======
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
    public static class ShipArt
    {
        public static string KeyFor(string shipName) => shipName switch
        {
            "Carrier" => "carrier",
            "Battleship" => "battleship",
            "Cruiser" => "cruiser",
<<<<<<< HEAD
<<<<<<< HEAD
=======
            "Submarine" => "cruiser",
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
=======
            "Submarine" => "cruiser",
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
            "Destroyer" => "destroyer",
            _ => "destroyer",
        };

        public static ImageSource Get(string shipName, bool vertical)
            => AssetImages.Get($"Ships/{KeyFor(shipName)}_{(vertical ? "v" : "h")}.png");
    }
}
