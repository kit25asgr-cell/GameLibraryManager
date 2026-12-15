# Game Library & Player Stats Manager

A C# (.NET 8) console application for a small indie game studio. It keeps a library of games,
registers players, records their gameplay sessions (hours played and scores), and produces
leaderboards of the top scorers and the most active players. Data is stored in JSON files that
survive crashes, damaged files and a second copy of the app; important actions are logged.

*(CET2007 Systems Design and Development, Scenario 1.)*

---

## How to run

### Visual Studio 2022
1. Open `GameLibrary.sln`.
2. Make sure **GameLibrary** is the startup project (right-click it, then **Set as Startup Project**).
3. Press **F5**. On the first run, answer **y** to load 6 sample games and 7 sample players.

### Command line (needs the .NET 8 SDK)
```bash
dotnet run --project GameLibrary
```

### Unit tests
**Test > Run All Tests** in Visual Studio, or `dotnet test` (43 tests, 63 test cases).

### Files
In a `data` folder next to the program (e.g. `GameLibrary/bin/Debug/net8.0/data/`):

| File | Contents |
|---|---|
| `players.json`, `games.json` | The data, wrapped in a versioned envelope (see below) |
| `*.json.bak` | The previous good save of each file, used for automatic recovery |
| `*.json.corrupt-<time>` | A damaged file, kept for inspection when it could not be read |
| `activity_log.txt` | One timestamped line per action and error (rotated at 1 MB) |
| `reports/leaderboard-*.txt` / `.csv` | Exported reports |
| `.lock` | Held while the app runs, so a second copy cannot use the same data |

---

## Features

| Feature | Where in the code |
|---|---|
| Register Casual / Pro players (unique usernames, Guid IDs) | `PlayerService.RegisterPlayer`, `PlayerFactory`, `Username` |
| Add games (unique titles, Guid IDs) | `GameService.AddGame` |
| Record a session: adds hours, keeps the best score per game | `PlayerService.RecordSession`, `GameStats` |
| Find a player by full or short ID (**binary search**) | `SearchAlgorithms.BinarySearch`, `BinarySearchPrefix` |
| Search by username (**linear search**) | `SearchAlgorithms.LinearSearch` |
| Sort players 5 ways (**manual quick sort** + strategies) | `SortingAlgorithms.QuickSort`, `PlayerSortStrategies` |
| Compare quick sort, insertion sort and `List.Sort` | Menu option 13, `SortBenchmark` |
| Leaderboards and TXT + CSV export | `ReportService`, `TxtReportWriter`, `CsvReportWriter` |
| Rename, tournament wins (Pro only), delete with confirmation | `PlayerService`, `GameLibraryApp` |

---

## System design

The project is organised in layers. Each one only talks to the layer below it, through interfaces:

```
UI            GameLibraryApp, ConsoleMenu, ConsoleInput      reads input, shows results, no rules
Services      PlayerService, GameService, ReportService      business rules, validation, events
Domain        Entity, Player, CasualPlayer, ProPlayer,        data plus the rules that protect it
              Game, GameStats, Username
Persistence   IRepository, JsonRepository, JsonFileStore     storage, behind interfaces
Composition   AppHost (+ one-line Program.cs)                creates and connects everything
```

### 1. Identity: Guid IDs

Every stored object inherits from the abstract **`Entity`** class, which gives it a `Guid Id`.

| Problem with 1, 2, 3... IDs | How the Guid design solves it |
|---|---|
| **Collisions**: two copies of the data (or two users) both create "player 8" | A Guid is 128 random bits. A clash is so unlikely it can be ignored, and no central counter is needed. |
| **Reuse**: "highest ID + 1" gives a new player the ID of a deleted one, so old logs and reports point at the wrong person | A Guid is never reused. There is a unit test for this (`DeleteThenRegister_NeverReusesAnId`). |
| **Counter in a file**: the counter can be lost or corrupted | Nothing to store. |
| **Empty or default IDs** | `Entity` rejects `Guid.Empty`. |

