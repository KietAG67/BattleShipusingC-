using BattleShip.Application;
using BattleShip.Domain;
using BattleShip.Wpf.Resources;
using BattleShip.Wpf.ViewModels;
using Xunit;

namespace BattleShip.Wpf.Tests;

public class BattleViewModelTests
{
    static BattleViewModelTests()
    {
        // Đăng ký giao thức pack:// để nạp được ảnh tàu khi không chạy cả ứng dụng.
        _ = System.Windows.Application.Current;
        Sound.IsSoundEnabled = false;
    }

    [Fact]
    public async Task TimeoutShotThatHitsIsShownAndCounted()
    {
        var session = CreateReadySession();
        var navigation = new NavigationStore();
        var viewModel = new BattleViewModel(navigation, session, "Easy");
        // Chỉ chừa các ô của tàu đầu tiên nên phát tự bắn chắc chắn trúng.
        ShootAllExcept(session.BotBoard, session.BotBoard.Ships[0].Cells);

        await viewModel.OnTimeoutAsync();

        var target = Assert.Single(session.ShotHistory).Target;
        Assert.Equal(CellState.Hit, viewModel.EnemyBoard.GetCell(target.Row, target.Column).State);
        Assert.Equal(1, session.PlayerShotCount);
        Assert.Equal("YOUR TURN", viewModel.TurnLabel);
        Assert.StartsWith("Time is up! Auto-fired", viewModel.StatusMessage);
    }

    [Fact]
    public async Task TimeoutShotThatSinksTheLastShipEndsTheGame()
    {
        var session = CreateReadySession();
        var navigation = new NavigationStore();
        var viewModel = new BattleViewModel(navigation, session, "Easy");
        ShootAllExcept(session.BotBoard, [new Cell(0, 0)]);

        await viewModel.OnTimeoutAsync();

        var result = Assert.IsType<ResultViewModel>(navigation.CurrentViewModel);
        Assert.True(result.IsWin);
        Assert.Equal(1, result.TotalShots);
    }

    [Fact]
    public async Task SurrenderDuringTheVictoryDelayKeepsTheWin()
    {
        var session = CreateReadySession();
        var navigation = new NavigationStore();
        var viewModel = new BattleViewModel(navigation, session, "Easy");
        ShootAllExcept(session.BotBoard, [new Cell(0, 0)]);

        var ending = viewModel.OnTimeoutAsync();
        viewModel.Surrender();

        Assert.Null(navigation.CurrentViewModel);
        await ending;
        Assert.True(Assert.IsType<ResultViewModel>(navigation.CurrentViewModel).IsWin);
    }

    [Fact]
    public void TheTurnClockStopsWhileTheSurrenderDialogIsOpen()
    {
        var viewModel = new BattleViewModel(new NavigationStore(), CreateReadySession(), "Easy");
        Assert.Equal("00:30", viewModel.TimerText);

        viewModel.SetPaused(true);
        viewModel.OnTick(null, EventArgs.Empty);
        Assert.Equal("00:30", viewModel.TimerText);

        viewModel.SetPaused(false);
        viewModel.OnTick(null, EventArgs.Empty);
        Assert.Equal("00:29", viewModel.TimerText);
    }

    private static GameSession CreateReadySession()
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
        return session;
    }

    private static void ShootAllExcept(Board board, IEnumerable<Cell> keep)
    {
        var kept = keep.ToHashSet();
        for (var row = 0; row < Board.Size; row++)
        {
            for (var column = 0; column < Board.Size; column++)
            {
                var cell = new Cell(row, column);
                if (!kept.Contains(cell))
                {
                    board.Shoot(cell);
                }
            }
        }
    }
}
