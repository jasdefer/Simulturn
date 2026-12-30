---
id: ui-bot-worker
title: Die Seite steht still, während ein Bot rechnet
status: todo
created: 2026-12-30
parent: ui
depends_on:
- ui-table-chess-clock
---
## Problem

Blazor WebAssembly hat im Browser nur einen Thread. Rechnet ein Bot, zeichnet die Seite nichts und nimmt keine Eingabe an. `async` allein hilft dagegen nicht: Es hilft beim Warten, nicht beim Rechnen.

Beim Regelbot merkt man es nicht (im Browser meist 2 bis 5 ms pro Zug, höchstens 14 ms, gemessen in [[ui-scaffold]]). Der Suchbot braucht schon auf dem Desktop außerhalb des Browsers im Mittel 45 ms und höchstens 300 ms ([[search-bot]]). Auch das Vorspielen eines ganzen Spiels hält die Seite an, etwa zwei Sekunden lang.

## Idee

Alles, was Bots spielen, rechnet in einem Web Worker mit einer eigenen .NET-Runtime. Seite und Worker schicken sich Nachrichten. Er gilt für alle Bots gleich: Welcher Bot spielt, ändert nichts am Aufbau (2026-12-30).

Vorbereitet ist es seit dem 2026-12-30: `BotGame.Start`, `BotGame.HandIn` und `SampleGame.Play` werden erwartet und rechnen über `LongComputation`, heute noch im einzigen Thread. Seiten und Tisch wissen nicht, wo gerechnet wird, und müssen sich dafür nicht mehr ändern.

- `IBot.GetCommands` bleibt synchron. Ein Bot ist eine Rechnung, die Arena spielt damit Tausende Spiele am Stück.
- Ein Bot kann losrechnen, sobald der Zug offen ist, und ist beim Abgeben oft schon fertig: Die Züge sind gleichzeitig ([[ui-concept]]).

## Offen

- Was im Worker liegt: nur die Bots oder das ganze `Game`. Mit dem ganzen `Game` sähe es für die Seite aus wie später beim Server: Befehle hin, die eigene Sicht zurück.
- Wie Sicht und Befehle als Nachricht aussehen. Dieselbe Form brauchen das Spiel übers Netz und wohl auch der Speicher ([[game-persistence]]).
- Was eine zweite Runtime beim Laden kostet, an Zeit und an Speicher, vor allem auf dem Handy.
- Was mit einer Antwort geschieht, die zu spät kommt, weil die Seite inzwischen ein anderes Spiel zeigt. Heute hält `/game` dafür nichts bereit; es sind auch nur 50 ms.

## Nicht Teil

Was man beim Warten sieht ([[ui-waiting]]), das Spiel übers Netz.
