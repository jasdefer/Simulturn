---
id: ui-watch
title: Einem Spiel zwischen zwei Bots zuschauen
status: todo
created: 2026-12-15
parent: ui
depends_on:
- games-coordinator
- ui-style-base
- ui-table
---
## Ziel

Das erste Spiel im Browser, noch ohne Eingabe: zwei Bots spielen, man sieht jeden Zug. Das prüft Koordinator und Kartenzeichnung zusammen, und der Gott-Modus aus [[ui-concept]] fällt dabei ab.

## Umfang

- Der Tisch bekommt „Watch two bots play“: zwei Bots aus `BotCatalog`, eine Karte aus `MapGeneratorOptions.Playable`, ein Seed.
- Das Spiel läuft im Browser über den Koordinator. Die UI ist Beobachter mit vollem Zustand.
- Die Karte in der Ansicht Overview: Einheiten in der Mitte mit der Fläche des Besitzers, sonst Matter, Gebäude als Rand, laufender Bau gestrichelt.
- Der Zeitstrahl als Streifen: vor, zurück, zur letzten Seite, laufen lassen und anhalten. Eine Marke für Züge mit Kampf.
- Ein Klick auf ein Feld zeigt im Zettel, was dort steht, als schlichte Liste.
- Das Ende des Spiels als Stempel mit Sieger und Zugzahl.
- Der Zustand der UI als MVU: ein `record`, ein `union` der Nachrichten, eine reine Funktion `Update`, mit Tests.

## Akzeptanzkriterien

- Ein Spiel zwischen `rules` und `random` läuft im Browser bis zum Ende, die UI bleibt dabei bedienbar.
- Jeder Zug lässt sich wieder ansehen. Die Karte eines alten Zugs zeigt den Zustand dieses Zugs.
- Dasselbe Spiel (Bots, Karte, Seed, Sitz) endet wie in `replay` im Lab.
- Ein angehaltener Tab im Hintergrund beendet das Spiel nicht.

## Nicht Teil

Die Sicht eines Sitzes mit Fog of War, Erinnerungen, die übrigen Ansichten, Report und Kampf-Panel, Eingabe.
