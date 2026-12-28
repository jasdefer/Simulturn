---
id: ui-map-views
title: Die Karte hat nur eine Ansicht
status: todo
created: 2026-12-22
parent: ui
depends_on:
- ui-table-sample-game
---
## Problem

Die Karte zeigt die Overview: pro Feld die Zahl der Einheiten oder die Matter, die Fläche des Besitzers, den Rand für Gebäude. Welche Einheiten es sind und wo wie viel Matter liegt, wenn Einheiten darauf stehen, sieht man nicht. [[ui-concept]] sieht dafür weitere Ansichten vor, und ein Feld hat dort mehr Kanäle, als die Karte heute zeichnet.

## Idee

Die Ansichten Matter und Units kommen dazu, gewechselt an Klebezetteln am Rand des Blocks ([[ui-table]]). Jede Ansicht ist wie die Overview eine reine Funktion auf die Kanäle eines Feldes.

## Was heute ist

`FieldChannels` hat Mitte, Fläche, Rand und das Alter des Wissens (Schraffur). Fußnote, Ring und Marken in den Ecken zeichnet nur `/style`; sie ziehen in `FieldDrawing` und `MapField`, wenn die Karte sie bekommt (AGENTS.md). Was eine Ansicht über ein Feld wissen muss, steht in `KnownField`, bei den eigenen Einheiten mit Typ und mit allem, was unterwegs ist.

## Offen

- An welchem Rand des Blocks die Klebezettel liegen. Rechts liegen sie direkt neben dem Zettel eines Feldes und kosten die Karte einen Streifen ([[ui-table]]).
- Ob Wechseln ein Umzeichnen ist oder alle Ansichten einmal gezeichnet und per CSS gewechselt werden ([[ui-concept]]).
- Welche Kanäle Units braucht (der Ring als Aufteilung) und ob der Ring auf einem kleinen Feld lesbar ist.
- Mausrad und Tasten zum Wechseln.

## Nicht Teil

Die Ansicht Orders ([[ui-orders-overview]]), Buildings und Vision (später), die Sicht eines Sitzes ([[ui-seat-view]]).
