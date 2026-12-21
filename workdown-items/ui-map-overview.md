---
id: ui-map-overview
title: Die Karte zeigt keinen Spielzustand
status: todo
created: 2026-12-21
parent: ui
depends_on:
- ui-style-base
---
## Idee

Die Karte eines Spielzustands als eigenes Teil, das man für sich ansehen kann: ohne Tisch, ohne Block, ohne laufendes Spiel. Jeder Gegenstand auf dem Tisch braucht sie, zuerst der Block ([[ui-table-block]]).

Geschnitten am 2026-12-21 aus [[ui-watch]], das Karte, Block und laufendes Spiel auf einmal bauen sollte.

## Was heute ist

`/map` zeichnet eine erzeugte Karte als Sechsecke mit einer Zahl für die Matter. Was in einem Spiel auf einem Feld steht (Einheiten, Gebäude, laufender Bau, der Besitzer), zeichnet nichts. Die Zeichen, Stifte und Linien dafür gibt es seit [[ui-style-base]], aber nur einzeln auf `/style`: Zusammen auf einer Karte mit vielen Feldern hat sie noch niemand gesehen.

[[ui-concept]] beschreibt die Kanäle eines Feldes und die Ansicht Overview: Einheiten in der Mitte mit der Fläche des Besitzers, sonst Matter, Gebäude als Rand, laufender Bau gestrichelt.

## Offen

- Wie viel der Ansicht Overview der erste Stand zeigt. Ein Vorschlag: nur Mitte, Fläche und Rand, ohne Ring, Marken und Pfeile.
- Woher die Zustände zum Ansehen kommen: der Start einer erzeugten Karte zeigt kaum etwas, ein Zug aus der Mitte eines Spiels zwischen zwei Bots mehr.
- Ob die Karte hier schon den vollen Zustand und die Sicht eines Sitzes zeichnen kann oder zuerst nur den vollen.
- Wie sie sich dem Platz anpasst, den sie bekommt.

## Nicht Teil

Der Block und der Tisch ([[ui-table-block]]), ein laufendes Spiel und das Blättern ([[ui-watch]]), Auswahl und Eingabe.
