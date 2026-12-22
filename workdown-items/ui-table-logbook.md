---
id: ui-table-logbook
title: Was in den Zügen geschah, steht im Logbuch
status: todo
created: 2026-12-20
updated: 2026-12-22
parent: ui
depends_on:
- ui-table-sample-game
- ui-table-closeup
---
## Problem

Am Block blättert man nur einen Zug vor oder zurück, und was in einem Zug geschah, sieht man allein an der Karte. Wer wissen will, wann gekämpft wurde, muss jeden Zug durchblättern. [[ui-table]] sieht dafür einen Gegenstand vor: ein Logbuch mit einem Eintrag pro Zug, das Report und alte Züge zugleich ist.

## Ziel

Das Logbuch liegt auf dem Tisch. Es ist der erste Gegenstand, der die Nahansicht aus [[ui-table-closeup]] benutzt.

## Akzeptanzkriterien

- Geschlossen zeigt das Logbuch die eine Zeile zum letzten Zug.
- Ein Klick hebt es hoch: In der Nahansicht steht ein Eintrag pro Zug. Ein Klick daneben oder Esc legt es zurück.
- Ein Tipper auf einen Eintrag springt zu dessen Zug und legt das Logbuch zurück.
- Züge mit Kampf sind in der Liste zu erkennen, ohne sie zu öffnen.
- Was ein Eintrag sagt, kommt aus dem `TurnReport`.

## Nicht Teil

Das Kampf-Panel, der Report eines Sitzes mit Fog of War ([[ui-seat-view]]), die Bewegung beim Hochheben.
