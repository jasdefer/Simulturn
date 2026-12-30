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

## Entschieden (2026-12-30)

Auf dem kleinen Zettel des Feldes steht direkt unter der Matter eine Zeile. Man braucht sie in jedem Zug, sie darf also nicht nur in der Nahansicht stehen.

| Feld | Zeile |
|---|---|
| mit deiner Plane | `Harvesting 8 / 12` |
| ohne deine Plane, mit Matter | `Room for 12 Dots`, damit man eine Expansion planen kann |
| leer geerntet oder nie Matter | keine |

- Bestellt man ein Gebäude und fehlt dadurch ein Dot beim Ernten, geht die erste Zahl sofort herunter.
- Dots in Ausbildung zählen nicht mit, sie stehen auf demselben Zettel unter „In training“.
- Nach dem Spielende bleibt nur die Grenze stehen: Es folgt kein Zug, in dem jemand erntet.

## Umsetzung

Noch nichts gebaut. Der Core bleibt unverändert: Die Grenze kommt aus `Harvest.Capacity`, wer erntet aus `Harvest.Forecast` mit der Sicht und den Befehlen des Blatts. Eine reine Funktion in `GameTable` stellt beides zusammen, mit Tests für die Fälle oben, und der Zettel (`FieldSlip`) bekommt das Ergebnis gereicht.

`Harvest.Of` nennt auch auf einem leer geernteten Feld Dots, die ernten, nur ohne Ertrag. Dass die Zeile dort fehlt, muss die Funktion also selbst sagen.

## Nicht Teil

Die Auslastung auf der Karte, wie viele Züge die Matter noch reicht.
