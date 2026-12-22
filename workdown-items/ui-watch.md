---
id: ui-watch
title: Einem Spiel zwischen zwei Bots zuschauen
status: todo
created: 2026-12-15
updated: 2026-12-22
parent: ui
depends_on:
- games-coordinator
- ui-style-base
- ui-table
- ui-table-material
- ui-map-overview
- ui-table-block
- ui-table-sample-game
---
## Idee

Ein Spiel zwischen zwei Bots, das man selbst wählt und das läuft, während man zusieht. Dabei fällt der Gott-Modus aus [[ui-concept]] ab.

Zweimal verkleinert. Am 2026-12-21 kamen die Karte ([[ui-map-overview]]) und der Block ([[ui-table-block]]) in eigene Items. Am 2026-12-22 kam das Blättern durch ein fertig gespieltes Spiel nach [[ui-table-sample-game]]: Zuerst entstehen alle Gegenstände des Tischs an einem solchen Spiel als Platzhalter, und solange die Karte wenig zeigt, hat man vom Zuschauen nichts. Hier bleibt, was erst ein Spiel braucht, das läuft.

## Was bleibt

- Ein Einstieg „Watch two bots play“: zwei Bots aus `BotCatalog`, eine Karte aus `MapGeneratorOptions.Playable`, ein Seed. Wie das Hauptmenü aussieht, ist in [[ui-table]] offen; hier genügt ein schlichter Einstieg.
- Das Spiel wird Zug für Zug gespielt, während man zusieht, und die UI bleibt dabei bedienbar.
- Laufen lassen, anhalten, zum letzten Zug.
- Das Ende des Spiels als Stempel mit Sieger und Zugzahl.

## Offen

- Wo die Griffe für Laufen und Anhalten liegen. [[ui-table]] kennt sie nicht.
- Ob das ein eigener Schritt ist oder mit dem Replay zusammenfällt: Ein gespeichertes Spiel anzusehen ist dasselbe ohne das Warten.
- Wie ein Spiel im Browser Zug für Zug läuft, ohne die Seite anzuhalten, auch mit dem Tab im Hintergrund.

## Akzeptanzkriterien

- Ein Spiel zwischen `rules` und `random` läuft im Browser bis zum Ende, die UI bleibt dabei bedienbar.
- Dasselbe Spiel (Bots, Karte, Seed, Sitz) endet wie in `replay` im Lab.
- Ein angehaltener Tab im Hintergrund beendet das Spiel nicht.

## Nicht Teil

Das Blättern ([[ui-table-sample-game]]), jeder Gegenstand des Tischs (eigene Items, siehe [[ui]]), die Sicht eines Sitzes ([[ui-seat-view]]), Eingabe.
