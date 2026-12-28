---
id: ui-table-player-cards
title: Von einem Spieler sieht man nur seine Stiftfarbe
status: todo
created: 2026-12-22
updated: 2026-12-28
parent: ui
depends_on:
- ui-table-sample-game
- ui-seat-view
---
## Problem

Upgrades und Forschung gehören einem Spieler, nicht einem Feld. Auf der Karte stehen sie deshalb nicht, und sonst zeigt sie nichts. Auch wer überhaupt mitspielt und wer schon besiegt ist, sieht man nur an den Farben auf der Karte.

## Idee

Die Spielerkarten aus [[ui-table]]: Jeder Spieler hat eine kleine Karte in seiner Stiftfarbe. Die eigene zeigt die Upgrades und die laufende Forschung, die eines Gegners, was man von ihm weiß.

## Offen

- Was die Karte geschlossen zeigt und was erst die Nahansicht ([[ui-table-closeup]]).
- Was man von einem Gegner weiß: Die Start-Upgrades stehen in den Settings und sind allen offen, was er erforscht hat, zeigt sich nur in einem Kampf (`FightReport.UpgradeLevels`). Beides zusammen gibt `Knowledge.UpgradesOf`, und das `Knowledge` liegt auf jedem Blatt (`PlayerSheet`). Offen ist nur, wie die Karte es zeigt.
- Wie ein besiegter Spieler aussieht (`Standing`).
- Der Platz: Die linke Spalte ist laut [[ui-table]] mit zwei Karten voll, eine dritte nähme die letzte Lücke.

- Forschen als Eingabe gehört hierher und nicht auf den Zettel eines Feldes (entschieden am 2026-12-28 mit [[ui-orders]]): Ein Upgrade gehört dem Spieler. Ob es mit den Karten zusammen kommt oder als eigenes Item danach, ist offen.

## Nicht Teil

Die Matter eines Spielers ([[ui-table-turn-note]]).
