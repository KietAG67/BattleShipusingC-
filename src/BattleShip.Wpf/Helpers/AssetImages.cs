using System.Windows.Media.Imaging;

namespace BattleShip.Wpf.Helpers
{
<<<<<<< HEAD
<<<<<<< HEAD
    
=======
    /// <summary>Nạp ảnh trong thư mục Assets (Build Action = Resource) và cache lại.</summary>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
=======
    /// <summary>Nạp ảnh trong thư mục Assets (Build Action = Resource) và cache lại.</summary>
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
    public static class AssetImages
    {
        private static readonly Dictionary<string, BitmapImage> Cache = new();

<<<<<<< HEAD
<<<<<<< HEAD
        
=======
        /// <param name="relativePath">Ví dụ: "Ships/carrier_h.png" hoặc "Fx/fire.png".</param>
>>>>>>> 4d2b98212641dd844f57a01c0b10a5e6524d0436
=======
        /// <param name="relativePath">Ví dụ: "Ships/carrier_h.png" hoặc "Fx/fire.png".</param>
>>>>>>> 4baf69bd36b15b8bd94acd18785953237c940453
        public static BitmapImage Get(string relativePath)
        {
            if (Cache.TryGetValue(relativePath, out var cached))
            {
                return cached;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri($"pack://application:,,,/Assets/{relativePath}", UriKind.Absolute);
            image.EndInit();
            image.Freeze();

            Cache[relativePath] = image;
            return image;
        }
    }
}
