---
id: ui-table-logbook
title: Was in den Zügen geschah, steht im Logbuch
status: todo
created: 2026-12-20
updated: 2026-12-30
parent: ui
depends_on:
- ui-table-sample-game
- ui-table-closeup
- ui-seat-view
---
## Problem

Am Block blättert man nur einen Zug vor oder zurück, und was in einem Zug geschah, sieht man allein an der Karte. Wer wissen will, wann gekämpft wurde, muss jeden Zug durchblättern. [[ui-table]] sieht dafür einen Gegenstand vor: ein Logbuch mit einem Eintrag pro Zug, das Report und alte Züge zugleich ist.

## Ziel

Das Logbuch liegt links vom Block auf dem Tisch (entschieden am 2026-12-29, unten rechts liegt die Schachuhr, [[ui-table-chess-clock]]) und lässt sich mit der Nahansicht aus [[ui-table-closeup]] hochheben.

## Akzeptanzkriterien

- Geschlossen zeigt das Logbuch die eine Zeile zum letzten Zug.
- Ein Klick hebt es hoch: In der Nahansicht steht ein Eintrag pro Zug. Ein Klick daneben oder Esc legt es zurück.
- Ein Tipper auf einen Eintrag springt zu dessen Zug und legt das Logbuch zurück.
- Züge mit Kampf sind in der Liste zu erkennen, ohne sie zu öffnen.
- Was ein Eintrag sagt, kommt aus dem Report des Spielers (`PlayerTurnReport` auf seinem Blatt), nicht aus dem vollen `TurnReport`: Den bekommt der Tisch nicht ([[ui-seat-view]]).

## Nicht Teil

Das Kampf-Panel, die Bewegung beim Hochheben.
