using BattleShip.Application;
using BattleShip.Domain;
using Xunit;

namespace BattleShip.Domain.Tests;

public class GameSessionTests
{
    [Fact]
    public void CannotStartBeforeBothFleetsArePlaced()
    {
        var session = new GameSession();

        Assert.Throws<InvalidOperationException>(() => session.Start());
    }

    [Fact]
    public void AHitKeepsThePlayerTurn()
    {
        var session = CreateReadySession();

        var result = session.PlayerShoot(new Cell(0, 0));

        Assert.Equal(ShotResult.Hit, result);
        Assert.True(session.IsPlayerTurn);
        Assert.Equal(1, session.PlayerShotCount);
    }

    [Fact]
    public void AMissSwitchesTurnBetweenPlayerAndBot()
    {
        var session = CreateReadySession();

        var playerMiss = session.PlayerShoot(new Cell(9, 9));
        Assert.Equal(ShotResult.Miss, playerMiss);
        Assert.False(session.IsPlayerTurn);

        var botMiss = session.BotShoot(new Cell(9, 9));
        Assert.Equal(ShotResult.Miss, botMiss);
        Assert.True(session.IsPlayerTurn);
    }

    [Fact]
    public void TimeoutTurnFiresAtAnUnshotCellAndRecordsShot()
    {
        var session = CreateReadySession();
        Assert.True(session.IsPlayerTurn);

        var outcome = session.TimeoutTurn(new Random(42));

        Assert.True(outcome.Target.IsInside());
        Assert.True(session.BotBoard.WasShot(outcome.Target));
        Assert.Equal(1, session.PlayerShotCount);
        Assert.Single(session.ShotHistory);
        Assert.Equal(outcome.Target, session.ShotHistory[0].Target);
        Assert.Equal(outcome.Result, session.ShotHistory[0].Result);

        if (outcome.Result == ShotResult.Miss)
        {
            Assert.False(session.IsPlayerTurn);
        }
        else
        {
            Assert.True(session.IsPlayerTurn);
        }
    }

    [Fact]
    public void TimeoutTurnSwitchesTurnWhenRandomShotMisses()
    {
        var session = CreateReadySession();

        // Tìm seed sao cho ô ngẫu nhiên đầu tiên rơi vào ô nước (hàng >= Fleet.Default.Count)
        var missSeed = FindSeedForPredicate(session.BotBoard, cell => cell.Row >= Fleet.Default.Count);
        var outcome = session.TimeoutTurn(new Random(missSeed));

        Assert.Equal(ShotResult.Miss, outcome.Result);
        Assert.False(session.IsPlayerTurn);
        Assert.Equal(1, session.PlayerShotCount);
    }

    [Fact]
    public void TimeoutTurnKeepsTurnWhenRandomShotHitsShip()
    {
        var session = CreateReadySession();

        // Tìm seed sao cho ô ngẫu nhiên đầu tiên rơi vào tàu ở hàng 0 (Carrier: cột 0..4)
        var hitSeed = FindSeedForPredicate(session.BotBoard, cell => cell.Row == 0 && cell.Column < Fleet.Default[0].Length);
        var outcome = session.TimeoutTurn(new Random(hitSeed));

        Assert.Equal(ShotResult.Hit, outcome.Result);
        Assert.True(session.IsPlayerTurn);
        Assert.Equal(1, session.PlayerShotCount);
    }

    [Fact]
    public void TimeoutTurnWinsGameWhenOnlyFinalShipCellRemains()
    {
        var session = CreateReadySession();
        var finalShipCell = new Cell(Fleet.Default.Count - 1, Fleet.Default[^1].Length - 1);

        // Bắn trước tất cả các ô còn lại trên bàn đối phương trừ ô cuối cùng của tàu cuối
        for (var row = 0; row < Board.Size; row++)
        {
            for (var col = 0; col < Board.Size; col++)
            {
                var cell = new Cell(row, col);
                if (cell == finalShipCell)
                {
                    continue;
                }

                // Nếu trúng -> vẫn lượt player; nếu trượt -> cho bot bắn 1 ô nước để trả lượt lại player
                if (!session.IsPlayerTurn)
                {
                    var botWater = FindNextUnshotWaterCell(session.PlayerBoard);
                    session.BotShoot(botWater);
                }

                session.PlayerShoot(cell);
            }
        }

        if (!session.IsPlayerTurn)
        {
            session.BotShoot(FindNextUnshotWaterCell(session.PlayerBoard));
        }

        var outcome = session.TimeoutTurn(new Random(1));

        Assert.Equal(finalShipCell, outcome.Target);
        Assert.Equal(ShotResult.GameOver, outcome.Result);
        Assert.Equal(GameStatus.PlayerWon, session.Status);
        Assert.NotNull(session.FinishedAtUtc);
    }

