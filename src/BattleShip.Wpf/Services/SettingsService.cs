using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace BattleShip.Wpf.Services;

public class GameSettings
{
    public string Language { get; set; } = "vi";
    public bool Muted { get; set; }
    public double Master { get; set; } = 80;
    public double Music { get; set; } = 60;
    public double Effects { get; set; } = 80;
}

public static class SettingsService
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "BattleShip", "settings.json");

    // key: (Tiếng Việt, English)
    private static readonly Dictionary<string, (string Vi, string En)> Texts = new()
    {
        ["S_Title"] = ("Cài đặt", "Settings"),
        ["S_Language"] = ("Ngôn ngữ", "Language"),
        ["S_Audio"] = ("Âm thanh", "Audio"),
        ["S_Mute"] = ("Tắt toàn bộ âm thanh", "Mute all sound"),
        ["S_Master"] = ("Âm lượng chung", "Master volume"),
        ["S_Music"] = ("Nhạc nền", "Music"),
        ["S_Effects"] = ("Hiệu ứng", "Effects"),
        ["S_Reset"] = ("Khôi phục mặc định", "Restore defaults"),
        ["S_Back"] = ("Quay lại", "Back"),
    };

    public static GameSettings Current { get; private set; } = Load();

    public static double EffectiveEffects =>
        Current.Muted ? 0 : Current.Master * Current.Effects / 10000;

    public static double EffectiveMusic =>
        Current.Muted ? 0 : Current.Master * Current.Music / 10000;

    public static void ApplyLanguage()
    {
        foreach (var (key, text) in Texts)
            System.Windows.Application.Current.Resources[key] = Current.Language == "en" ? text.En : text.Vi;
    }

    public static void Reset()
    {
        Current = new GameSettings();
        ApplyLanguage();
        Save();
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(Current));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static GameSettings Load()
    {
        try
        {
            return JsonSerializer.Deserialize<GameSettings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }
}