**Usability.** A Guid is 36 characters, so the console shows an 8-character **short ID** (as Git
does with commit hashes). Players can be picked by username, full ID or any unique start of the ID
(at least 4 characters). If a short ID matches two players, the app lists them and asks for more
characters instead of guessing. Games are picked from a numbered list, so users never type a game ID.

**Searching.** Repositories keep their list **sorted by the ID's hex text**, so both an exact ID and
a short ID are found with **binary search**: O(log n). A short ID uses a "lower bound" binary search,
because all IDs sharing a prefix sit next to each other in the sorted list.

Entity equality is based on the ID: two objects with the same Guid are the same player.

### 2. Making invalid states impossible

Preventing errors is better than catching them:

- **`Username` value object.** A `Username` can only be created through `Username.Create`, which
  trims it and checks the length and characters. Equality ignores case, so "NovaStrike" and
  "novastrike" are equal by design. No method can forget to compare case-insensitively.
- **Encapsulation.** `GameStats` and `Player` have private setters and a private stats list. The only
  way to change them is through methods that validate first: hours must be over 0 and at most 24,
  scores from 0 to 999,999,999, and a high score is never lowered.
- **Validate before changing.** `RecordSession` looks up both the player and the game and checks the
  numbers before anything is modified. A failed operation leaves nothing half-done (there are tests for this).
- **Constructors validate.** A `Game` without a title, or a `ProPlayer` without a team, cannot exist.

### 3. Robust file storage (`JsonFileStore`)

| Risk | Design response |
|---|---|
| App or PC stops in the middle of a save | Write to `*.tmp`, flush it to the disk, then swap it in with `File.Replace`. Either the old or the new file is complete, never half of one. |
| Save fails (disk full, no permission) | `DataFileException` with a clear message. The change stays in memory, `HasUnsavedChanges` stays true, and the next save or exit tries again. |
| File briefly locked (antivirus, OneDrive, editor) | Retry up to 3 times with an increasing delay. |
| File damaged (bad JSON, wrong shape, missing records) | Keep a `*.corrupt-<time>` copy, load the `.bak` backup, warn the user and log it. |
| File missing | Load the backup if there is one, otherwise start empty (first run). |
| Records deleted or added by hand | The envelope stores `RecordCount`. A mismatch counts as damage. |
| One bad record (empty title, duplicate username, empty ID) | Skip just that record, warn, keep the rest. |
| File saved by a newer version of the app | `SchemaVersion` check: refuse to start and leave the file untouched. |
| Two copies of the app at once (lost updates) | `SingleInstanceLock` holds `data/.lock` with `FileShare.None`. A second copy is refused. |
| Stats pointing at a game that no longer exists | Detected at startup, kept, and shown as "(unknown game)". |
| Log grows forever | Rotated at 1 MB. Logging failures never crash the app. |

Each data file looks like this:
```json
{ "SchemaVersion": 1, "SavedAtUtc": "2026-12-14T08:08:11Z", "RecordCount": 8, "Items": [ ... ] }
```
Models are not serialised directly. The repositories copy them into simple **DTOs**, so the models can
keep private setters, and loading always goes back through the validating constructors and the factory.

**Known limitation:** the `.bak` is the *previous* save. If the latest file is damaged, recovering
from the backup can lose the most recent change. The user is told when this happens.

### 4. Error handling

- One exception hierarchy (`GameLibraryException` and subclasses) for expected problems. The menu
  shows the message and carries on.
- Prompts re-ask until the input is valid. Pressing Enter on an empty prompt cancels safely
  ("Cancelled. Nothing was changed.").
- Unexpected exceptions are logged with details, and the app keeps running.
- `AppHost` handles Ctrl+C and crashes by logging them and making one more save attempt. It returns
  exit code 1 if the app cannot start.

### 5. Object-oriented principles

- **Abstraction and inheritance:** `Entity` → `Player` (abstract) → `CasualPlayer` / `ProPlayer`,
  and `Entity` → `Game`. Generic `JsonRepository<TEntity, TDto>` → `PlayerRepository` / `GameRepository`.
- **Polymorphism:** `RankingPoints` and `Describe()` are overridden by `ProPlayer` (1.5× points plus
  50 per tournament win). Reports and sorting call them without checking the type. Report writers
  override `BuildContent`. Repositories override `ToDto`, `FromDto` and `CheckCanLoad`.
