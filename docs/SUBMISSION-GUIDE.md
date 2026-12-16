# Submission guide (personal notes, not part of the app)

What the brief asks for beyond the code itself.

## 0. Before anything else
- Install **Visual Studio 2022** with the ".NET desktop development" workload (this includes .NET 8).
- Open `GameLibrary.sln`, press F5, try every menu option, then **Test > Run All Tests**.
- Read the code in this order: `Models/Entity.cs` > `Models/Username.cs` > the other models >
  `Interfaces` > `Factories` > `Services` > `Algorithms` / `Sorting` > `Persistence` >
  `Reports` > `UI` > `AppHost.cs`. The README's "System design" section explains the reasoning.
  You need to be able to explain all of it.

## 1. GitHub: "regular commits"
Build up the history in steps rather than one big commit:

1. `Initial solution, Entity base class with Guid IDs, models and interfaces`
2. `Add Username value object and player factory`
3. `Add game and player services with validation and events`
4. `Add crash-safe JSON storage: envelope, backup, retry, recovery`
5. `Add single-instance lock and file logger with rotation`
6. `Add search (binary, prefix, linear) and quick sort with strategies`
7. `Add leaderboard reports (TXT and CSV)`
8. `Add console UI with input re-prompting and cancel`
9. `Add AppHost composition root and Ctrl+C / crash handling`
10. `Add unit test project`
11. `Add README and UML diagrams`
12. Then your own changes, e.g. the fix from your debugging reflection.

```bash
git init
git add <files for step 1>
git commit -m "Initial solution, Entity base class with Guid IDs, models and interfaces"
```
Create an empty repository on GitHub, then:
```bash
git remote add origin https://github.com/<your-username>/GameLibrary.git
git push -u origin main
```

## 2. Agile board (Trello or GitHub Projects)
Columns: **Backlog > To Do > In Progress > Testing > Done**. One card per commit above, plus cards for
"UML diagrams", "Design document", "Debugging reflection" and "Screencast". Screenshot the board at a
few points as the cards move.

## 3. UML for the design document
Open `docs/uml-viewer.html` (needs internet), or paste each `docs/*.mmd` file into https://mermaid.live
and export PNG/SVG:
- `class-diagram.mmd`: Entity > Player > Casual/Pro, generic repository, interfaces, Username value object
- `sequence-record-session.mmd`: the core "record gameplay stats" process, including the safe save
- `sequence-load-data.mmd`: start-up: instance lock, recovery from damaged files, validated loading

**Design document ideas** (this module is about design, so explain your decisions):
- Why Guid IDs instead of 1, 2, 3 (collisions, reuse after delete), and how short IDs keep them usable
- Why `Username` is a value object (invalid usernames cannot exist; case-insensitive equality built in)
- The save process (temp file > flush > `File.Replace` > `.bak`) and what happens if power fails at each step
- The table of risks and design responses from the README
- The known limitation: the backup is one save behind

## 4. Unit test screenshots
Test Explorer > Run All, then screenshot the green results (43 tests, 63 cases).

## 5. Debugging reflection (do this yourself in Visual Studio)
Use a real bug you hit. If you need one to reproduce, try this:

- In `SearchAlgorithms.BinarySearch` (the version with `out int comparisons`), change
  `low = mid + 1;` to `low = mid;`.
- Run `BinarySearch_ReturnsIndexOrMinusOne`. The case that searches for 13 never finishes: the loop gets
  stuck when `low` and `high` are next to each other. In the app, every lookup by ID would hang.
- Set a **breakpoint** on the `while` line and add `low`, `mid` and `high` to the **Watch** window. Step
  with F10 and watch `low` stop changing. Use the **Call Stack** to see where the call came from
  (e.g. `JsonRepository.IndexOf` < `GetById` < `PlayerService.GetPlayer`).
- Put back `mid + 1`, re-run the tests and confirm they pass. Take one or two screenshots: the breakpoint
  with the Watch window, and the passing tests.

## 6. Screencast
Follow `docs/SCREENCAST-SCRIPT.md` (timed, about 9:30).

## 7. Academic declaration
The brief requires you to declare any use of AI on the Canvas form. Declare that this solution was
produced with an AI assistant, and make sure you can explain every part of it in the screencast.
