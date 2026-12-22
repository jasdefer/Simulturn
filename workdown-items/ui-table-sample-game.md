---
id: ui-table-sample-game
title: Der Block zeigt nur den Start einer Karte
status: todo
created: 2026-12-22
parent: ui
depends_on:
- ui-table-block
- ui-map-overview
---
## Problem

Auf `/game` liegt der Block mit dem Startzustand einer Karte. Was später auf den Tisch kommt (der Zettel eines Feldes, das Post-it, das Logbuch), zeigt an einem Startzustand fast nichts: Niemand hat gekämpft, nichts wird gebaut. Jeder dieser Gegenstände braucht ein Spiel, an dem man ihn prüfen kann, lange bevor in der UI ein Spiel läuft.

## Idee

Auf dem Tisch liegt ein fertig gespieltes Spiel zwischen zwei Bots, als Platzhalter für jedes spätere Spiel. Die Ecken des Blocks blättern einen Zug vor und zurück. Ab hier ist jeder neue Gegenstand sofort an jedem Zug eines echten Spiels zu sehen.

Geschnitten am 2026-12-22 aus [[ui-watch]]: Das Blättern kommt hierher, das Spiel, das läuft, während man zusieht, bleibt dort.

## Was heute ist

`/map` spielt so ein Spiel schon (`SampleGame`) und zeigt die Karte jedes Zugs, aber ohne Tisch. `SampleGame` hält nur die Zustände. Die Ecken des Blocks liegen flach und tun nichts (`Pad`, `BackLabel`, `ForwardLabel`).

## Ideen zum Bau

- `SampleGame` gehört zu `/map`, und ein Feature nutzt kein anderes: Es wird ein Baustein.
- Das Beispielspiel hält für jeden Zug alles, was ein Gegenstand später braucht: den vollen Zustand, den `TurnReport` und daraus die Sicht jedes Sitzes (`FogOfWar`). So muss kein späteres Item das Spiel erweitern, und es gibt keine erfundenen Daten.
- Die Seite hält, welcher Zug oben liegt. Mehr Zustand braucht es hier nicht.
- Danach prüfen, ob `/map` weg kann: Es zeigt die Karte in jeder Breite und hell wie dunkel. Zeigt der Tisch das genauso gut, braucht es das Werkzeug nicht mehr.

## Offen

- Wie man mehr als einen Zug weit kommt (zum ersten, zum letzten Zug). Das Logbuch springt später zu einem Zug ([[ui-table-logbook]]); bis dahin genügt vielleicht ein schlichter Griff.
- Welches Spiel der Platzhalter ist: fest (zwei Bots, eine Karte, ein Seed) oder wählbar wie auf `/map`.
- Ein Spiel zu spielen dauert im Browser einen Moment. Was der Tisch solange zeigt.

## Nicht Teil

Ein Spiel, das läuft, während man zusieht, und der Stempel am Ende ([[ui-watch]]). Jeder weitere Gegenstand. Die Sicht eines Sitzes auf der Karte ([[ui-seat-view]]).
