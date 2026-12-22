---
id: ui-table-field-slip
title: Was auf einem Feld steht, zeigt sein Zettel
status: todo
created: 2026-12-20
updated: 2026-12-22
parent: ui
depends_on:
- ui-table-sample-game
---
## Problem

Die Karte zeigt von einem Feld nur das Wichtigste: eine Zahl, einen Rand. Welche Einheiten und Gebäude es genau sind, was dort ausgebildet und gebaut wird, sieht man nicht. [[ui-table]] legt dafür den Zettel eines Feldes neben den Block, sodass die Karte ganz sichtbar bleibt.

## Ziel

Ein Klick auf ein Hexagon legt seinen Zettel neben den Block, zum Lesen. Bestellt wird dort erst in [[ui-orders]].

## Akzeptanzkriterien

- Der Zettel ist nicht von sich aus offen. Ein Klick auf ein Feld legt ihn hin, ein Klick auf ein anderes Feld tauscht ihn.
- Er zeigt als schlichte Liste, was auf dem Feld steht und was dort läuft.
- Die Karte bleibt ganz sichtbar, das gewählte Feld ist auf ihr markiert.
- Bei einem alten Zug zeigt der Zettel den Stand dieses Zugs.

## Nicht Teil

Eingabe ([[ui-orders]]), Fog of War und Erinnerungen ([[ui-seat-view]]), die Bewegung beim Auflegen, der Zettel auf dem Handy (offen in [[ui-table]]).