    [Fact]
    public void TimeoutTurnThrowsWhenGameIsNotInProgress()
    {
        var session = new GameSession();

        Assert.Throws<InvalidOperationException>(() => session.TimeoutTurn());
    }

    [Fact]
    public void TryTimeoutTurnAppliesRandomShotAfterThirtySeconds()
    {
        var session = CreateReadySession();
        var turnStart = session.TurnStartedAtUtc!.Value;

        Assert.False(session.TryTimeoutTurn(out _, turnStart.AddSeconds(29), new Random(42)));
        Assert.Equal(0, session.PlayerShotCount);

        Assert.True(session.TryTimeoutTurn(out var outcome, turnStart.AddSeconds(GameSession.TurnTimeLimitSeconds), new Random(42)));
        Assert.Equal(1, session.PlayerShotCount);
        Assert.True(session.BotBoard.WasShot(outcome.Target));
    }

    [Fact]
    public void PlayerWinsWhenAllBotShipsAreSunk()
    {
        var session = CreateReadySession();

        for (var row = 0; row < Fleet.Default.Count; row++)
        {
            var length = Fleet.Default[row].Length;
            for (var col = 0; col < length; col++)
            {
                session.PlayerShoot(new Cell(row, col));
            }
        }

        Assert.Equal(GameStatus.PlayerWon, session.Status);
        Assert.NotNull(session.FinishedAtUtc);
    }

    [Fact]
    public void BotWinsWhenAllPlayerShipsAreSunk()
    {
        var session = CreateReadySession();
        session.PlayerShoot(new Cell(9, 9)); // Người chơi bắn trượt -> chuyển lượt cho bot

        for (var row = 0; row < Fleet.Default.Count; row++)
        {
            var length = Fleet.Default[row].Length;
            for (var col = 0; col < length; col++)
            {
                session.BotShoot(new Cell(row, col));
            }
        }

        Assert.Equal(GameStatus.BotWon, session.Status);
        Assert.NotNull(session.FinishedAtUtc);
    }

    [Fact]
    public void ResetClearsBoardsAndRestoresSetupStatus()
    {
        var session = CreateReadySession();
        session.PlayerShoot(new Cell(0, 0));

        session.Reset();

        Assert.Equal(GameStatus.Setup, session.Status);
        Assert.True(session.IsPlayerTurn);
        Assert.Empty(session.PlayerBoard.Ships);
        Assert.Empty(session.BotBoard.Ships);
        Assert.Equal(0, session.TotalShots);
        Assert.Empty(session.ShotHistory);
    }

    [Fact]
    public void SurrenderMakesTheBotWin()
    {
        var session = CreateReadySession();

        Assert.True(session.Surrender());
        Assert.Equal(GameStatus.BotWon, session.Status);
        Assert.NotNull(session.FinishedAtUtc);
    }

    [Fact]
    public void SurrenderAfterWinningDoesNotChangeTheResult()
    {
        var session = CreateReadySession();
        for (var row = 0; row < Fleet.Default.Count; row++)
        {
            for (var col = 0; col < Fleet.Default[row].Length; col++)
            {
                session.PlayerShoot(new Cell(row, col));
            }
        }

        Assert.False(session.Surrender());
        Assert.Equal(GameStatus.PlayerWon, session.Status);
    }

    private static GameSession CreateReadySession()
    {
        var session = new GameSession();
        PlaceDefaultFleet(session.PlayerBoard);
        PlaceDefaultFleet(session.BotBoard);
        session.Start();
        return session;
    }

    private static void PlaceDefaultFleet(Board board)
    {
        var row = 0;
        foreach (var (name, length) in Fleet.Default)
        {
            board.PlaceShip(name, length, new Cell(row, 0), Orientation.Horizontal);
            row++;
        }
    }

    private static int FindSeedForPredicate(Board board, Func<Cell, bool> predicate)
    {
        var candidates = new List<Cell>(Board.Size * Board.Size);
        for (var row = 0; row < Board.Size; row++)
        {
            for (var col = 0; col < Board.Size; col++)
            {
                var cell = new Cell(row, col);
                if (!board.WasShot(cell))
                {
                    candidates.Add(cell);
                }
            }
        }

        for (var seed = 0; seed < 10_000; seed++)
        {
            var picked = candidates[new Random(seed).Next(candidates.Count)];
            if (predicate(picked))
            {
                return seed;
            }
        }

        throw new InvalidOperationException("No matching seed found.");
    }

    private static Cell FindNextUnshotWaterCell(Board board)
    {
        for (var row = 0; row < Board.Size; row++)
        {
            for (var col = 0; col < Board.Size; col++)
            {
                var cell = new Cell(row, col);
                if (!board.WasShot(cell) && !board.Ships.Any(ship => ship.Contains(cell)))
                {
                    return cell;
                }
            }
        }

        throw new InvalidOperationException("No unshot water cells available.");
    }
}
