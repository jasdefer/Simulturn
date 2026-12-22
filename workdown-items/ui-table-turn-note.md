---
id: ui-table-turn-note
title: Zug und Matter stehen neben dem Block
status: todo
created: 2026-12-20
updated: 2026-12-22
parent: ui
depends_on:
- ui-table-sample-game
---
## Problem

Auf dem Tisch liegt nur der Block mit der Karte eines Zugs ([[ui-table-sample-game]]). Wer hinsieht, sieht nicht, welcher Zug es ist und wie viel Matter ein Spieler hat. Eine Kopfzeile dafür ist verworfen ([[ui-table]]): Die Zahlen stehen auf einem Post-it neben dem Block. Die Schachuhr ist seit dem 2026-12-21 ein eigenes Item ([[ui-table-chess-clock]]).

## Ziel

Das Post-it liegt neben dem Block und zeigt die Zahlen des Zugs, der oben liegt.

## Akzeptanzkriterien

- Das Post-it zeigt Zug, Matter, Einkommen und Platz. Bei einem alten Zug zeigt es dessen Zahlen.
- Beim Zuschauen ist klar, wessen Zahlen es sind. Wie das mit zwei Bots aussieht, ist hier zu klären: [[ui-table]] beschreibt nur das Post-it des eigenen Sitzes.
- Die UI rechnet keine der Zahlen selbst.
- Die Plätze folgen der Verteilung aus [[ui-table]] und der Zeichenfläche „Table“.

## Nicht Teil

Die Schachuhr ([[ui-table-chess-clock]]), die Spielerkarten ([[ui-table-player-cards]]), das Logbuch, die Matter nach den eigenen Befehlen ([[ui-orders]]).
