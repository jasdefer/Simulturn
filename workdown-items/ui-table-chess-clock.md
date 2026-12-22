---
id: ui-table-chess-clock
title: Niemand sieht, wer schon abgegeben hat
status: todo
created: 2026-12-21
updated: 2026-12-22
parent: ui
depends_on:
- ui-table-block
- ui-table-sample-game
---
## Idee

Die Schachuhr aus [[ui-table]] als eigenes Teil: ein Knopf pro Spieler in dessen Stiftfarbe, ohne Zifferblätter, gedrückt heißt abgegeben. Sie zeigt so auch das Warten.

Geschnitten am 2026-12-21 aus [[ui-table-turn-note]], das Post-it und Schachuhr zusammen bauen sollte.

## Was heute ist

Es gibt keine Abgabe in der UI. `Game.Awaited()` sagt, wer noch abgeben muss.

## Offen

- Was die Uhr am Beispielspiel zeigt ([[ui-table-sample-game]]), wo jeder Zug schon aufgelöst ist. Sie bekommt gereicht, wer abgegeben hat; am Platzhalter lässt sich das von Hand stellen.
- Wo sie liegt. [[ui-table]] nennt den Weg vom Bestellen (rechts) zum Abgeben (unten links) den längsten auf dem Tisch; sie könnte mit dem Logbuch die Seite tauschen.
- Wie sie mit drei oder vier Spielern aussieht.

## Nicht Teil

Selbst abgeben ([[ui-first-game]]), der Zettel unter der Uhr („To do“), der Stempel am Spielende ([[ui-watch]]).
