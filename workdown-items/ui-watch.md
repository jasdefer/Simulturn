---
id: ui-watch
title: Einem Spiel zwischen zwei Bots zuschauen
status: todo
created: 2026-12-15
updated: 2026-12-21
parent: ui
depends_on:
- games-coordinator
- ui-style-base
- ui-table
- ui-table-material
- ui-map-overview
- ui-table-block
---
## Ziel

Das erste Spiel im Browser, noch ohne Eingabe: zwei Bots spielen, man sieht jeden Zug. Das prüft Koordinator und Kartenzeichnung zusammen, und der Gott-Modus aus [[ui-concept]] fällt dabei ab.

Die Karte und der Block sind seit dem 2026-12-21 eigene Items und liegen davor: [[ui-map-overview]] zeichnet einen Zustand, [[ui-table-block]] legt ihn als Block auf den Tisch. Hier kommt das Spiel dazu. Was sonst auf den Tisch gehört, folgt einzeln: [[ui-table-turn-note]], [[ui-table-logbook]], [[ui-table-field-slip]].

## Umfang

- Der Tisch bekommt „Watch two bots play“: zwei Bots aus `BotCatalog`, eine Karte aus `MapGeneratorOptions.Playable`, ein Seed. Wie das Hauptmenü aussieht, ist in [[ui-table]] offen; hier genügt ein schlichter Einstieg.
- Das Spiel läuft im Browser über den Koordinator. Die UI ist Beobachter mit vollem Zustand.
- Der Block aus [[ui-table-block]] zeigt die Karte des Zugs, den man ansieht.
- Am Block blättert man an den Ecken einen Zug vor oder zurück. Dazu: zum letzten Zug, laufen lassen und anhalten. Wo die Griffe dafür liegen, ist hier zu klären; [[ui-table]] kennt sie noch nicht.
- Das Ende des Spiels als Stempel mit Sieger und Zugzahl.
- Der Zustand der UI als MVU: ein `record`, ein `union` der Nachrichten, eine reine Funktion `Update`, mit Tests.
- Danach prüfen, ob das Werkzeug `/map` weg kann: Es zeigt eine Karte in jeder Breite und hell wie dunkel, ohne Tisch. Zeigt der Block das genauso gut, braucht es `/map` nicht mehr.

## Akzeptanzkriterien

- Ein Spiel zwischen `rules` und `random` läuft im Browser bis zum Ende, die UI bleibt dabei bedienbar.
- Jeder Zug lässt sich wieder ansehen. Die Karte eines alten Zugs zeigt den Zustand dieses Zugs.
- Dasselbe Spiel (Bots, Karte, Seed, Sitz) endet wie in `replay` im Lab.
- Ein angehaltener Tab im Hintergrund beendet das Spiel nicht.

## Nicht Teil

Die Zeichnung der Karte ([[ui-map-overview]]), das Aussehen und der Platz des Blocks ([[ui-table-block]]), Post-it und Schachuhr ([[ui-table-turn-note]]), das Logbuch und die Marke für Züge mit Kampf ([[ui-table-logbook]]), der Zettel eines Feldes ([[ui-table-field-slip]]), die Sicht eines Sitzes mit Fog of War, Erinnerungen, die übrigen Ansichten, das Kampf-Panel, Eingabe.
