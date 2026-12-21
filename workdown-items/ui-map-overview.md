---
id: ui-map-overview
title: Die Karte zeigt keinen Spielzustand
status: done
created: 2026-12-21
updated: 2026-12-21
completed: 2026-12-21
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



## Entschieden (2026-12-21)

- Der erste Stand zeigt Mitte, Fläche und Rand. Fußnote, Ring, Marken und Pfeile fehlen.
- Die Zustände kommen aus einem Spiel zwischen zwei Bots, das `/map` im Browser spielt. Man wählt Karte, Seed, die Bots und den Zug.
- Gezeichnet wird nur der volle Zustand. Die Sicht eines Sitzes braucht eigene Zeichnung (nie Gesehenes, Erinnertes) und kommt mit dem ersten eigenen Spiel.
- Beim Zuschauen gibt es kein „meins“: Die Sitze bekommen die Stifte in ihrer Reihenfolge, der erste Sitz den eigenen.
- Die Karte füllt den Platz, den sie bekommt. Größe und Lage bestimmt, wer sie einbaut. Zoom und Verschieben gibt es nicht.
- Nach dem ersten Blick auf `/map`: Eine Zahl in Tinte war nicht als Matter zu erkennen. Die Overview ist die Ansicht Matter mit den Einheiten darüber, ein Feld ohne Einheiten mit Matter trägt den gelben Textmarker, in einer Stärke. Er ist ein Strich hinter der Zahl, keine Fläche: Als Fläche sah er aus wie ein gelber Spieler. Das Wackeln der Linien ist fast doppelt so stark (`Sketch.Wobble` 2.2 statt 1.2).

## Stand (2026-12-21)

Die Karte ist ein eigenes Teil, das die Kanäle seiner Felder zeichnet und vom Spiel nichts weiß. `/map` zeigt sie mit jedem Zug eines Bot-Spiels, in wählbarer Breite, hell und dunkel.

Angesehen wurde sie zuerst als Bild aus einem Wegwerf-Programm (drei Spiele, hell und dunkel, 600, 420 und 300 px breit), danach auf `/map` im Browser am Desktop. Auf einem Handy noch nicht.

Was dabei auffiel:

- Die Zahl der Einheiten bleibt bei einer Karte mit Radius 3 bis etwa 300 px Breite lesbar (rund 11 px Schrift). Als Faustregel: Ein Feld braucht etwa 40 px Breite.
- Die Karten sind über weite Teile eines Spiels fast leer. Auf den meisten Feldern steht nichts, auf `Guarded` und `Expansions` haben nur wenige Felder Matter.
- Die Matter eines Feldes verschwindet, sobald Einheiten darauf stehen. Das Konzept sieht dafür die Fußnote vor, die hier fehlt.
- Im Dark Mode ist die Fläche ohne Rand schwach: Ein Feld mit Einheiten, aber ohne Gebäude hebt sich wenig ab.
- Das Wackeln der Linien fällt bei dieser Größe kaum auf, das Raster wirkt wie mit dem Lineal gezogen. Seitdem verstärkt, siehe oben.
- Stehen oder bauen mehrere Spieler auf einem Feld, zeigt es den mit den meisten. Vorgekommen ist das in den angesehenen Spielen nicht.

## Nicht Teil

Der Block und der Tisch ([[ui-table-block]]), ein laufendes Spiel und das Blättern ([[ui-watch]]), Auswahl und Eingabe.
