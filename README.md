# BattleShip

![.NET 8](https://img.shields.io/badge/.NET-8-512BD4) ![WPF](https://img.shields.io/badge/UI-WPF-0078D4) ![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-CC2927) ![Windows](https://img.shields.io/badge/Platform-Windows-0078D6)

A 10x10 Battleship game for Windows, written in C# on .NET 8 with WPF. You place your fleet, then duel a computer opponent at three difficulty levels. Accounts, finished matches and a leaderboard are stored in SQL Server.

![Main menu](images/screen-mainmenu.png)

## 1. Introduction

Battleship is a classic two-player guessing game: each side hides a fleet on a secret grid and takes turns firing at cells on the opponent's grid. The first side to sink every enemy ship wins.

Highlights:

- Free placement of a five-ship fleet on a 10x10 board.
- Three bot difficulties (Easy, Medium, Hard) built on different search strategies.
- 30-second turn timer, surrender, win/lose screen and replay.
- Registration, login, password recovery by e-mail code and "Remember me".
- Every finished match and every shot is saved; a leaderboard ranks players by wins.
- Hit/miss/sunk effects, sound effects, background music and a settings screen.

Built with: C# / .NET 8, WPF (MVVM), SQL Server (`Microsoft.Data.SqlClient`), xUnit.

## 2. Team

| Member | Role | Responsibilities |
|---|---|---|
| Võ Hoàng Tuấn Kiệt | Domain and bot developer | `Board`, `Ship`, `Fleet`, ship placement and shooting rules; the three bots (`EasyBot`, `MediumBot`, `HardBot`); unit tests for the domain |
| Phan Tiến Sỹ | Game session and database developer | `GameSession` (state, turns, 30 s timer, surrender); SQL Server schema; user, game and shot repositories; registration, login, leaderboard |
| Trần Nam | WPF screens developer | Login, sign-up, main menu, fleet placement, battle and result screens; navigation, data binding and commands |
| Trần Đức Phát | Effects, sound and UI polish | Hit/miss/sunk effects, sound and music, settings, result and leaderboard polish |

## 3. Game Rules

![Battle screen](images/screen-battle.png)

**Board and fleet**

- The board is 10x10 (rows A-J, columns 1-10).
- Each side has five ships:

| Ship | Length |
|---|---|
| Carrier | 5 |
| Battleship | 4 |
| Cruiser | 3 |
| Submarine | 3 |
| Destroyer | 2 |

**Placing ships**

- Ships lie horizontally or vertically.
- Ships may touch each other along sides and corners, but cannot overlap or leave the board.
- Press `R` (or the Rotate button) to rotate the ship you are placing.

![Fleet placement](images/screen-fleet.png)

**Taking turns**

- You pick a cell on the enemy board and fire. A cell can only be fired at once.
- A hit lets you fire again. A miss passes the turn to the opponent.
- Each turn lasts 30 seconds. When the time runs out the game fires at a random cell you have not tried yet; if it hits, your turn continues, otherwise the turn changes.
- A ship is sunk when all of its cells are hit, and the game announces it.

**Winning**

- Sink the whole enemy fleet to win.
- Surrendering (Esc during a match) counts as a loss.

**Quick start:** log in, choose a difficulty, place your five ships, press Confirm, then fire on "Enemy Waters" until one fleet is gone.

## 4. Features

### Accounts

![Login screen](images/screen-login.png)

- **Sign up** with username, e-mail and password. Usernames are 3-50 characters, passwords at least 6, and an e-mail can only be used once.
- **Log in** with either username or e-mail.
- **Remember me** keeps you signed in with a random token stored on your machine. Only a hash of the token is stored in the database, and all remembered sessions are revoked when you reset your password.
- **Forgot password:** enter your e-mail, receive a 6-digit code (valid for 15 minutes, single use), then choose a new password. After 5 wrong codes the code is cancelled and you must request a new one.
- Passwords are hashed with PBKDF2 and never stored as plain text. Every SQL statement is parameterised and all timestamps are stored in UTC.
- If SMTP is not configured in `appsettings.json`, the verification code is shown on screen instead of being e-mailed. This is meant for demos only.

### Matches and leaderboard

![Leaderboard](images/screen-leaderboard.png)

- A match is saved when it finishes, together with its difficulty, result, number of shots and the full shot history.
- The leaderboard ranks players by wins and only lists players who have finished at least one match. The first three places get medals. (The names above are sample data used for the screenshot.)

![Result screen](images/screen-result.png)

### Settings and audio

![Settings screen](images/screen-settings.png)

- Master, music and effects volume, plus a mute switch, are saved to `%AppData%\BattleShip\settings.json`.
- Hit, miss, sunk, win and lose sounds respect the effects volume.

## 5. Bot Algorithms

All bots implement one interface and decide where to shoot from the *public* state of the opponent's board only:

```csharp
public interface IBotStrategy
{
    Cell ChooseTarget(Board enemyBoard);
    void ProcessResult(Cell target, ShotResult result);
}
```

A bot may look at which cells were already fired at, which of those were hits or misses, and which ships have been sunk (sinking is announced, so it knows that ship's length). It **never** reads where an unsunk ship is. None of the three bots keeps hidden state: every turn they rebuild what they need from the board, so a sunk ship never makes them forget hits that belong to another ship.

Minimax is not used: Battleship is a game of incomplete information, because the bot cannot see the opponent's board, so there is no full game tree to search.

### 5.1 Easy: random shooting

**Idea.** Fire at a uniformly random cell that has not been tried yet.

```text
candidates = all cells not yet shot at
return random element of candidates
```

- **Cost:** one pass over 100 cells per turn.
- **Strengths:** never repeats a cell; trivial to understand.
- **Weaknesses:** it ignores hits completely. It usually needs almost every cell before the last ship goes down (95.5 shots on average, see the benchmark below).

### 5.2 Medium: Hunt-Target

**Idea.** Search randomly until something is hit, then concentrate on the area around the hit until the ship is sunk.

It has two modes, chosen from the board every turn:

- **Hunt:** no unsunk hit exists, so it behaves like Easy and fires at a random untried cell.
- **Target:** at least one cell has been hit but its ship is not sunk yet.

In Target mode it builds its candidate list in this order:

1. **Extend a line.** Find every row or column made of two or more consecutive hits and take the untried cell at each end of that run.
2. **Otherwise, probe the neighbours.** Take every untried cell directly above, below, left or right of a hit.
3. Pick one candidate at random. If there is none, fall back to Hunt.

![Medium bot targeting](images/diagram-medium.png)

```text
hits = cells that were hit and whose ship is not sunk
if hits is not empty:
    targets = ends of every straight run of 2+ hits
    if targets is empty:
        targets = untried 4-neighbours of every hit
    if targets is not empty:
        return random element of targets
return random untried cell            # Hunt
```

- **Strengths:** a hit immediately turns into a systematic search, so ships are finished off quickly (60.1 shots on average).
- **Weaknesses:** Hunt is still blind. It does not know which ships remain, so it wastes shots on spaces too small to hold any remaining ship, and it cannot tell when a line of hits belongs to two ships.

### 5.3 Hard: probability heatmap + constraint backtracking + Hunt-Target + BFS

**Idea.** Instead of guessing, count how many ways the remaining ships could still fit on the board and fire where the most arrangements overlap. Four techniques work together.

![HardBot pipeline](images/diagram-hardbot.png)

Every turn `HardBot` runs five steps from scratch.

**Step 1 - Read the public information.** It snapshots the state of every cell (unknown, miss, hit, sunk) and collects:

- the hits whose ship has not sunk yet;
- the lengths of the ships still afloat, which is the default fleet minus the ships already sunk. For example, once a Destroyer is sunk the remaining lengths are `5, 4, 3, 3`.

**Step 2 - Build the probability heatmap.** For each ship length still afloat, each orientation and each starting cell, the bot considers one *placement*. A placement is legal if it stays on the board and does not cover a miss or a cell of an already sunk ship. For each legal placement it adds a score to every untried cell the placement covers. Two ships of the same length (the two 3-cell ships) are computed once and multiplied by their count.

Cells where many placements overlap end up with a high score. On an empty board that is the centre, because a ship can fit through a central cell in more ways than through a corner:

![Probability heatmaps](images/diagram-heatmap.png)

**Step 3 - Keep only placements that can explain the other hits (backtracking).** When hits are already on the board, a placement is only counted if the remaining ships can still be arranged so that *every other* unsunk hit belongs to some ship. This is a small recursive search:

```text
CanExplainHits(uncoveredHits, shipLengths, occupiedCells):
    if uncoveredHits is empty:                return true
    if sum(shipLengths) < count(uncoveredHits): return false     # prune
    target = first uncovered hit (fixed order)
    for each distinct ship length L:
        for each orientation, for each offset so the ship covers target:
            cells = the ship's cells
            skip if illegal, overlapping, or already fully hit    # an unsunk ship has an untouched cell
            if CanExplainHits(uncoveredHits - cells, lengths - L, occupied + cells):
                return true
    return false
```

Because it always resolves one fixed hit first, the branching stays tiny and the check is instant. It throws away impossible theories, for example a placement that would leave a hit with no ship that could own it.

**Step 4 - Weight placements that pass through hits (Target mode).** A placement that covers `k` hits is worth `(1 + 100 * k)` times the base weight, so cells that would extend an already hit ship overwhelmingly beat everything else. This is what turns the heatmap from "search" into "finish the ship". In the middle picture above, a single hit makes the four arms around it glow; in the right picture two hits in a row make the two ends of the line the best targets.

**Step 5 - BFS clusters and frontier, then choose.**

1. A breadth-first search groups hit cells that touch (up, down, left, right) into clusters, so two separate wrecks are tracked separately.
2. The *frontier* of a cluster is the set of untried cells touching it.
3. In **Target mode** (hits exist) the bot only considers frontier cells with a score above zero. In **Hunt mode** (no hits) it considers every untried cell.
4. It takes the highest score, breaking ties randomly. If nothing qualifies it falls back to the best untried cell, then to a random one.

```text
unshot  = all untried cells
hits    = unsunk hit cells
lengths = lengths of ships still afloat
scores  = Heatmap(board, hits, lengths)          # steps 2-4
candidates = hits is empty ? unshot
                           : frontier cells of every BFS cluster with score > 0
return random cell among those with the highest score in candidates
```

- **Cost:** at most about 5 lengths x 2 orientations x 100 start cells of placements per turn, plus the small backtracking check. In a benchmark it took roughly 45 ms per *whole game* (about 1 ms per turn), instantly responsive.
- **Strengths:** uses every bit of public information, adapts as ships sink, handles several ships hit at once, never wastes shots on cells where no remaining ship fits.
- **Weaknesses:** the most complex bot, and it assumes ships are placed uniformly at random; a human who hides ships in unusual patterns can sometimes avoid it for a while.

### 5.4 Comparison

Benchmark: 1000 games per bot against random fleets, counting shots until every ship is sunk (lower is better; 100 is the worst possible).

| Bot | Strategy | Knows which ships remain? | Average shots | Median | Best | Worst |
|---|---|---|---|---|---|---|
| Easy | Random | No | 95.5 | 97 | 61 | 100 |
| Medium | Hunt-Target | No | 60.1 | 60 | 25 | 100 |
| Hard | Heatmap + backtracking + Hunt-Target + BFS | Yes | 44.9 | 44 | 21 | 71 |

![Average shots per bot](images/chart-bot-shots.png)

## 6. Project Structure

![Architecture](images/diagram-architecture.png)

The solution is split into layers; dependencies only point inwards.

- `BattleShip.Domain` holds the game model and rules and knows nothing about the UI or SQL.
- `BattleShip.Application` holds the use case (`GameSession`), the bot interface and the bots, and the repository interfaces. It contains no database code.
- `BattleShip.Infrastructure` implements the repositories with SQL Server.
- `BattleShip.Wpf` contains the views, view models and commands. **Game rules never live in the WPF project**: the UI only displays state and sends commands.

```text
BattleShip.sln
├── src/
│   ├── BattleShip.Domain/           Cell, Ship, Board, Fleet, enums
│   ├── BattleShip.Application/      GameSession, IBotStrategy, Bots/ (Easy, Medium, Hard)
│   ├── BattleShip.Infrastructure/   UserRepository, GameRepository, ShotRepository, appsettings.json
│   └── BattleShip.Wpf/              Views/, ViewModels/, Commands/, Services/, Resources/, Assets/
├── tests/
│   ├── BattleShip.Domain.Tests/     xUnit tests for the domain and the application layer
│   └── BattleShip.Wpf.Tests/        xUnit tests for the view models (Windows only)
├── database/                        numbered SQL scripts (001, 002, 003, 004)
├── images/                          pictures used by this README
└── publish.ps1                      builds the single-file BattleShip.exe
```

The WPF app uses MVVM with a single `MainWindow`: a `NavigationStore` holds the current view model and the window picks the matching view through a `DataTemplate`.

**Database tables**

| Table | Purpose |
|---|---|
| `Users` | accounts: username, unique e-mail, password hash |
| `Games` | one row per finished match: user, difficulty, result, shots, start/finish time (UTC) |
| `Shots` | every shot of a match: who fired, target cell, result, time |
| `PasswordResetTokens` | hashed reset codes with expiry, used flag and failed-attempt counter |
| `UserRememberTokens` | hashed "Remember me" tokens |

## 7. Getting Started

### Requirements

- Windows 10/11 (64-bit).
- SQL Server Express (or Developer / LocalDB) for accounts, saved matches and the leaderboard.
- To build from source: .NET 8 SDK and Git. Visual Studio is optional; VS Code with the C# Dev Kit works too.

### Run from source

```powershell
git clone https://github.com/KietAG67/BattleShipusingC-.git
cd BattleShipusingC-
```

Create the database. The `-I` switch is required (it enables `QUOTED_IDENTIFIER`, which the unique e-mail index needs). Script `003` only adds the team's demo accounts and is optional.

```powershell
sqlcmd -S .\SQLEXPRESS -E -I -i database\001_initial.sql
sqlcmd -S .\SQLEXPRESS -E -I -i database\002_add_email_and_auth_tokens.sql
sqlcmd -S .\SQLEXPRESS -E -I -i database\004_reset_attempts_and_email_index.sql
```

Build, test and run:

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project src/BattleShip.Wpf/BattleShip.Wpf.csproj
```

The connection string lives in `src/BattleShip.Infrastructure/appsettings.json`. Edit the `Server=` part if your SQL Server instance has another name. Without SQL Server the domain and application tests still pass, but login and match saving need the database.

### Build a double-clickable BattleShip.exe

```powershell
.\publish.ps1
```

This produces `dist\BattleShip\BattleShip.exe`, a self-contained single file with its own icon, so the target machine does not need .NET installed. Keep `appsettings.json` next to the exe (it holds the connection string) and run the database scripts on the machine that hosts SQL Server. Put the folder somewhere you can write to, because the app creates a `Resources\Sounds` folder beside the exe on first launch.

### Troubleshooting

| Message | Cause and fix |
|---|---|
| "Cannot connect to the database" | SQL Server is not running or the server name is wrong. Start the `SQLEXPRESS` service or fix `Server=` in `appsettings.json`. |
| "The database is out of date" | A script is missing. Run scripts 001, 002 and 004 in order. |
| Script 002 fails on the e-mail index | You ran `sqlcmd` without `-I`. Run it again with `-I`. |

## 8. Testing and Contributing

```powershell
dotnet test
```

runs 76 tests for the domain and application layers (board rules, shooting, game session, timer, surrender, the three bots) and 20 tests for the WPF view models.

Workflow: `main` is the stable branch and `dev` is the team's integration branch. Work on `feature/<name>`, `fix/<name>` or `docs/<name>` and open a pull request into `dev`. Commit messages start with `feat:`, `fix:`, `test:`, `docs:`, `refactor:` or `chore:`. See [CONTRIBUTING.md](CONTRIBUTING.md) for details.

## 9. Roadmap

- Connect the loading screen to the screen flow.
- Apply the language choice to the whole app instead of the settings screen only.
- Online two-player matches.
- Per-player statistics (accuracy, average shots, win rate by difficulty).
