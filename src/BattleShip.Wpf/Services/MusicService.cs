using System;
using System.IO;
using System.Windows.Media;

namespace BattleShip.Wpf.Services;

public static class MusicService
{
    private const int Rate = 22050;
    private static readonly MediaPlayer Player = new();
    private static bool _started;

    public static void Start()
    {
        if (_started) return;
        _started = true;

        var path = Path.Combine(Path.GetTempPath(), "battleship_music.wav");
        WriteWav(path);

        Player.MediaEnded += (_, _) => { Player.Position = TimeSpan.Zero; Player.Play(); };
        Player.Open(new Uri(path));
        UpdateVolume();
        Player.Play();
    }

    public static void UpdateVolume() => Player.Volume = SettingsService.EffectiveMusic;

    private static void WriteWav(string path)
    {
        double[] melody = { 220, 262, 330, 262, 196, 247, 294, 247,
                            175, 220, 262, 220, 196, 247, 294, 330 };
        const double noteSeconds = 0.4;
        int perNote = (int)(Rate * noteSeconds);
        int dataBytes = melody.Length * perNote * 2;

        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF"u8);
        w.Write(36 + dataBytes);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);      
        w.Write((short)1);      
        w.Write(Rate);
        w.Write(Rate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(dataBytes);

        for (int n = 0; n < melody.Length; n++)
        {
            double bass = melody[n / 4 * 4] / 2;
            for (int i = 0; i < perNote; i++)
            {
                double t = (double)i / Rate;
                double fade = Math.Min(1, Math.Min(t, noteSeconds - t) / 0.04);
                double sample = 0.25 * Math.Sin(2 * Math.PI * melody[n] * t)
                              + 0.15 * Math.Sin(2 * Math.PI * bass * t);
                w.Write((short)(sample * fade * short.MaxValue));
            }
        }
    }
}