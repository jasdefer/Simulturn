---
id: ui-table-block
title: Auf dem Tisch liegt kein Block für die Karte
status: done
created: 2026-12-21
updated: 2026-12-21
completed: 2026-12-21
parent: ui
depends_on:
- ui-table
- ui-table-material
- ui-map-overview
---
## Idee

Der Malblock aus [[ui-table]] als erster Gegenstand auf dem Tisch: Er liegt in der Mitte und zeigt die Karte eines festen Zustands ([[ui-map-overview]]). Ein Spiel läuft noch nicht. Jeder weitere Gegenstand richtet sich nach ihm, und er ist der erste, der einen Inhalt gereicht bekommt.

Geschnitten am 2026-12-21 aus [[ui-watch]].

## Was heute ist

Seit [[ui-table-material]] gibt es Holz, ein Blatt und den Schatten, aber keinen Gegenstand: Der Tisch zeigt ein Blatt mit dem Titel.

Im ersten Anlauf am Material war der Stapel von Seitenkanten unter der Spielseite falsch gezeichnet ([[ui-table]], „Was heute ist“).

## Entschieden

Am 2026-12-21:

- Man sieht dem Block an, dass die alten Züge darunter liegen. Dafür ist er ein Block und kein loses Blatt.
- Die Kanten der unteren Blätter sind keine Knöpfe. Zu einem alten Zug führen die Ecken des Blatts und das Logbuch ([[ui-table]]).
- Der Block hat kein festes Format. A3 war nie eine Zahl von Pixeln, und mit seinem Seitenverhältnis bleibt neben dem Block zu wenig Platz. Der Block nimmt die Höhe, seine Breite ist, was die beiden Seiten übrig lassen.
- Auf dem Handy nimmt der Block die ganze Breite, ohne Holz daneben. Die anderen Gegenstände liegen darunter.
- Der Block ist ein Baustein: Er regelt Blatt, Kanten, Schatten und die Griffe zum Blättern und bekommt seinen Inhalt gereicht. Vom Spiel und von der Karte weiß er nichts. Im Replay ist es derselbe Block mit anderem Inhalt.
- Gebaut wird nur der Block und noch kein allgemeiner Baustein für jeden Gegenstand auf dem Tisch. Was Block, Post-it und Logbuch gemeinsam haben, zeigt der zweite Gegenstand.

## Gebaut

Am 2026-12-21, auf dem Branch `ui-table-block`:

- Ein neuer Ordner `Table` in `Web.Client` für die Gegenstände des Tischs, als Baustein wie `Map` und `Signs`. Der Tisch eines Spiels und später das Replay nutzen ihn, `/style` zeigt sein Muster.
- Der Baustein heißt `Pad`, das englische Wort für den Block. Er bekommt den Inhalt als `ChildContent` und für das Blättern je eine Beschriftung und einen Callback: Mit Beschriftung ist die Ecke umgeschlagen und nennt das Blatt, ohne liegt sie flach. Solange kein Spiel läuft, liegen beide flach.
- Der Block füllt den Platz, den er bekommt, wie `MapDrawing`. Wo er auf dem Tisch liegt, legt die Seite fest, die den Tisch deckt.
- Alles am Aussehen (Kanten, Leimstreifen, Schatten des Blocks) steht als Variable und Klasse in `style.css`, das Stylesheet der Komponente ordnet nur an.
- Ein unteres Blatt ist dasselbe Rechteck wie das oberste, nur verschoben. So stimmen die Ecken von selbst.
- Der feste Zustand ist der Startzustand der Karte „Guarded“ aus `DefaultSettings`. `SampleGame` gehört zu `/map`, und ein Feature nutzt kein anderes.
- Der Block liegt auf dem Tisch eines Spiels, einer eigenen Seite `/game` (Feature `GameTable`). `/` bleibt der aufgeräumte Tisch, das Menü, und bekommt einen Weg dorthin. Zuerst lag der Block auf `/`, das war falsch.
- Der Tisch eines Spiels hat drei Spalten: links ein Zettel mit dem Weg zurück, in der Mitte der Block, rechts noch leeres Holz für den Zettel eines Feldes und das Logbuch. Unter 1100 Pixel Breite fällt die rechte Spalte weg, unter 720 liegt der Block oben in voller Breite.
- Der Streifen oben ist ein Gewebeband mit Licht und Schatten. Als glatter Farbstreifen wirkte er fremd.
- Das Korn des Papiers ist weicher: ein feiner Zahn und sanfte Wolken statt harter Sprenkel, die auf dem großen Blatt fleckig wirkten. Das gilt für jedes Blatt ([[ui-table-material]]).
- Gesehen am Desktop in beiden Schemata (1376 × 774).
- Die Zeichenfläche „Block“ zeigte drei Arten von Kanten: ein verschobener Stapel, ein geleimter Block mit den Blättern unter der unteren Kante, ein geleimter Block auf seiner Pappe. Gebaut ist die zweite, und am Bildschirm passt sie.
- Geblättert wird an den unteren Ecken des Blatts. Das Blättern selbst tut erst mit einem Spiel etwas ([[ui-watch]]).

## Offen

- Auf einem Handy ist der Block an keinem Gerät geprüft.

## Nicht Teil

Die Karte selbst ([[ui-map-overview]]), ein laufendes Spiel und der Stempel ([[ui-watch]]), alle anderen Gegenstände, Animationen.
