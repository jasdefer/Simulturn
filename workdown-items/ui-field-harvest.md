---
id: ui-field-harvest
title: Man sieht nicht, wie viele Dots auf einem Feld ernten können
status: in_progress
created: 2026-12-30
parent: ui
depends_on:
- ui-table-field-slip
- ui-orders
---
## Problem

Auf einem Feld ernten höchstens 12 Dots, jeder weitere bringt nichts. Diese Grenze steht nirgends in der App. Wer sie nicht kennt, bildet zu viele Dots aus oder hört zu früh auf. Aufgefallen am 2026-12-30 beim ersten eigenen Spiel gegen `rules`.

[[ui-concept]] sah die Auslastung bei der Matter vor, aber nur in der Detailansicht. Gebaut wurde sie mit dem Zettel ([[ui-table-field-slip]]) nicht.

## Vorschlag

Auf dem kleinen Zettel des Feldes steht bei der Matter, wie viele Dots ernten und wie viele es höchstens können, etwa `Harvesting 8 / 12`. Man braucht es in jedem Zug, es darf also nicht nur in der Nahansicht stehen.

Beide Zahlen kommen aus der Engine: die Grenze aus `Harvest.Capacity`, wer erntet aus `Harvest.Forecast` mit den Befehlen des Zugs. So zählt ein Dot, der gerade baut, von selbst nicht mit.

## Offen

- Was auf einem Feld ohne eigene Plane steht. Dort erntet niemand, aber beim Planen einer Expansion will man die Grenze kennen. Vorschlag: nur die Grenze, etwa `Room for 12 Dots`.
- Ob die Dots in Ausbildung mitzählen. Vorschlag: nein, sie stehen auf demselben Zettel unter „In training“.

## Nicht Teil

Die Auslastung auf der Karte, wie viele Züge die Matter noch reicht.
