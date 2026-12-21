---
id: ui-table-turn-note
title: Zug, Matter und Abgabe stehen neben dem Block
status: todo
created: 2026-12-20
parent: ui
depends_on:
- ui-watch
---
## Problem

Nach [[ui-watch]] liegt nur der Block mit der Karte auf dem Tisch. Wer zuschaut, sieht nicht, welcher Zug es ist, wie viel Matter ein Spieler hat und wer schon abgegeben hat. Eine Kopfzeile dafür ist verworfen ([[ui-table]]): Die Zahlen stehen auf einem Post-it neben dem Block, die Abgabe zeigt eine Schachuhr ohne Zifferblätter.

## Ziel

Post-it und Schachuhr liegen neben dem Block und zeigen ein Spiel zwischen zwei Bots. Abgeben kann hier noch niemand.

## Akzeptanzkriterien

- Das Post-it zeigt Zug, Matter, Einkommen und Platz. Bei einem alten Zug zeigt es dessen Zahlen.
- Beim Zuschauen ist klar, wessen Zahlen es sind. Wie das mit zwei Bots aussieht, ist hier zu klären: [[ui-table]] beschreibt nur das Post-it des eigenen Sitzes.
- Die Schachuhr hat einen Knopf pro Spieler in dessen Stiftfarbe; gedrückt heißt abgegeben.
- Die UI rechnet keine der Zahlen selbst.
- Die Plätze folgen der Verteilung aus [[ui-table]] und der Zeichenfläche „Table“.

## Nicht Teil

Selbst abgeben, der Zettel unter der Uhr („To do“), die Spielerkarten, das Logbuch.
