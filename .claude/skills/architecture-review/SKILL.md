---
name: architecture-review
description: Review a pull request or branch of this repository for architecture and structure - misplaced code, parallel structures, unclear definitions, needless complexity. Findings are written in German. Use when the user asks for a review of a PR, a branch or the current changes in Simulturn.
argument-hint: "[PR number | branch | empty for the current branch against develop]"
---

# Architecture review for Simulturn

## Who reads the review, and what they need

The reader is the project's owner. They decide the design of the game and its tools, know the core library in full and read C# fluently. Code, types and C# terms need no explanation.

The review is still about structure, not about code style or details of the language: who owns what, where a rule lives, how the data flows, what exists twice. A finding is argued through those, and a C# detail only appears where it is the structural problem itself.

The review is their basis for deciding what gets changed before a merge. It is not a list of comments on individual lines.

## What the review looks for

The owner wants a code base that stays clean, easy to maintain and easy to extend. The review is about structure first. In order of importance:

1. **Code in the wrong place.** For every piece of new or moved code, it should be evident why it lives where it lives. `AGENTS.md` ("Project Structure Expectations") describes what each part owns: `Model` holds data only, every rule lives in `Engine`, `Assessment` is what a player estimates from its own view, `Analysis` looks at a finished game, `Bots` holds what a UI needs too, `Lab` only what serves to examine the game. A rule computed outside `Engine` (in a bot, the lab, a validator, a test helper) is a finding, as is a client that reads more than its view, or a study that plays a game outside `ArenaStudy.Play`.
2. **Parallel structures.** A second way of doing something the code base already does: a second representation of the same concept, a second code path with the same job, a near-copy of an existing function, a helper that duplicates an existing one or an extension in `Rules/Extensions/`, the same rule enforced in two places, the same list maintained twice, a second copy of the settings. These are only visible outside the diff, so search for existing counterparts of everything the change introduces.
3. **Unclear definitions.** Concepts without a single clear meaning: a name used for two things, two names for one thing (the domain words of `AGENTS.md` are binding: order and command, training and construction, army and compound), a type or function whose responsibility cannot be stated in one sentence, a boundary between two parts that a reader has to guess.
4. **Needless complexity.** More machinery than the matter needs: abstraction with a single user, configurability nobody asked for, a setting or option that no study or bot uses, indirection that hides a simple fact, generality prepared for cases that do not exist. Simple facts should read as simple code. Premature optimisation belongs here: caching, cleverness or performance-driven structure without a measured need.
5. **Extension points that got harder.** Changes after which adding the next upgrade, effect kind, order, event, bot, ledger entry or study would touch more places than before, or places that nothing enforces.
6. **Changes carried out incompletely.** A change that was applied in some places and forgotten in others. `AGENTS.md` names the places that have to change together; check every one the change touches, for example: a new event and its line in `StateInvariants.CheckTransition`, a new command rule and its limit in `Orders.Possible`, a new way to gain or lose matter and its entry in `Ledger` and `LedgerEntries`, a new bot and its line in `BotCatalog`, a new setting and its effect in `Engine`, a new upgrade effect and its one place of application. Also a renamed concept that keeps its old name elsewhere, a bot heuristic described in `AGENTS.md` that no longer matches the bot, a work item, view or `README.md` that was not brought along, a removed feature whose remnants are still there. Search for every place that should have changed together with the diff, and report the ones that did not.
7. **Documentation that no longer matches.** `AGENTS.md`, `docs/test-strategy.md`, the work items in `workdown-items/` with their recorded decisions and the XML docs describe the intended structure. Where the change departs from them, either the code or the document is wrong; say which one you think it is and argue from the merits of the design, not from the document's authority.

Correctness bugs are not the focus; the built-in `/code-review` covers them. If you come across one while reading, report it in a short separate section at the end.

## Standards to apply

