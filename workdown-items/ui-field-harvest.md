---
id: ui-field-harvest
title: Man sieht nicht, wie viele Dots auf einem Feld ernten können
status: done
created: 2026-12-30
updated: 2026-12-30
completed: 2026-12-30
parent: ui
depends_on:
- ui-table-field-slip
- ui-orders
---
## Problem

Auf einem Feld ernten höchstens 12 Dots, jeder weitere bringt nichts. Diese Grenze stand nirgends in der App. Wer sie nicht kennt, bildet zu viele Dots aus oder hört zu früh auf. Aufgefallen am 2026-12-30 beim ersten eigenen Spiel gegen `rules`.

[[ui-concept]] sah die Auslastung bei der Matter vor, aber nur in der Detailansicht. Gebaut wurde sie mit dem Zettel ([[ui-table-field-slip]]) nicht.

## Entschieden (2026-12-30)

Auf einem Feld mit deiner Plane, auf dem noch Matter liegt, steht auf dem Zettel direkt unter der Matter `Harvesting 8 / 12`. Auf allen anderen Feldern steht nichts.

- Die Zeile steht auf dem kleinen Zettel und damit auch auf dem großen: Dort bestellt man die Dots und will sehen, ob noch welche fehlen.
- Bestellt man ein Gebäude und fehlt dadurch ein Dot beim Ernten, sinkt die erste Zahl.
- Dots, die man wegschickt, zählen noch mit: Nach den Regeln wird erst geerntet und dann gezogen.
- Dots in Ausbildung zählen nicht mit, sie stehen auf demselben Zettel unter „In training“.
- Bei mehr als 12 Dots steht `12 / 12`, ohne die überzähligen zu nennen. Wie viele da sind, steht unter „Units“.
- Nach dem Spielende bleibt die Zeile, wie sie ist. Sie sagt dann, wie viele ernten könnten.

Verworfen: `Room for 12 Dots` auf Feldern ohne deine Plane. Die Grenze ist auf allen Karten und Feldern dieselbe 12, ein freies Feld sagt also nichts Neues. Das ändert sich erst, wenn Felder verschiedene Grenzen bekommen.

## Umsetzung

Die Ernte ist eine Tatsache über das Feld wie die Einheiten und Gebäude und steht deshalb in `KnownField`: `FieldOwner.Harvest`, ein `FieldHarvest` oder nichts. Wer erntet, kommt aus `Harvest.Of` mit den Befehlen des Blatts, die Grenze aus `Harvest.Capacity`. Der Core ist unverändert. `FieldSlip` liest sie aus seinem Feld, eine Ansicht der Karte und ein Zuschauer könnten es genauso.

Ändert ein Befehl die Zahl, wird sie neu geschrieben, sobald der Stift mit dem Zeichen fertig ist, wie die Matter auf dem Post-it.

## Nicht Teil

Die Auslastung auf der Karte, wie viele Züge die Matter noch reicht.
