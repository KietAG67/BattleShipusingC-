using System.IO;
using BattleShip.Wpf.Services;
using Xunit;

namespace BattleShip.Wpf.Tests;

public sealed class MusicServiceTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("battleship-music-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public void ASecondInstanceDoesNotCrashWhenTheMusicFileIsInUse()
    {
        var path = Path.Combine(_directory, "music.wav");
        Assert.True(MusicService.EnsureWavFile(path));

        // Bản app đầu tiên đang phát nên giữ file này.
        using var held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.True(MusicService.EnsureWavFile(path));
    }

    [Fact]
    public void ABrokenFileIsRewritten()
    {
        var path = Path.Combine(_directory, "music.wav");
        File.WriteAllText(path, "broken");

        Assert.True(MusicService.EnsureWavFile(path));
        Assert.True(new FileInfo(path).Length > 1000);
    }
}