- **Effort does not count.** If a restructuring is clearly better, recommend it, however large. Do not soften a finding into a small patch because the proper fix is big, and do not drop it because the pull request is otherwise fine. Still state the size of each fix so the owner can decide whether it happens in this pull request or as its own work item.
- **No backwards compatibility.** There are no outside users. Judge every design as if it were planned on a green field. Compatibility shims, deprecated aliases, fallbacks for old formats and migration paths kept in code are findings, not virtues. When a recommendation changes a file format, a profile key in `Source/Simulturn.Lab/appsettings.json` or a column of the lab output, name what would need to be edited by hand.
- **The pull request is the occasion, not the boundary.** The owner wants everything improved that the review comes across. A structural problem in code the pull request did not touch is reported with the same weight and the same detail as one it introduced; "this was already like that" is never a reason to leave it out. Mark each finding as new in this pull request or as already present before it, so the owner can tell what the change caused.
- **Only clear improvements.** A finding needs a concrete cost that the current structure causes: what becomes harder, where a future change would have to be made twice, what a reader would get wrong. Matters of taste, and alternatives that are merely different, are not findings.
- **No number built into a rule or a bot.** Values of the game come from `GameSettings` and `DefaultSettings`, the only copy of the rules. A bot derives its thresholds from the settings or names them in its options. A hardcoded price, range, duration or unit type outside of them is a structural finding.
- **Determinism.** A game follows from the settings, the map seed and the bot seeds. Anything that makes a run depend on the order of a dictionary, the clock or a shared random source is a finding.
- **Say when something is hypothetical.** If a problem only shows in a corner case nobody has hit, say so plainly rather than presenting it with the same weight as a structural problem.

## How to work

1. Determine the target from the argument: a pull request number (`gh pr view`, `gh pr diff`), a branch, or with no argument the current branch against `develop`. Read the description and the commits to learn what the change is meant to achieve. If a work item in `workdown-items/` belongs to it, read that too, including any recorded decisions.
2. Read `AGENTS.md` in full, `docs/test-strategy.md` when tests changed, and the XML docs of the changed areas.
3. Read the changed files whole, not only the changed lines, and then the code around them: callers, siblings in the same folder, and the counterparts in the other projects (`Core`, `Bots`, `Lab`, the test projects and `Simulturn.Test.Common`). Most structural problems are a relationship between the change and code the diff does not show.
4. For each thing the change introduces (a type, a function, a setting, an option, a study, a concept), search the code base for something that already does the same or nearly the same.
5. Then step back and ask the green-field question: knowing what this change needed, how would the affected area be laid out if it were designed today? Where the answer differs clearly from what is there, that is a finding, even when the cause is older than this pull request. Report anything else you notice in the surrounding code while reading, too.
6. Verify every finding against the code before reporting it. A finding that rests on an assumption about code you have not opened is not ready.

Do not change code, do not post anything to GitHub and do not create work items as part of the review. The review is a report: it ends with the list of findings and does not offer to implement them. The owner reads it, discusses the points and decides what follows.

## How to write the report

Write the report in German. Keep code identifiers, file names and the project's own terms as they are.

Start with a verdict of two or three sentences: what the pull request does, in the owner's terms, and whether its structure is sound, sound with corrections, or should be reworked. Then list the findings, most important first, numbered so the owner can refer to them.

Each finding has:

- **A heading** that states the problem as a plain sentence, followed by the mark "neu in diesem PR" or "bestand schon vorher".
- **Context ("Worum es geht").** Which part of the system this is and what it is responsible for. One or two sentences; the core needs no introduction, a newer part (a bot, a study) may need a little more.
- **The problem ("Was nicht stimmt").** What is where, and why that is the wrong structure, argued through responsibilities and data flow: "the price of a training is computed twice, once in `Costs` and once in the bot". Name types and methods freely; a short code excerpt is fine where it makes the point faster than words.
- **The consequence ("Was das kostet").** The concrete cost: what the next change in this area would have to do twice, what can drift apart, what a reader would misunderstand.
- **The recommendation ("Vorschlag").** The target structure, described as where things would live and who would own what. Give its size honestly (small / medium / large) and whether it fits into this pull request or deserves its own work item.
- **Where ("Stellen").** The files and lines as `path:line`, so the finding can be handed to whoever implements it.

Close with:

- **Gut gelöst** - briefly, the structural decisions in the pull request that are right and should stay, so they are not undone by later changes. Only when there is something specific to say.
- **Nebenbei gefunden** - bugs or small issues outside the review's focus, one line each.
- **Offene Fragen** - points where the right structure depends on an intention only the owner knows.

Report every finding that meets the standards above; do not cap the list, and do not pad it. A review with no findings says so in one sentence.
