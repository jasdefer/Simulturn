# AGENTS Guide for Simulturn
This file is for coding agents working in this repository.
Use it as the default workflow and style baseline.

## Repository Snapshot
- Solution: `Simulturn.sln`
- Runtime: .NET 11 (`net11.0`, C# 15), SDK pinned in `global.json`
- Core project: `Source/Simulturn.Core/Simulturn.Core.csproj`
- Bots: `Source/Simulturn.Bots` (library: bot contract, catalog, one match)
- Lab: `Source/Simulturn.Lab` (console app for studies that are not tests; the first one is the arena)
- Web: `Source/Simulturn.Web` (ASP.NET server, serves the app) and `Source/Simulturn.Web.Client` (Blazor WebAssembly, the UI)
- Aspire: `Source/Simulturn.AppHost` (starts the server with the dashboard), `Source/Simulturn.ServiceDefaults` (telemetry and health checks of the server), `Source/Simulturn.Web.Client.ServiceDefaults` (telemetry of the client)
- Test projects: `Test/Simulturn.Core.Test` (engine, including the random games against the invariants), `Test/Simulturn.Bots.Test` (match), `Test/Simulturn.Lab.Test` (arena), `Test/Simulturn.Web.Client.Test` (the pure functions of the UI and the contrast of the stylesheet), `Test/Simulturn.Test.Common` (shared fixtures)
- Test strategy: `docs/test-strategy.md` (read before adding tests)
- Console project: `Test/Simulturn.Core.Console/Simulturn.Core.Console.csproj`
- Test stack: TUnit + Shouldly
- Shared project settings (`TargetFramework`, `Nullable`, `ImplicitUsings`, `EnforceCodeStyleInBuild`) live in `Directory.Build.props`; package versions in `Directory.Packages.props` (central package management)
- Work items: `workdown-items/` (ideas and their recorded decisions, one file each), `views/` (overviews rendered from them)

## Build / Lint / Test Commands
Run commands from repo root.

### Build, test, format
```bash
dotnet build Simulturn.sln
dotnet test Simulturn.sln
dotnet test Test/Simulturn.Core.Test/Simulturn.Core.Test.csproj
dotnet format Simulturn.sln
```
`.editorconfig` at the repo root enables CA1852 (seal internal types) and the file-scoped namespace rule; `EnforceCodeStyleInBuild` turns style violations into build warnings.

### Run one test (important)
TUnit ignores `--filter`. Use the tree node filter after `--`; the pattern is `/Assembly/Namespace/Class/Method` and `*` matches a whole segment.
```bash
dotnet test Test/Simulturn.Core.Test/Simulturn.Core.Test.csproj -- --treenode-filter "/*/*/*/CancelTrainingsAfterCompoundDestruction"
dotnet test Test/Simulturn.Core.Test/Simulturn.Core.Test.csproj -- --treenode-filter "/*/*/GameStateTest/*"
dotnet test Test/Simulturn.Core.Test/Simulturn.Core.Test.csproj --list-tests
```

### Run console harness
```bash
dotnet run --project Test/Simulturn.Core.Console/Simulturn.Core.Console.csproj
```

### Run the lab
The first argument is the study, `--profile` picks a profile of `Source/Simulturn.Lab/appsettings.json` (default `quick`), any other `--Key value` replaces a value of the profile. The result goes to `measurements/` (not in git). `arena` prints the win rates and the comparison of its games and writes four files: the rows as JSON, one line per game and bot (`-games.csv`), the comparison (`-comparison.csv`) and the games to look at (`-picks.csv`).
```bash
dotnet run --project Source/Simulturn.Lab -c Release -- arena
dotnet run --project Source/Simulturn.Lab -c Release -- arena --profile full --MapSeeds 500
```
`replay` plays one game of an arena profile again: the first two of `--Bots`, the first of `--Maps`, `--MapSeed` and `--Seat` (the seat of the first bot). It prints the matter ledgers of the game, writes the ledgers and holdings of every turn as CSV and the course of the game (every fight and destruction, every `--Every` turns what the bots hold, default 10) as text.
```bash
dotnet run --project Source/Simulturn.Lab -c Release -- replay --Bots random,idle --Maps Guarded --MapSeed 2 --Seat 1
```

### Run the web app
Aspire starts the server, which serves the client, and prints the link to its dashboard. The app is at `https://localhost:7002`.
```bash
dotnet run --project Source/Simulturn.AppHost
```
Stop the AppHost before building: the running server locks its files, the build fails, and the next builds can fail with a missing `Simulturn.Web.Client.<hash>.pdb`. `dotnet build-server shutdown` clears that.
A release build without Aspire, reachable from other devices of the network (a phone); `/measurement` only says something on such a build. Start it from its folder, where it finds `wwwroot`, and over HTTPS: a browser starts the .NET runtime only on HTTPS or on `localhost`. The phone opens `https://<address>:5443` and warns once about the development certificate:
```bash
dotnet publish Source/Simulturn.Web -c Release -o publish
cd publish
dotnet Simulturn.Web.dll --urls https://0.0.0.0:5443
```

### Checks on a pull request
`.github/workflows/checks.yml` runs the job `build-and-test` on every pull request against `develop`, on every push to `develop` and by hand. It fails on a build error, a warning, a failing test or a file `dotnet format` would change. Run the same before a push:
```bash
dotnet restore Simulturn.sln
dotnet build Simulturn.sln -c Release --no-restore -warnaserror
dotnet test Simulturn.sln -c Release --no-build
dotnet format Simulturn.sln --verify-no-changes --no-restore
```
A warning is an error only there; a local build without `-warnaserror` still shows it as a warning.
The ruleset `develop needs green checks` of the repository on GitHub lets a pull request into `develop` only when `build-and-test` passed; nobody is exempt and nothing is pushed to `develop` directly. It is a setting of the repository, not a file: renaming the job means changing the ruleset too.

## Project Structure Expectations
- `Source/Simulturn.Core/Rules/Model/` holds data only: `GameState` and `PlayerState` have no rule logic
- Everything that applies rules lives in `Source/Simulturn.Core/Rules/Engine/` (namespace `Simulturn.Core.Rules.Engine`): `TurnResolution.Resolve` (one turn, one named method per phase), `Combat.Fight` (the fight rule, armies and upgrade levels only; `Combat.Duel` for the details of two armies), `Movement` (the movement range), `Costs` (the price of orders), `Harvest` (the income), `Occupancy` (what a pending order keeps busy), `Schedule` (when an order completes), `Orders` (what a player can still order), `Destruction` (destroyed buildings), `Standing` (defeat and the outcome of the game), `CommandValidator.Validate`, `StateValidator.Validate`, `FogOfWar` (player view, visibility)
- A rule a client needs is a static function in `Engine` that gets the settings and the values it needs, nothing else. The turn resolution, the command validation and a client (a UI, a bot) call the same function; none of them computes the rule itself. A client that only holds its view can call every one of them
- `Combat.Fight(settings, combatants)` is the only way to compute a fight. The turn resolution passes the armies of a hexagon with the true upgrade levels, a client that forecasts a fight passes what its player knows; both get a `FightReport`. Everything an upgrade does to a fight is applied inside `Combat`
- A fight is every army of the hexagon against every other one. `Combat.Duel(settings, first, second)` holds the rule for two armies and gives a `DuelReport` with everything it computes on the way; `Combat.CounteredBy` is the only place of the counter triangle. Only the strengths are fractions, every amount of units is whole. `Duel` explains a fight (a UI, an analysis), it never replaces `Fight`; its phases are private
- `Costs` holds the price of orders as an `OrderCost(Matter, Space)`: `Training`, `Construction` and `Research` for one order, `Costs.Of` for a command or for all commands of a turn. `Costs.TrainingPrices` and `Costs.ConstructionPrices` are the price lists, the matter of one unit or building per type, and the only place that reads the prices from the settings; everything else in `Costs` and the prices of the `TurnReport` come from them. `CommandValidator` checks it, `TurnResolution` pays it, a client budgets with it. An upgrade that changes a price is applied there
- `Harvest.Of` holds the income rule for one hexagon, `Harvest.Capacity` the limit of the harvesters. `Harvest.Forecast(view, commands)` gives a client the income of the turn with the orders entered so far
- `PlayerTurn` (internal) holds the part of a turn that concerns one player alone: income, payment, the orders that are queued and the ones that complete, the movements. It gets the settings, the turn, the player and the matter left, no game state. `TurnResolution` runs it for every player and then resolves what the players do to each other (fights, destructions, canceled researches, defeats); these phases are written nowhere else
- `Outlook.At(view, commands, turn)` gives the `PlayerState` the player of a view has at the start of a later turn if nobody interferes: it lets the turns pass with `PlayerTurn` and writes out no rule. A client asks a later turn with the same function as the current one (the free space, the matter, what is free on a hexagon) and passes that state; there is no function of its own for "X in turn T". `Harvest.Forecast` is the income phase of `PlayerTurn` for the current turn
- `Occupancy` holds the occupancy rules, what a pending order keeps busy until it completes (training slots, dots, research, space). A function gets the values of one hexagon and says what is free; a negative value means the rule is broken. `StateValidator` asks with the state, `CommandValidator` with the state plus the commands. No validator writes out a comparison that is a rule: it asks the function of the rule
- `Orders.Possible(view, commands)` tells a client what it can still order after the commands entered so far: the budget left (`Costs.Budget`) and per hexagon a `PossibleHexagonOrders`, which has the shape of a `Command` with limits in place of amounts (`Training`, `Construction`, the upgrades of `Research`, the `Movable` army; the destinations come from `Movement.Destinations`). Every limit stands for its order alone: any single order up to its limit keeps the commands valid, two together may not. So a client takes one order, adds it to its `CommandsBuilder` and asks again. `Orders` writes out no rule: the limits come from `Occupancy` and `Costs`, a research is put to the validator (`CommandValidator.AcceptsResearch`). A new command rule needs its limit there, and `OrderInvariants` in the random games fails when what is offered and what is valid differ
- `Schedule` gives the turn in which an order completes (`TrainingCompletion`, `ConstructionCompletion`, `ResearchCompletion`); the turn an order is given in is the first turn of its duration
- A `Command` is everything a player orders on one hexagon in one turn, an order is a single entry of it (a training, a construction, a research, a `MovementOrder`)
- Commands are mutable only while a client enters them: a `CommandsBuilder` (`Rules/Model/Commands`) collects the orders of a turn (`Train`, `Construct`, `Research`, `Move`), `Commands` is its read-only view to ask the engine with, `ToImmutable` is what is handed in. The builder checks no rule. Every engine function takes the commands as `IReadOnlyDictionary<Hexagon, Command>`, which fits the view of a builder and the commands handed in alike; none changes them
- `Destruction.Of(settings, upgradeLevels, army, compound)` gives the buildings an army destroys, with the upgrade levels of its owner; the turn resolution calls it for the armies left after the fights, with the levels from the start of the turn like a fight, so a research that completes in a turn counts from the next one
- `Standing.IsDefeated` and `Standing.Of(state)` hold the rule of defeat: a player without a building and without a pending construction is defeated, the game runs while at least two players are not. The defeat is final and never stored: a defeated player takes no more orders (`PlayerDefeated`), so nothing can be built again. The pending researches end, the armies stay where they are and fight when attacked. `GameState` has no `IsGameOver`; the standing is part of every `PlayerGameState`
- The rules of the game live in `Source/Simulturn.Core/Rules/`: `Model` (the data the rules read and write: settings, commands, state, reports, validations), `Engine` (the logic) and `Extensions` (helpers on the types of the rules, namespace `Simulturn.Core.Rules.Extensions`). They depend on nothing else in `Core`. Everything around the rules is a folder per topic that holds its data and its functions together and depends on the rules, never the other way: `Play` (the course of a game), `Assessment`, `Analysis`, `Setup`
- The course of a game lives in `Source/Simulturn.Core/Play/` (namespace `Simulturn.Core.Play`) and is infrastructure around the rules, not a rule: `Game` is one running game, the only class that holds one and the only way to play a turn. Every player submits (`game.Submit`), the last awaited submission resolves the turn; `Submit` validates with `CommandValidator` and resolves with `TurnResolution`, it applies no rule itself, and its `SubmissionAnswer` holds nothing of the state. `Match.Play`, the console harness and the random games all go through it; nobody collects the commands of a turn and resolves them on its own. `Game` is not thread-safe and stores nothing beyond the open turn: a state follows from the settings and the commands of all turns before it
- A neutral army (`HexagonSettings.NeutralArmy`, `GameState.NeutralArmies`) guards its hexagon: it never moves, has no upgrades, destroys no buildings and is no player. Whoever enters the hexagon fights it through `Combat.Fight`; wherever armies are keyed by player id (combatants, `FightReport`, `OpponentUnitCounts`) it has the reserved id `Neutral.Id`. The start armies are in the settings and open to all players, during the game a player sees the unit count like the units of an opponent. No start hexagon holds a neutral army
- `GameSettings.SeatOrder()` gives the players of the settings in seat order (everyone who starts on a hexagon, sorted by id) and is the only place that puts the players in an order. The order means nothing to the rules. Who sits on a seat (a bot, a user) is never part of the settings: whoever runs the game holds that (`Match.Play` gets the bots per player id, the arena seats its two bots in `ArenaStudy.Play`)
- A setting of `GameSettings` or `HexagonSettings` is never accepted and then ignored: it has an effect in `Engine` or it does not exist. The one exception is `GameSettings.Seed`, the seed of the game: the rules never read it, whatever rolls dice around the game takes them from it (the bots through `Seating`), so a game follows from its settings and who plays it. `DefaultSettings.Create(options)` sets it to the seed of the map; whoever builds a map by hand passes it
- `Movement` holds the movement rule: `GameSettings.MovementRange` is the range per unit type, the distance is the hexagon distance and nothing in between blocks. `Movement.ReachableArmy(settings, army, distance)` is the only place that compares a range with a distance; `CommandValidator`, `Movement.Destinations` (what a client offers as destinations) and the other functions of `Movement` are built on it. The effective range comes from `Movement.Range`, an upgrade that changes it is applied there
- An upgrade belongs to a player (`PlayerState.UpgradeLevels`), not to a unit. `GameSettings.Upgrades` holds one `UpgradeDefinition` per `Upgrade` (`Source/Simulturn.Core/Rules/Model/Upgrades/`): its `Levels`, each an `UpgradeLevel(Cost, Duration, Effect)`. The effect of a level is absolute, nothing adds up over the levels. `UpgradeEffect` is the union of effect kinds; a kind is applied at the one place of its rule (`FightExponentBonus` in `Combat.GetExponent`, `StartMatterBonus` in `UpgradeRules.StartMatter`, `ProvidedSpaceBonus` in `Occupancy.ProvidedSpace`, `StructureDamageBonus` in `Destruction.StructureDamage`); the place asks `UpgradeRules.Effects` for the effects of a player and picks its kind. A case holds its bonus in the shape of the setting it is added to and so names what it acts on and by how much at once: a value per unit type is an `Army` (`FightExponentBonus`, `StructureDamageBonus`), a value per building type a `Compound` (`ProvidedSpaceBonus`). No upgrade has a list of what it acts on beside its effect. `PlayerState.AvailableSpace` and `UsedSpace` are kept in the state but never carried on: the start state and the end of every turn resolution work them out anew from what the player holds (`Occupancy.AvailableSpace`, `Occupancy.UsedSpace`), so no phase adds or subtracts space and an upgrade that changes it needs no line in `TurnResolution`. A simple new upgrade is an enum value and an entry in `DefaultSettings`, a new kind of effect a union case and its line at the rule
- Dots have no fight exponent and get no exponent upgrade: `Combat` counts them one by one, each with `GameSettings.DotFightStrength` (divided by 100, so a dot is weaker than a fighting unit). They counter nothing and nothing counters them
- A player starts with the levels of `GameSettings.StartUpgrades` (`UpgradeRules.StartLevels`). The settings are part of every player view, so start upgrades are open to all players; what is researched during the game is not. An effect on the start state (`StartMatterBonus`) counts only as a start upgrade, researched later it changes nothing
- `GameSettings.NextUpgradeLevel(upgrade, completedLevels)` is the only place that reads the level a research buys (cost, duration)
- A player learns the upgrades of an opponent only where the composition of an army is recognized. `UpgradeRules.ActingOn(settings, upgradeLevels, army)` gives the upgrades that act on an army: every upgrade whose effect is about one of its unit types, whatever it does to the unit (a fight against triangles shows `TriangleExponent` and `TriangleStructureDamage` alike). `UpgradeRules.UnitBonus(effect)` says which unit types an effect is about, a `switch` over all kinds of effect, so a new kind decides there whether a fight shows it; an upgrade about no unit of the army stays hidden. `Combat.Fight` writes them into `FightReport.UpgradeLevels`, so a fight shows them and can be computed again from the report alone. A destruction shows no upgrades. The sight shows only the number of units and therefore no upgrades; whatever shows a composition later calls `ActingOn` too
- `TurnResolution.Resolve` returns a `TurnResult(State, Report)`. The state is the input of the next turn; the `TurnReport` (`Source/Simulturn.Core/Rules/Model/Report/`) holds what happened, each fact once and without fog of war, and never goes back into the engine. `PlayerState` holds no per-turn data
- The `TurnReport` has four parts: `Activities` (per player, what concerns only that player: income, the prices of the turn (`TrainingPrices`, `ConstructionPrices`, once per player and not per order), the orders given, completed and canceled orders, movements, matter), `Fights` (per hexagon), `Destructions` and `Defeats`. `TurnResolution` writes an event where it happens and never decides who may see it. A new event also needs a line in `StateInvariants.CheckTransition`
- The cut of a player (`PlayerTurnReport`) is the own activity, the complete fights the player took part in, the destructions as attacker or owner and the defeats of all players
- A player only gets the cut made by `FogOfWar`: `GetPlayerGameState(turnResult, playerId)` cuts state and report, the `PlayerTurnReport` sits in `PlayerGameState.Report`. `GetPlayerGameState(state, playerId)` is for a state without a resolved turn (start of the game) and yields an empty report
- The game state holds nothing about what a player knows. The visibility follows from the armies (`FogOfWar.GetVisibility`, the best `FogOfWar.VisibilityAt(settings, distance)` of any army) and is never stored. A view (`PlayerGameState.Observations`) shows one turn only. What a player last saw is a `HexagonMemory` per hexagon, each part with the turn it was seen; a sighting of the current turn is what the player sees now. `FogOfWar.UpdateMemories(memories, view)` carries the memories into the next turn, `FogOfWar.GetMemories(views)` applies the same rule to all views a client has kept. The engine keeps neither views nor memories; a client does
- Pending trainings and constructions are flat: `ImmutableDictionary<TurnHexagon, Army>` and `<TurnHexagon, Compound>`, keyed by completion turn and hexagon. Write them with `Merge(key, value)`, which drops an entry once it is empty; read a hexagon with `On(hexagon)`. A dictionary has no order: sort explicitly wherever the order matters (cancellation, output)
- What looks at a game after it was played lives in `Source/Simulturn.Core/Analysis/` (namespace `Simulturn.Core.Analysis`). It works on the full state and report of every turn, never on the view of a player, and nothing in `Engine` or `Model` depends on it. It holds what a UI shows after a game too; what compares many games stays in the lab
- What a player knows and estimates from its own view during a game lives in `Source/Simulturn.Core/Assessment/` (namespace `Simulturn.Core.Assessment`): no rule and no look at a finished game, but what a bot and a UI alike need about what they cannot see. `Knowledge` is what a player knows from all its views and nothing it guesses; a client carries it with `Knowledge.After(previous, view)`, as it carries its memories. `UncertainFight.Outcomes` is a fight whose armies are not all known: every combination of the assumed armies is fought through `Combat.Fight`. Where a distribution comes from is a guess of the client and stays there; only well-founded methods come into the core. It depends on `Model` and `Engine`, nothing depends on it but the clients
- `Ledger` keeps a `MatterLedger` per player over a game (`Ledger.Start(state)`, `Ledger.After(ledgers, turnResult)`): where the matter came from, what it was spent on and what became of it. The values add up from the start of the game, so the ledger of the last turn is the ledger of the game and the difference of two is what happened in between. What a player owns is read from the state, what happened from the report, what was paid from the orders of the report, every other price from `Costs`. `UnexplainedIncome` and `UnexplainedSpending` are zero; the random games check that. A new way to gain, spend or lose matter needs its entry there. A number that is not matter is added only when a question cannot be answered without it
- `Engine` depends on `Model`; the only edge back is the `GameState` constructor building the start state
- Standard rules and maps live in `Source/Simulturn.Core/Setup/`: `DefaultSettings` (the only copy of the rules), `Maps` (fixed maps), `MapGenerator` (seeded, symmetric maps). `MapGeneratorOptions.Playable` names the map types of a real game (every preset but `Open`, which serves tests and the console); the arena and the bot tests read it
- Mutable transition helpers use builders in `PlayerStateBuilder` (internal working state of `TurnResolution`)
- Helpers on the types of the rules are in `Source/Simulturn.Core/Rules/Extensions/` (`Sum`, `On`, `Merge`). What only a test needs to build commands is in `TestCommands` of `Simulturn.Test.Common`, not in the core
- The references run one way: `Core` ← `Bots` ← `Web.Client` ← `Web`. `Core` and `Bots` reference no ASP.NET and no file system, so they run on the server and in the browser; `Web.Client` holds everything that runs in the browser, `Web` only what needs a server
- A bot is a client: `IBot.GetCommands(PlayerGameState)` in `Source/Simulturn.Bots` gets the view of its player and nothing else, and asks every rule from the engine. One instance plays one game on one seat and holds its memories itself
- `Match.Play(settings, bots, limits)` is the only place that plays a game between bots. Whoever wants to look at the game passes an observer (`onTurn`), which gets the start and the `TurnResult` of every turn; the bots never see it. A `MatchResult` is built with `MatchResult.WonBy` or `MatchResult.Drawn`, so only a victory has a winner. It ends with `Victory`, `MutualDefeat`, `Stall` (nothing happened for `MatchLimits.StallTurns` turns, `Match.IsStill`) or `TurnLimit`; invalid commands of a bot are a bug and throw `InvalidBotCommandsException`. The engine knows no turn limit
- The engine and the maps do not roll dice. A match follows from the settings and the bots; the spread of a run comes from the map seeds and from bots that roll dice with the seed they are created with
- `BotCatalog.All` lists the bots by name, `BotCatalog.Find` gives one by its name. A new bot is a class in `Source/Simulturn.Bots/Catalog/` and a line there; nothing in the lab changes
- `RandomBot` is the measure for bots with a plan: it rolls dice among the orders that are not plainly pointless. A variant is another `RandomBotOptions` and its own line in the catalog. It asks every limit and price from the engine; its heuristics are no rules and stay in the bot
- `RuleBot` (`Source/Simulturn.Bots/Catalog/Rules/`, catalog name `rules`) plays by fixed rules derived from the settings, no number is built in. A turn has three phases: it moves its units (`DotMoves`, then `ArmyMoves`), works out what it lacks in the turn an order would complete in (`Economy.Needs`, a `Plan` of `Need` cases whose order is the priority and the matter kept back beside them, worked out anew every turn and never stored), and orders one need after the other, each as much as `Orders.Possible` allows (`Purchasing`). Every phase reads three things kept apart: what the bot knows (`Knowledge` of the core, with bot helpers in `KnowledgeTotals`), what it owns and where it stands (`Situation`), and what it assumes about the opponents (`OpponentModel`, with `Compositions` and `ExpectedMix`). The economic heuristics stand in `Economy`. `UnitChoice` ranks the unit types by fights through the engine and `FightForecast` puts a planned fight of `ArmyMoves` through `UncertainFight`; neither has a formula of its own. The class `RuleBot` only runs the phases; it keeps across turns its `Knowledge`, the target of its pioneer and its scout. A variant is another `RuleBotOptions` and its own line in the catalog (`rules-matter`: `TargetOrder.Matter`, `rules-scout`: `Scout` with `Scouting`). Research is not part of the rule bot. What a heuristic does is written at its class (XML docs), not here
- A bot that rolls dice sorts what it rolls among (a dictionary has no order), so that a seed always gives the same play
- `Seating.Seat(settings, playerIds, bots)` (`Source/Simulturn.Bots/Catalog/`) is the only place that puts bots of the catalog on the players of a game and gives them their seeds: the bot at a place plays the player at the same place with `Seating.BotSeed(settings.Seed, place)`, never with numbers a fixed distance apart: `System.Random` gives such seeds first rolls that follow from each other. The arena passes the order of the pairing (so the seed of a bot follows its place, not its seat) and checks that the settings of a map carry its map seed, `/map` and `/measurement` pass the seat order
- `Source/Simulturn.Lab` holds what only serves to examine the game, one folder per study. `Source/Simulturn.Bots` holds what a UI needs too. `ArenaStudy.Run(options, bots, maps)` plays every pairing on every map type with both seat orders and gives an `ArenaResult` with one `ArenaRow` per pairing, map type and seat; the options name bots and maps, the lists passed in provide them
- A game of the lab is seen from none of its bots. The bots of a pairing have an order and nothing else: whatever exists once per bot (name, ledger) is a `PerBot<T>` in that order, a bot is named by its place in it, and the winner of a game is a place or nobody. What is done for every bot is a loop over `Places`, never a method or a parameter per bot. "First" and "second" are words of the column headings only
- A run keeps an `ArenaGameResult` per game (`ArenaResult.Games`): the key, how it ended and the ledgers of both bots at the end. The rows are counted from the games. `ComparisonStudy.Of(games)` groups and averages them and names the games to look at; it plays nothing, and there is no study of its own for it: the arena command prints it, `replay` plays the games it names
- `LedgerEntries` in the lab lists the entries of a `MatterLedger` with their names and headings. Every table and file of the lab that shows a ledger reads the list; a new entry of the ledger needs its line there, and `LedgerEntriesTest` fails without it
- The course of a game is not stored, only how it ended and its ledgers. An `ArenaGameKey` (the bots, map, map seed, seat of the first bot) names a game, and `ArenaStudy.Replay` plays it again exactly as the run did, as long as the engine and the bots are the same. Both go through `ArenaStudy.Play`, the only place of the lab that plays a game: it gives a `PlayedGame` with a `PlayedTurn` per state (the ledgers of both bots). A run keeps the `ArenaGameResult` of it, `replay` shows all of it. What a study wants to know of every turn is a value of `PlayedTurn`, not a second observer

## Web Client Structure
- The UI runs in the browser only: the render mode is WebAssembly for the whole app, without prerendering (`App.razor`). A game against a bot needs the server only to load the app
- `Web.Client` has two kinds of folders. A building block holds what several pages use (`Signs`, the drawing of the map and its views in `Map`, the things on the table in `Table`); a feature holds one page and the code only it needs (`Desk`, `GameTable`, `Style`, `MapTool`, `Measurement`). A feature uses building blocks, never another feature, and no building block uses a feature. `Layout` holds the frame of every page, `Pages` the page for an unknown address
- What a second feature needs moves into a building block; it is never copied
- A component (`*.razor`) holds what it shows and what the user has set on it, nothing else. Whatever is computed is a pure function in a `.cs` file of the same folder, with its test in `Simulturn.Web.Client.Test`
- A page is named `XPage`, a sample of `/style` `SampleX`
- Not decided yet, so nothing here is a model to copy: `Signs` and `Map` use each other (`SignPaths` takes the `ScreenPoint` of `Map`); the switch of the scheme exists twice (`MapPage`, `StylePage`); and where the state of a running game lives in the browser is open until the work item `ui-table` says so. Until then a page holds its own state in its fields
- `HexLayout` is the only place that puts a hexagon on the screen
- `Source/Simulturn.Web.Client/wwwroot/style.css` is the look of the whole app and the only place that holds a colour, a typeface or a size: each is a variable there, a component names the variable and never the value. A colour is `light-dark(light, dark)`; the scheme follows the system, the classes `light` and `dark` fix it for a part of a page. A stylesheet of a component (`*.razor.css`) only lays out. Wood and paper are material in `wwwroot/material`, the fonts lie in `wwwroot/fonts`, each with its licence, and nothing is loaded from elsewhere. Nothing is written on the wood. Numbers are set in `--numbers` (class `number`, `map-text`): its digits have one width. The sizes inside a drawing (the width of a line, the size of a number on a field) are units of its `viewBox`, not sizes of the page: they stay with the drawing (`FieldDrawing`, `SignPaths`)
- The legend of the map is fixed (work item `ui-concept`): shape is the type, colour the owner, line how far something is. `Signs` holds it as code: `SignPaths` gives every unit, building and corner mark as the `d` of an SVG path, `Pen` is the colour by perspective (your own things are always `Pen.Own`, ink is the interface) and gives the class that colours whatever is drawn inside it. `UnitSign`, `BuildingSign` and `MarkSign` are the signs outside the map
- `Sketch` draws the hand-drawn lines of the map as SVG paths (`Line`, `Outline`, `Area`, `Hatching`, `Arc`, `Arrow`), `Stroke` renders one in a `LineKind` (solid, dashed, pencil). A line shakes by the dice passed in and by nothing else: `SketchRandom.Of(hexagon, layer)` follows from its arguments, so a field drawn again looks the same. No `System.Random`, no hash code of the runtime, no SVG filter
- `/style` shows every variable, sign and line and is the counterpart of the legend; whatever is added to `style.css` or `Signs` gets its sample there
- The map draws channels, not a game: a `FieldChannels` per hexagon holds what its field shows (`Center`, a `FieldNumber` with its `NumberWeight` and the `Marker` of a highlighter across it; `Area`, the pen of a wash; `Border`), a view is a pure function that fills them from the game and decides everything about their meaning. `FieldDrawing` is the only place of the geometry of a field: it turns the channels into a `DrawnField` with one part per channel (path, pen, size), null where the field shows nothing, and gives the grid line of a field (`Grid` on a map, `Outline` for a field on no map). `MapField` puts one field into the SVG and is the only place that names the classes of the stylesheet for it. `MapDrawing` is the only component that draws a map. It gets the fields, knows nothing of the game and fills the place it is given; whoever uses it sets the size. The samples of `/style` that show a channel the map draws go through `FieldDrawing` and `MapField` too, the enlarged one by a `transform`; a channel the map does not draw yet (foot, ring, corner marks, hatching) is still drawn by `/style` alone and moves when the map gets it. `Overview.Of(state, pens)` is the view Overview of a full state. A new view or the sight of a seat is another function onto the same channels, a new channel a property there and its drawing in `FieldDrawing` and `MapField`
- `Pens` says which pen draws the things of which player. `Pens.Watching(settings)` is for a watcher on no seat: the pens in seat order, the first seat with `Pen.Own`
- `/map` (`MapTool`) is a tool: it plays a game between two bots (`SampleGame`) and shows the map of any turn of it, in any width and scheme
- A thing on the table is a component of `Table` that rules its look and gets its content handed in (`ChildContent`); it knows nothing of a game or of the map and fills the place it is given. Where it lies is laid out by the page that sets the table. Its look is a class of `style.css`, as for everything else. `Pad` is the pad in the middle: a sheet with a cloth tape at the top and the sheets beneath it, and a turned-up corner to leaf back or forward where it is given a label for it. There is no shared base for the things of the table until a second one shows what they have in common
- The app is a desk (`/`, `DeskPage`), the table tidied up: the menu. It is empty but for a sheet with the title, the way to the table of a game and the links to the tools; what lies on it is designed in the work item `ui-table`
- `/game` (`GameTable`) is the table set for a game. On it lies the pad with the map of a start state; no game runs yet. Left of the pad is the place for what a player does, right of it for what a player looks at, and on a phone the pad takes the whole width with the rest below
- `/measurement` is a tool, no test: it plays one game between two rule bots in the browser through `Match.Play` and stops the time of every turn (`TimedBot`) and of `Combat.Fight`
- Telemetry goes to the Aspire dashboard, from the browser through the server (`ProxyBlazorTelemetry` in the AppHost, a preview API of Aspire; `ClientTelemetry` passes the settings on). Without the AppHost the client sends nothing. The AppHost needs the HTTP endpoint of the dashboard (`ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL` in its launch settings): a browser cannot send gRPC

## Code Style Guidelines
Follow local conventions in touched files first. The formatting is what `.editorconfig` and `dotnet format` say.

### Types and immutability
- Use `record` for immutable state aggregates (`GameState`, `PlayerState` patterns)
- Use `readonly struct` for value objects (`Army`, `Hexagon` patterns)
- Seal every class and record that has no derived types, public ones too; CA1852 only warns for internal types, public types are sealed by convention
- Value objects implement `IEquatable<T>`, `GetHashCode` and `==`/`!=` (`Army`, `Compound` patterns)
- An `Army` or a `Compound` computed per type is built with `Army.PerUnit` or `Compound.PerBuilding`, not with a loop over the enum
- Use `.ToBuilder()` only inside mutation-heavy logic, then convert back to immutable
- Data that is built once and read every turn (`GameSettings` maps) uses `FrozenDictionary`; state that changes per turn uses `ImmutableDictionary`
- Accept `IReadOnlyDictionary`/`IReadOnlyList` as parameters, never store them as properties
- Static enum mappings are switch expressions (`GameSettings.TrainingBuilding`), not dictionaries
- Closed sets of result types are `union` types (C# 15): `CommandValidation` and `StateValidation` in `Rules/Model/State/Validation/`, `UpgradeEffect` in `Rules/Model/Upgrades/`, `GameOutcome` in `Rules/Model/State/`, `SubmissionAnswer` in `Play/`. A `switch` over them is exhaustive, the cases are plain sealed records without a shared interface. In tests, match the case through `.Value` (`validation.Value.ShouldBeOfType<...>()`), the union itself is a struct

### Naming, usings and helpers
- Private static readonly fields: `_camelCase`
- Keep domain naming consistent (`Armies`, `Compounds`, `Trainings`, `Researches`)
- Prefer explicit types in core domain logic; `var` when the type on the right is obvious or in LINQ projections
- No type aliases for nested collections, flatten the collection instead. A project keeps its global usings in its `GlobalUsings.cs`; add only what the whole project uses
- Prefer the existing helper extensions (`Merge`, `Sum`, `On`)
- New extension members go into `extension(...)` blocks (C# 14), not `this`-parameter methods

### Validation and errors
- Keep command validation (`CommandValidator.Validate`) separate from state validity checks (`StateValidator.Validate`)
- Return domain validation objects for business-rule failures (cases of the `CommandValidation` union)
- Throw exceptions only for invariant violations or impossible states
- Do not silently swallow errors in core game logic

### Testing conventions
- Follow `docs/test-strategy.md`: pick the layer, reuse `Simulturn.Test.Common`, no new settings copies
- Reuse helper setup methods for repeated game state construction; never copy the game settings, start from `DefaultSettings`
- Assert exact outcomes and validation types when behavior is strict
- For new game mechanics, add both happy-path and invalid-command tests
- Test names are explicit scenario descriptions

### Comments and docs
- Add comments only for non-obvious invariants/algorithms, XML docs for subtle public behavior

## Agent Working Agreement
- Avoid introducing new dependencies unless clearly necessary
- Run targeted tests for impacted behavior; if the full test suite cannot run, report what was run and why it was limited
- Update `AGENTS.md` when commands, tooling, structure or style conventions change
