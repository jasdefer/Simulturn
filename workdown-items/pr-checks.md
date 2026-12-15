---
id: pr-checks
title: Ein Pull Request lässt sich mergen, ohne dass die Tests gelaufen sind
status: todo
created: 2026-12-15
---
## Problem

Das Repo hat keinen Workflow (`.github/workflows` ist leer), `develop` ist nicht geschützt, und es gibt keine Rulesets (nachgesehen am 2026-12-15). Ob ein Pull Request baut und die Tests besteht, weiß nur, wer es lokal ausgeführt hat. Bei [[ui-scaffold]] (Pull Request #32) war die einzige Prüfung der lokale Lauf vor dem Push.

Ein Mensch reviewt, und viel Code schreibt ein Agent. Eine Prüfung, die nicht von „lokal lief es“ abhängt, wäre die billigste Absicherung.

## Idee

Nichts davon ist festgelegt, die Einzelheiten sind zu besprechen.

Es wären zwei Teile, und erst beide zusammen verhindern den Merge:

1. Ein Workflow, der bei jedem Pull Request gegen `develop` baut und testet. Er allein zeigt nur ein rotes Kreuz und blockiert nichts.
2. Eine Regel für `develop`, die den Merge erst erlaubt, wenn der Workflow grün ist. Sie ist eine Einstellung am Repo auf GitHub, kein Code, und braucht den Namen des Checks: Der Workflow muss also zuerst einmal gelaufen sein.

Was der Workflow ausführen könnte, sind die Befehle aus `AGENTS.md`:

- `dotnet build Simulturn.sln`
- `dotnet test Simulturn.sln`
- `dotnet format Simulturn.sln --verify-no-changes`

## Zu besprechen

- Welche der drei Schritte Pflicht sind. Build und Tests sicher; ob eine abweichende Formatierung einen Merge aufhalten soll, ist Geschmack.
- Warnungen. Lokal gilt „ohne neue Warnungen“ als Kriterium der Items, aber nichts erzwingt es. `TreatWarningsAsErrors` nur im Workflow wäre eine Möglichkeit, es träfe dann auch Warnungen aus neuen SDK-Versionen.
- Ob die Regel auch für den Besitzer gilt. Mit einer Ausnahme für Admins ist sie bequem und wenig wert; ohne sie geht kein direkter Push auf `develop` mehr und kein Merge bei rotem Check, auch nicht im Notfall.
- Kein Pflicht-Review: Im Repo arbeitet ein Mensch, und den eigenen Pull Request kann man nicht freigeben.
- Klassische Branch Protection oder ein Ruleset. Beides kann einen Check verlangen.
- Wann der Workflow läuft: nur bei Pull Requests, oder auch bei jedem Push auf `develop` (zeigt, ob `develop` selbst grün ist) und auf Wunsch von Hand.
- Ob ein neuer Push einen noch laufenden Lauf desselben Pull Requests abbricht.
- Die Arena oder andere Studien des Labs gehören eher nicht hinein: Sie prüfen nichts, sie messen.

## Unbekannt

- Ob der Runner von GitHub das SDK aus `global.json` (.NET 11) ohne Umweg bekommt.
- Wie lange ein Lauf dauert. Lokal brauchen die Tests rund 10 Sekunden; der Build ist mit den WebAssembly-Projekten länger geworden, und ein Runner ist langsamer. Ein Cache für NuGet-Pakete könnte lohnen.
- Ob die Tests im Runner stabil laufen. Die Zufallsspiele sind deterministisch, eine Zeitgrenze, die auf einem langsamen Runner reißt, wäre es nicht.
- Ob das Vorschau-Paket `Aspire.Hosting.Blazor` beim Restore im Runner Schwierigkeiten macht.

Das Repo ist öffentlich, die Laufzeit kostet nichts.

## Woran man es merkt

- Ein Pull Request mit einem fehlschlagenden Test zeigt einen roten Check und lässt sich nicht mergen.
- Ein Pull Request, der baut und dessen Tests bestehen, lässt sich ohne weiteren Handgriff mergen.
- `AGENTS.md` nennt den Workflow und was er prüft.
