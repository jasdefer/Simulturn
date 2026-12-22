---
id: ui-orders
title: Auf dem Zettel eines Feldes lässt sich nichts bestellen
status: todo
created: 2026-12-22
parent: ui
depends_on:
- ui-seat-view
- ui-table-field-slip
- ui-table-turn-note
---
## Problem

Der Zettel eines Feldes ist zum Lesen. Ausbilden und Bauen kann man nirgends.

## Idee

Der Zettel eines eigenen Feldes bekommt pro Einheitentyp und pro Gebäudetyp eine Zeile mit − / +, der Zahl und „max n“. Die Grenzen kommen aus `Orders.Possible`, nach jeder Änderung wird neu gefragt. Was nicht geht, ist grau mit dem Grund. Das Post-it zeigt die Matter vorher und nachher.

Dafür muss kein Spiel laufen: Die Sicht eines Zugs aus dem Beispielspiel und die eingegebenen Befehle (`CommandsBuilder`) genügen, um die Engine zu fragen. Abgegeben wird erst in [[ui-first-game]].

Geschnitten am 2026-12-22 aus [[ui-first-game]].

## Offen

- Wo die eingegebenen Befehle eines Zugs im Browser liegen. Das ist die erste Stelle, an der die UI mehr hält als „welcher Zug, welches Feld“; AGENTS.md führt die Frage als unentschieden. [[ui-concept]] schlägt einen `record`, ein `union` der Nachrichten und eine reine Funktion `Update` vor.
- Wie der Grund aussieht, aus dem etwas nicht geht.
- Was mit den eingegebenen Befehlen geschieht, wenn man zu einem anderen Zug blättert.
- Forschen: hier oder später.

## Akzeptanzkriterien

- Die UI bietet keinen Befehl an, den `CommandValidator` ablehnt. Ein Test gibt dazu Zufallsbefehle über die Funktion der UI ein.
- Die UI rechnet keine Regel selbst: Grenzen und Preise kommen aus `Engine`.

## Nicht Teil

Bewegen ([[ui-movement]]), Abgeben ([[ui-first-game]]), „To do“ und die Ansicht Orders ([[ui-orders-overview]]).
