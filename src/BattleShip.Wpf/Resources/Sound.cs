using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using BattleShip.Wpf.Services;

namespace BattleShip.Wpf.Resources
{
    /// <summary>Hiệu ứng âm thanh; âm lượng và tắt tiếng lấy từ màn Cài đặt.</summary>
    public static class Sound
    {
        private static readonly Dictionary<string, MediaPlayer> Players = new();

        /// <summary>Test đặt false để không phát tiếng.</summary>
        public static bool IsSoundEnabled { get; set; } = true;

        public static readonly string SoundFolder =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Sounds");

        static Sound()
        {
            DefaultSound.EnsureCreated();
        }

        public static void PlayHit() => Play("hit.wav");

        public static void PlayMiss() => Play("miss.wav");

        public static void PlaySunk() => Play("sunk.wav");

        public static void PlayWin() => Play("win.wav");

        public static void PlayLose() => Play("lose.wav");

        private static void Play(string fileName)
        {
            var volume = SettingsService.EffectiveEffects;
            if (!IsSoundEnabled || volume <= 0)
            {
                return;
            }

            var path = Path.Combine(SoundFolder, fileName);
            if (!File.Exists(path))
            {
                Trace.TraceWarning($"Sound file is missing: {path}");
                return;
            }

            if (!Players.TryGetValue(fileName, out var player))
            {
                player = new MediaPlayer();
                player.Open(new Uri(path));
                Players[fileName] = player;
            }

            player.Volume = volume;
            player.Position = TimeSpan.Zero;
            player.Play();
        }
    }
}
