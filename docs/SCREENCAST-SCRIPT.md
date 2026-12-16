# Screencast script: 10 minutes (Game Library & Player Stats Manager)

**Target: about 9:30**, so you have room to spare under the 10-minute limit.
Each section has **DO** (what to click or type) and **SAY** (roughly what to say). Put the SAY parts
in your own words. This module is Systems *Design*, so the "why" matters as much as the "what".

---

## Before you press record (not recorded)

1. Open `GameLibrary.sln` in Visual Studio 2022 and **build** it (Ctrl+Shift+B).
2. Delete the old data folder so the app starts fresh and offers sample data:
   `GameLibrary/bin/Debug/net8.0/data`
3. Run **Test > Run All Tests** once so Test Explorer is ready, then close it.
4. Open these files in tabs: `Entity.cs`, `Username.cs`, `Player.cs`, `ProPlayer.cs`,
   `JsonFileStore.cs`, `SearchAlgorithms.cs`, `PlayerSortStrategies.cs`, `PlayerFactory.cs`,
   `PlayerService.cs`, `AppHost.cs`
5. Make the console font large (console window > Properties > Font, size 18 or more).
6. In OBS, record the whole screen at 1080p and test your microphone.

Sample players: NovaStrike, Ghost_Byte, ZaraBlade (Pro); PixelPanda, LunaQuest, TurboTom, NewbieNed (Casual).
Games are picked from a numbered list sorted by title. **Star Miner** (added in the demo) will be number **7**.

IDs are random Guids, so they are different every run. Always pick players by **username**, or read
the short ID from the table on screen.

---

## 1. Introduction and architecture (0:00 – 0:50)

**DO:** Show Visual Studio with Solution Explorer expanded.

**SAY:**
> "This is my CET2007 assignment, Scenario 1: a Game Library and Player Statistics Manager for an
> indie game studio, built as a C# console application. It stores games and players, records
> gameplay sessions, and produces leaderboards and reports."
>
> "I designed it in layers. The UI only reads input and shows results. The services hold the
> business rules. The domain classes protect their own data. The persistence layer handles files
> behind interfaces. AppHost creates and connects everything, which keeps Program.cs to one line.
> Each layer only talks to the one below it, so for example the services never touch a file."

**DO:** Click `Program.cs`, then `AppHost.cs` for 2 seconds each.

---

## 2. Main features (0:50 – 3:30)

**DO:** Press **F5**. Type `y` to load sample data. Then `4`.

**SAY:** "These are the players. Every player has a Guid ID. The table shows a short version of it,
like Git does with commit hashes. I'll explain why I used Guids shortly."

### Register: errors are prevented, not just caught
**DO:** `1` → type `novastrike`
**SAY:** "Usernames must be unique, ignoring case. The app checks straight away and asks again. It
doesn't crash, and it doesn't make me fill in the rest of the form first."
**DO:** type `ab`
**SAY:** "Too short. Same thing: explained, then asked again."
**DO:** type `DemoGamer` → `1` (Casual) → `4` (Racing)
**SAY:** "Registered, with its full ID and short ID."

**DO:** `1` → `ProDemo` → `2` (Pro) → `Blue Sharks`

### Add a game
**DO:** `2` → `Star Miner` → `1` (Action) → `2025`

### Record sessions: the core process
**DO:** `3` → `demogamer` → `7` (Star Miner) → `2.5` → `12000`
**SAY:**
> "I pick the player by username, and the game from a numbered list, so there is no ID to mistype.
> This is the process in my sequence diagram. The service finds both records and validates the hours
> and score before changing anything. Then it updates the stats, saves, and raises events. Because
> this is a new high score, the console shows this message, and the logger writes it to the log."

**DO:** `3` → `demogamer` → `7` → `30`
**SAY:** "A session can't be longer than 24 hours, so it asks again."
**DO:** `1.5` → `8000`
**SAY:** "Lower than 12,000, so the high score stays the same. Only the hours and sessions change."

**DO:** `3` → `nobody` → then press **Enter** on the empty prompt
**SAY:** "An unknown player asks again. Pressing Enter cancels safely, and nothing is changed."

### Update and delete
**DO:** `10` → `ProDemo` → `2`
**SAY:** "Pro players can record tournament wins."
**DO:** `10` → `DemoGamer`
**SAY:** "For a Casual player the tournament option isn't even offered. The mistake can't be made."
**DO:** `1` → press **Enter** (cancel)

**DO:** `11` → `NewbieNed` → `y`
**SAY:** "Deleting shows exactly who will be deleted and asks for confirmation."

---

## 3. System design: IDs and robust storage (3:30 – 6:00)

### Guid IDs
**DO:** Switch to `Entity.cs`.
**SAY:**
> "Every stored object inherits from this abstract Entity class, which gives it a Guid ID. With
> numbers like 1, 2, 3, two copies of the data can both create 'player 8', which is a collision.
> And with 'highest ID plus one', deleting the last player and adding a new one reuses the old ID, so
> old log entries point at the wrong person. A Guid is 128 random bits: it never collides in
> practice, it's never reused, and there is no counter that could be lost. I have a unit test that
> deletes a player and checks the next one gets a different ID."

