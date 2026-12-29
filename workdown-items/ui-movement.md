---
id: ui-movement
title: Einheiten lassen sich nicht bewegen
status: todo
created: 2026-12-22
updated: 2026-12-29
parent: ui
depends_on:
- ui-orders
---
## Problem

Bestellt wird auf dem Zettel eines Feldes. Eine Bewegung hat aber zwei Felder, und sie gehört auf die Karte.

## Idee

Schlicht zuerst, wie in [[ui-first-game]] vorgesehen: Feld wählen, greifen, Ziel wählen. Bewegt werden alle beweglichen Kämpfer, auf einem Feld mit nur Dots ein Dot; die Menge lässt sich im Zettel ändern. Die Ziele kommen aus `Movement.Destinations`. Die Bewegungen dieses Zugs liegen als Pfeile über jeder Ansicht.

Das Teil aus den Mock-ups (der Ring als Griff, das Etikett am Pfeil, drei Tipper auf dem Handy) kann dieses ersetzen, wenn das schlichte beim Spielen stört.

Geschnitten am 2026-12-22 aus [[ui-first-game]].

## Was heute ist

`Sketch.Arrow` zeichnet einen Pfeil, die Karte zeichnet noch keinen. `MapDrawing` kennt das gewählte Feld, aber keine Ziele.

## Offen

- Ob „kein Modus“ ([[ui-table]]) mit Greifen und Ziel wählen zusammengeht: Zwischen den beiden Klicks ist die Karte in einem anderen Zustand.
- Wie die Ziele auf der Karte markiert sind.
- Wie man ein Feld mit der Tastatur wählt: Die Pfeiltasten blättern schon (aus [[ui-table-field-slip]]). Zum nächsten Feld, das noch etwas bestellen kann, springt seit [[ui-orders]] die Leertaste.
- Die Tasten für die sechs Nachbarn. Q W E R und A S D F G bilden aus und bauen ([[ui-orders]]), W E / A D / Y X aus [[ui-concept]] geht deshalb nicht mehr. Vorschlag: U I / H K / N M, sie liegen genauso im Sechseck und auf einer englischen Tastatur an derselben Stelle. Ein Feld damit zu wählen ist seit dem 2026-12-29 ein eigenes Item, am besten vor diesem: [[ui-hotkeys]].
- Mehrere Bewegungen von einem Feld und eine Bewegung zurücknehmen.

## Nicht Teil

Die Prognose eines Kampfs am Ziel, Abgeben ([[ui-first-game]]).
