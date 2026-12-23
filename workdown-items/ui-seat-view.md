---
id: ui-seat-view
title: Der Tisch zeigt immer den vollen Zustand
status: todo
created: 2026-12-22
parent: ui
depends_on:
- ui-table-sample-game
- ui-table-field-slip
---
## Problem

Karte und Zettel werden aus dem vollen Zustand gefüllt. Wer spielt, sieht aber nur, was seine Einheiten sehen. Solange es diese Sicht nicht gibt, ist jeder Gegenstand nur für das Zuschauen gebaut, und für ein Spiel müsste man ihn noch einmal anfassen.

## Idee

Jeder Gegenstand bekommt eine zweite Funktion, die ihn aus der Sicht eines Sitzes füllt (`PlayerGameState`), neben der aus dem vollen Zustand. Am Beispielspiel wählt man, von wo man schaut: von keinem Sitz oder von einem. Was nicht mehr in Sicht ist, zeigt die Karte als Erinnerung, schraffiert und mit dem Zug der Sichtung.

Geschnitten am 2026-12-22 aus [[ui-first-game]].

## Was heute ist

`Overview.Of(state, players)` füllt die Karte aus einem vollen Zustand, `FieldContents.Of` und `FieldHistory.Of` den Zettel eines Feldes, `PlayerLabels.Watching` gibt die Namen und Stifte für einen Zuschauer. Die Engine schneidet die Sicht (`FogOfWar.GetPlayerGameState`) und führt die Erinnerungen weiter (`FogOfWar.UpdateMemories`, `Knowledge.After`); aufheben muss sie der Client.

## Offen

- Wo man am Tisch die Perspektive wählt. Im Spiel wählt man sie nicht, im Replay schon ([[ui-concept]]).
- Wie ein Feld aussieht, das man nie gesehen hat, und eines, das man früher gesehen hat. Die Schraffur zeichnet bisher nur `/style`.
- Was der Zettel eines Feldes von einem Gegner zeigt: nur die Zahl der Einheiten, nach einem Kampf mehr.
- Die Stifte: Der eigene Sitz zeichnet immer mit `Pen.Own`.

## Nicht Teil

Eingabe ([[ui-orders]]), der Report eines Sitzes im Logbuch (dort), ein Server, der nur die Sicht herausgibt.