- **Encapsulation:** private setters, a read-only view of the stats list, value objects.
- **Interfaces and dependency injection:** services receive `IRepository<T>`, `IClock`,
  `IAppLogger`, `IPlayerSortStrategy` and `IReportWriter` through their constructors. That is why the
  tests can use in-memory repositories and a fixed clock.
- **Single responsibility:** `Program.cs` is one line, `AppHost` wires things up, the UI has no rules,
  and the services have no console code.

### 6. Design patterns

| Pattern | Where | Why |
|---|---|---|
| **Repository** | `IRepository<T>`, `JsonRepository`, `PlayerRepository`, `GameRepository` | Separates the business logic from storage. It made the in-memory tests possible, and storage could change (e.g. to a database) without touching the services. |
| **Factory** | `PlayerFactory` | One place decides which `Player` subclass to build and creates the Guid. Used for new players and for loading, so a new player type is added in one place. |
| **Strategy** | `IPlayerSortStrategy` and 5 strategies | One quick sort, with the ordering plugged in. A new ordering is a new small class. |
| **Observer** | `IActivitySource` events, `ActivityLogListener`, the console's high-score message | Services announce events without knowing who listens. Logging and notifications are added without changing the services. |
| **Value Object** | `Username` | Rules and case-insensitive equality defined once, so invalid usernames cannot exist. |

### 7. Algorithms

| Algorithm | Used for | Complexity |
|---|---|---|
| Binary search | Exact ID lookup in every repository operation | O(log n) |
| Binary search, lower bound | Short-ID lookup (menu option 5 shows the comparison count) | O(log n + k) |
| Linear search | Username "contains" search, uniqueness checks | O(n) |
| Quick sort (manual, middle pivot, recurses into the smaller side) | All player sorting, leaderboards | O(n log n) average |
| Insertion sort (manual) | Game list by title (small list), benchmark comparison | O(n²) |

Quick sort is not stable, so every strategy breaks ties by ID to keep the order the same on every run.

---

## Project structure

```
GameLibrary.sln
├── GameLibrary/
│   ├── Program.cs           One line
│   ├── AppHost.cs           Composition root, single-instance lock, Ctrl+C/crash handling
│   ├── AppPaths.cs, SampleData.cs
│   ├── Models/              Entity, Username, Player, CasualPlayer, ProPlayer, Game, GameStats
│   ├── Interfaces/          IRepository, IClock, IAppLogger, IActivitySource, IPlayerSortStrategy, IReportWriter
│   ├── Factories/           PlayerFactory
│   ├── Services/            PlayerService, GameService, activity events
│   ├── Persistence/         JsonFileStore, JsonRepository, Player/GameRepository, DTOs, SingleInstanceLock
│   ├── Algorithms/          SearchAlgorithms, SortingAlgorithms, SortBenchmark
│   ├── Sorting/             Sort strategies
│   ├── Reports/             ReportService, TXT and CSV writers
│   ├── Logging/             FileLogger, ActivityLogListener
│   ├── Exceptions/          Exception hierarchy
│   └── UI/                  GameLibraryApp, ConsoleMenu, ConsoleInput
├── GameLibrary.Tests/       xUnit tests
└── docs/                    UML (Mermaid), submission guide, screencast script
```

## Unit tests

| Area | Examples |
|---|---|
| Domain | High-score rule; invalid hours and scores change nothing; `Username` rules and case-insensitive equality; 1,000 Guids are unique; empty Guid rejected; polymorphic ranking points |
| Services | Usernames unique in any case; deleted IDs never reused; lookup by username, full ID and short ID; ambiguous short ID refused; failed save marked for retry; observer events |
| Algorithms | Binary search hits and misses with a comparison limit; prefix block search; quick sort against `List.Sort` on random, sorted and reversed data |
| Persistence | Save/load round trip; `.bak` created and no `.tmp` left; failing disk then retry; damaged file restored from backup; no backup; record count mismatch; newer schema refused and untouched; bad and duplicate records skipped; single-instance lock; one log line per entry |
| Reports | Leaderboard contents, both export formats, CSV escaping |