**DO:** Back in the app, `4`, then `5` and type the **first 4 characters** of any short ID in the table.
**SAY:**
> "Typing a whole Guid isn't practical, so you can type the start of one. The repository keeps players
> sorted by ID, so this uses a binary search. It compared only a few of the IDs. If two IDs share the
> start, the app asks for more characters instead of guessing."

### Username value object
**DO:** Switch to `Username.cs`.
**SAY:** "A username is a value object. It can only be created through Create, which validates it,
and equality ignores case. So 'NovaStrike' and 'novastrike' are equal by design, and no code can
forget to compare them properly."

### Safe saving
**DO:** Exit with `0`. Open the `data` folder and show `players.json`, then `players.json.bak`.
**SAY:**
> "Each file has a schema version, save time and record count around the data. Saving writes to a
> temporary file, forces it onto the disk, then swaps it in with File.Replace, and the previous
> version becomes the .bak. If the power goes at any moment, there is always a complete file. If a
> file is briefly locked, by antivirus or OneDrive for example, it retries."

**DO:** Press **F5** to start the app. While it is running, press **Ctrl+F5** to start a second copy.
**SAY:** "A second copy is refused. Otherwise both would load the same data, and whichever saved last
would wipe out the other's changes. That's called a lost update."

**DO:** Close the second window. Type `0` in the first one. Open `players.json`, delete the first `{`,
save, and press **F5**.
**SAY:**
> "Now the file is damaged. The app keeps a copy of the damaged file, loads the backup, repairs the
> main file and tells me. One trade-off: the backup is the previous save, so the last change can be
> lost. Here NewbieNed is back, because deleting him was the last change. I documented that limitation.
> A file saved by a newer version is refused without being touched, and a single bad record is skipped
> instead of losing the whole file."

**DO:** Point at the warning and the `players.json.corrupt-…` file. Open `activity_log.txt` and scroll
to the bottom.
**SAY:** "Every action and problem is logged with a timestamp."

---

## 4. Search and sort (6:00 – 7:10)

**DO:** `6` → `pix`
**SAY:** "Username search is a linear search, O(n). It has to check every player because it matches
part of the name in any case."

**DO:** `7` → `2` (best score)
**SAY:** "Sorting uses my own quick sort. The algorithm is written once. The Strategy pattern plugs in
the ordering: username, score, hours, points or date joined. Quick sort isn't stable, so each strategy
breaks ties by ID to keep the order the same every time."

**DO:** `13` → `1`
**SAY:** "This compares my quick sort and insertion sort with the built-in sort on 3,000 records. All
three give the same order. Insertion sort is O(n squared), so it's much slower."

---

## 5. Reports (7:10 – 7:40)

**DO:** `8` → `5`, then `9`, then open the `.csv`.
**SAY:** "Leaderboards for top scores and most active players, exported as TXT and CSV. Both writers
implement IReportWriter, so a new format would just be a new class."

---

## 6. Unit tests (7:40 – 8:30)

**DO:** Exit (`0`). **Test > Run All Tests**. Expand Test Explorer.

**SAY:**
> "There are 43 tests, 63 cases including theories, and they all pass. Besides the normal behaviour,
> they test the design decisions: a thousand Guids are all unique, deleted IDs aren't reused, an
> ambiguous short ID is refused, a failing disk keeps the change and saves it later, a damaged file is
> restored from the backup, a newer file version is left untouched, and a second copy is locked out."
>
> "The service tests use an in-memory repository and a fixed clock, through the IRepository and IClock
> interfaces. That's dependency injection paying off."

**DO:** Open `PersistenceAndReportTests.cs` → `Load_DamagedFile_RestoresFromBackup…`.

---

## 7. Design patterns and OOP (8:30 – 9:40)

**DO:** Switch through the files as you mention them.

**SAY:**
> "The design patterns I used:"
>
> "**Repository**: the services use IRepository and never touch files. That separation made the
> in-memory tests possible."
>
> "**Factory**: PlayerFactory is the one place that creates a Casual or Pro player and assigns the
> Guid. It's used for new players and when loading, so a new type only needs changing here."
>
> "**Strategy**: one sorting algorithm with the ordering plugged in."
>
> "**Observer**: the services raise events. The logger and the high-score message listen, and the
> services don't know about either."
>
> "**Value Object**: Username, so invalid names can't exist."
>
> "For OOP: Entity and Player are abstract, Casual and Pro inherit from Player, and ProPlayer
> overrides RankingPoints. That's polymorphism. Stats have private setters and only change through
> validated methods. That's encapsulation. My overall approach was to prevent errors by design, not
> just catch them. Thanks for watching."

**DO:** Stop recording.

---

## Tips
- Rehearse once with a timer. If you run long, shorten section 2 (skip the delete or the cancelled rename).
- Pause for a moment after each result so it's readable in the video.
- If something goes wrong, keep going and explain it. Handling it calmly shows you understand the code.
- Export as **MP4** (OBS: Settings > Output > Recording Format > mp4).
