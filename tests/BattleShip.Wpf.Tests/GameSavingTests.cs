using BattleShip.Application;
using BattleShip.Application.Interfaces;
using BattleShip.Domain;
using BattleShip.Wpf.Resources;
using BattleShip.Wpf.Services;
using BattleShip.Wpf.ViewModels;
using Xunit;

namespace BattleShip.Wpf.Tests;

public sealed class GameSavingTests : IDisposable
{
    private readonly IGameRepository _originalGames = AppServices.Games;
    private readonly IShotRepository _originalShots = AppServices.Shots;
    private readonly Func<int?> _originalUser = AppServices.CurrentUserIdProvider;
    private readonly FakeGames _games = new();

    public GameSavingTests()
    {
        _ = System.Windows.Application.Current;
        Sound.IsSoundEnabled = false;
        AppServices.Games = _games;
        AppServices.Shots = new FakeShots();
        AppServices.CurrentUserIdProvider = () => 1;
    }

    public void Dispose()
    {
        AppServices.Games = _originalGames;
        AppServices.Shots = _originalShots;
        AppServices.CurrentUserIdProvider = _originalUser;
    }

    [Fact]
    public void TheGameIsSavedOnlyWhenItEnds()
    {
        var session = new GameSession();
        var row = 0;
        foreach (var (name, length) in Fleet.Default)
        {
            session.PlayerBoard.PlaceShip(name, length, new Cell(row, 0), Orientation.Horizontal);
            session.BotBoard.PlaceShip(name, length, new Cell(row, 0), Orientation.Horizontal);
            row++;
        }

        session.Start();
        var viewModel = new BattleViewModel(new NavigationStore(), session, "Easy");
        Assert.Equal(0, _games.Created);

        viewModel.Surrender();

        Assert.Equal(1, _games.Created);
        Assert.Equal("BotWon", _games.Result);
    }

    [Theory]
    [InlineData(207, DatabaseErrors.OutdatedMessage)]
    [InlineData(208, DatabaseErrors.OutdatedMessage)]
    [InlineData(53, DatabaseErrors.UnavailableMessage)]
    public void MissingTablesAreNotReportedAsAConnectionProblem(int errorNumber, string expected)
    {
        Assert.Equal(expected, DatabaseErrors.Describe(errorNumber));
    }

    private sealed class FakeGames : IGameRepository
    {
        public int Created { get; private set; }

        public string? Result { get; private set; }

        public Task<long> CreateGameAsync(int userId, string difficulty, DateTime startedAtUtc, CancellationToken cancellationToken = default)
        {
            Created++;
            return Task.FromResult(1L);
        }

        public Task CompleteGameAsync(long gameId, string result, int totalShots, DateTime finishedAtUtc, CancellationToken cancellationToken = default)
        {
            Result = result;
            return Task.CompletedTask;
        }

        public Task<GameRecord?> GetByIdAsync(long gameId, CancellationToken cancellationToken = default) =>
            Task.FromResult<GameRecord?>(null);

        public Task<IReadOnlyList<GameRecord>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GameRecord>>([]);
    }

    private sealed class FakeShots : IShotRepository
    {
        public Task<long> AddShotAsync(long gameId, string actor, Cell target, ShotResult result, DateTime firedAtUtc, CancellationToken cancellationToken = default) =>
            Task.FromResult(1L);

        public Task AddShotsBatchAsync(long gameId, IEnumerable<ShotHistoryEntry> shots, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<ShotRecord>> GetShotsByGameIdAsync(long gameId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ShotRecord>>([]);
    }
}
