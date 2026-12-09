using BattleShip.Application.Interfaces;
using BattleShip.Domain;

namespace BattleShip.Application;

public readonly record struct TimeoutShotOutcome(Cell Target, ShotResult Result);

public sealed class GameSession
{
    public const int TurnTimeLimitSeconds = 30;
    public const string PlayerActor = "Player";
    public const string BotActor = "Bot";

    private readonly List<ShotHistoryEntry> _shotHistory = [];

    public Board PlayerBoard { get; private set; } = new();

    public Board BotBoard { get; private set; } = new();

    public GameStatus Status { get; private set; } = GameStatus.Setup;

    public bool IsPlayerTurn { get; private set; } = true;

    public int PlayerShotCount { get; private set; }

    public int BotShotCount { get; private set; }

    public int TotalShots => PlayerShotCount + BotShotCount;

    public DateTime? StartedAtUtc { get; private set; }

    public DateTime? FinishedAtUtc { get; private set; }

    public DateTime? TurnStartedAtUtc { get; private set; }

    public IReadOnlyList<ShotHistoryEntry> ShotHistory => _shotHistory;

    public void Start()
    {
        if (PlayerBoard.Ships.Count != Fleet.Default.Count || BotBoard.Ships.Count != Fleet.Default.Count)
            throw new InvalidOperationException("Must deploy your entire fleet before starting..");

        var nowUtc = DateTime.UtcNow;
        Status = GameStatus.InProgress;
        IsPlayerTurn = true;
        PlayerShotCount = 0;
        BotShotCount = 0;
        StartedAtUtc = nowUtc;
        TurnStartedAtUtc = nowUtc;
        FinishedAtUtc = null;
        _shotHistory.Clear();
    }

    public ShotResult PlayerShoot(Cell cell)
    {
        EnsurePlayerTurn();
        var result = BotBoard.Shoot(cell);
        RecordAndApplyResult(cell, result, playerShot: true);
        return result;
    }

    public ShotResult BotShoot(Cell cell)
    {
        EnsureBotTurn();
        var result = PlayerBoard.Shoot(cell);
        RecordAndApplyResult(cell, result, playerShot: false);
        return result;
    }

    /// <summary>
    /// Xử lý hết thời gian 30 giây: tự động chọn ngẫu nhiên một ô chưa bắn trên bàn đối phương và thực hiện phát bắn.
    /// Quy tắc giữ lượt / đổi lượt / thắng thua áp dụng như phát bắn bình thường.
    /// </summary>
    public TimeoutShotOutcome TimeoutTurn(Random? random = null)
    {
        if (Status != GameStatus.InProgress)
            throw new InvalidOperationException("Game has not started or has already finished.");

        var targetBoard = IsPlayerTurn ? BotBoard : PlayerBoard;
        var target = PickRandomUnshotCell(targetBoard, random ?? Random.Shared);
        var result = IsPlayerTurn ? PlayerShoot(target) : BotShoot(target);
        return new TimeoutShotOutcome(target, result);
    }

    public bool IsTurnExpired(DateTime? currentUtc = null)
    {
        if (Status != GameStatus.InProgress || TurnStartedAtUtc is null)
            return false;

        var now = currentUtc ?? DateTime.UtcNow;
        return (now - TurnStartedAtUtc.Value).TotalSeconds >= TurnTimeLimitSeconds;
    }

    public bool TryTimeoutTurn(out TimeoutShotOutcome outcome, DateTime? currentUtc = null, Random? random = null)
    {
        if (!IsTurnExpired(currentUtc))
        {
            outcome = default;
            return false;
        }

        outcome = TimeoutTurn(random);
        return true;
    }

    public bool TryTimeoutTurn(DateTime? currentUtc = null, Random? random = null) =>
        TryTimeoutTurn(out _, currentUtc, random);

    /// <summary>
    /// Người chơi đầu hàng: tính là bot thắng. Trả về false và không đổi gì nếu trận chưa bắt đầu hoặc đã kết thúc.
    /// </summary>
    public bool Surrender()
    {
        if (Status != GameStatus.InProgress)
            return false;

        Status = GameStatus.BotWon;
        FinishedAtUtc = DateTime.UtcNow;
        return true;
    }

    public void Reset()
    {
        PlayerBoard = new Board();
        BotBoard = new Board();
        Status = GameStatus.Setup;
        IsPlayerTurn = true;
        PlayerShotCount = 0;
        BotShotCount = 0;
        StartedAtUtc = null;
        FinishedAtUtc = null;
        TurnStartedAtUtc = null;
        _shotHistory.Clear();
    }

    private static Cell PickRandomUnshotCell(Board board, Random random)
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

        if (candidates.Count == 0)
            throw new InvalidOperationException("No unshot cells remaining.");

        return candidates[random.Next(candidates.Count)];
    }

    private void EnsurePlayerTurn()
    {
        if (Status != GameStatus.InProgress || !IsPlayerTurn)
            throw new InvalidOperationException("Not your turn.");
    }

    private void EnsureBotTurn()
    {
        if (Status != GameStatus.InProgress || IsPlayerTurn)
            throw new InvalidOperationException("Not bot's turn.");
    }

    private void RecordAndApplyResult(Cell target, ShotResult result, bool playerShot)
    {
        if (result == ShotResult.AlreadyShot)
            return;

        var nowUtc = DateTime.UtcNow;
        if (playerShot)
            PlayerShotCount++;
        else
            BotShotCount++;

        var actor = playerShot ? PlayerActor : BotActor;
        _shotHistory.Add(new ShotHistoryEntry(actor, target, result, nowUtc));

        if (result == ShotResult.GameOver)
        {
            Status = playerShot ? GameStatus.PlayerWon : GameStatus.BotWon;
            FinishedAtUtc = nowUtc;
            return;
        }

        if (result == ShotResult.Miss)
        {
            IsPlayerTurn = !playerShot;
        }

        TurnStartedAtUtc = nowUtc;
    }
}
