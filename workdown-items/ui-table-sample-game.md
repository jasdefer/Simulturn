---
id: ui-table-sample-game
title: Der Block zeigt nur den Start einer Karte
status: done
created: 2026-12-22
updated: 2026-12-22
completed: 2026-12-22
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

## Was vorher war

`/map` spielte so ein Spiel schon (`SampleGame`) und zeigte die Karte jedes Zugs, aber ohne Tisch. `SampleGame` hielt nur die Zustände. Die Ecken des Blocks lagen flach und taten nichts.

## Entschieden und gebaut (2026-12-22)

- `SampleGame` ist ein Baustein (`Sample`), den `/game` und `/map` nutzen. Es hält pro Zug den `TurnResult`, also den vollen Zustand und den Report. Die Sicht eines Sitzes wird nicht mitgespeichert: `View(turn, playerId)` schneidet sie mit `FogOfWar` aus dem Zug. So muss kein späteres Item das Spiel erweitern, und es gibt keine erfundenen Daten.
- Temporär ist nur, dass beim Laden zwei Bots ein Spiel spielen. Die Form „ein Spiel als Liste seiner Züge“ brauchen das Replay und das Zurückblättern im laufenden Spiel auch.
- Welches Spiel der Platzhalter ist, steht in der Adresse: `/game` spielt „Guarded“ mit Seed 1, `rules` gegen `random`; `/game?map=Expansions&seed=7&bots=rules,rules-scout` ein anderes. Auf dem Tisch liegt dafür keine Auswahl. Ein unbekannter Wert behält den Standard.
- Die Seite hält, welcher Zug oben liegt, und sonst nichts vom Spiel.
- Blättern: Ein Klick auf eine Ecke blättert einen Zug, eine gehaltene Ecke Zug um Zug weiter wie ein Daumenkino. Die Pfeiltasten blättern einen Zug, Pos1 und Ende zum ersten und zum letzten. An den Ecken steht der Nachbarzug („Turn 11“); welcher Zug oben liegt, steht erst auf dem Post-it ([[ui-table-turn-note]]).
- Umblättern ist zu sehen und zu hören: Der Block ist oben geleimt, also klappt das Blatt über die Leimkante. Zurück hebt sich das alte Blatt ab, vor fällt das neue herunter, in 0,18 Sekunden. Es ist dieselbe Bewegung, egal wie viele Blätter es sind; mehrere auf einmal (Pos1, Ende, später das Logbuch) sind ein dickerer Stapel. Beim Halten einer Ecke wird hart geschnitten und nur das erste Blatt ist zu hören. Der Ton ist ein Papierreißen von Freesound (CC0, `wwwroot/sound`). Wer im System weniger Bewegung eingestellt hat, sieht keine.
- Bis das Spiel gespielt ist, zeigt der Block seinen Start mit flachen Ecken. Einen Text dazu gibt es nicht.
- Kein Zeitstrahl im Spiel: Einen bestimmten Zug findet man über das Logbuch ([[ui-table-logbook]]), das sagt, was passiert ist. Ein Zeitstrahl dient dem Durchfahren und gehört zum Replay; die Idee dazu (ein Lineal) steht in [[ui-table]].

Geändert am 2026-12-28 mit [[ui-seat-view]]: `View(turn, playerId)` gibt es nicht mehr. `Sheets(playerId)` gibt das Spiel, wie ein Spieler es hat, und `SampleGame` hebt dafür auch die Befehle aller Spieler auf.

## Offen

Nichts davon hält dieses Item auf; jeder Punkt zeigt sich an den nächsten Gegenständen.

- Ob `/map` weg kann: Es zeigt die Karte in jeder Breite und hell wie dunkel. Zeigt der Tisch das genauso gut, braucht es das Werkzeug nicht mehr. Dem Tisch fehlen dafür die Breite und der Wechsel des Schemas.
- Das Tempo beim Halten einer Ecke, am Bildschirm zu prüfen.
- Ob die Bewegung beim Vergleichen zweier Züge stört: Der harte Schnitt zeigt am besten, was sich geändert hat.
- Der Ton lässt sich nicht abstellen. Das kommt mit den Einstellungen, die es noch nicht gibt.
- Auf dem Handy bleibt bis zum Logbuch nur das Blättern an den Ecken.

## Nicht Teil

Ein Spiel, das läuft, während man zusieht, und der Stempel am Ende ([[ui-watch]]). Jeder weitere Gegenstand. Die Sicht eines Sitzes auf der Karte ([[ui-seat-view]]).
