---
id: ui-seat-view
title: Der Tisch zeigt immer den vollen Zustand
status: done
completed: 2026-12-28
created: 2026-12-22
updated: 2026-12-30
parent: ui
depends_on:
- ui-table-sample-game
- ui-table-field-slip
---
## Problem

Karte und Zettel wurden aus dem vollen Zustand gefüllt. Wer spielt, sieht aber nur, was seine Einheiten sehen, und im PvP bekommt ein Client den vollen Zustand gar nicht. Jeder Gegenstand war so nur für das Zuschauen gebaut, und für ein Spiel hätte man ihn noch einmal anfassen müssen.

Geschnitten am 2026-12-22 aus [[ui-first-game]].

## Entschieden und gebaut (2026-12-28)

Vorgezogen und zusammen mit [[ui-table-turn-note]] gebaut.

- `/game` ist die Spielsicht, gebaut für den PvP-Fall. Der Tisch bekommt pro Zug ein Blatt (`PlayerSheet`): die Sicht des Spielers, seine Befehle und was er bis dahin weiß (`Knowledge`). Einen `GameState` bekommt er nie.
- Wer das Spiel hält, gibt pro Zug die Sicht des Spielers und seine Befehle heraus: heute das Beispielspiel, später ein lokales `Game` oder ein Server. Die Blätter setzt der Client daraus zusammen (`PlayerSheet.After`), sein Wissen führt er also selbst. Gespeichert werden Settings und die Befehle aller Spieler; daraus rechnet der, der das Spiel hält, alle Züge nach ([[game-persistence]]). Ein Client kann das nicht, die Befehle des Gegners sind geheim.
- Der eigene Sitz zeichnet immer mit `Pen.Own`, die Gegner bekommen die anderen Stifte in der Reihenfolge der Sitze (`PlayerLabels.SeenBy`). Der Name bleibt der des Sitzes („Player 2“).
- Was nicht mehr in Sicht ist, zeichnet die Karte schraffiert statt gefüllt, mit dem Alter darunter (`t−4`), wie es die Legende in [[ui-concept]] vorsieht. Das Alter gehört zu der Zahl, die das Feld zeigt. Überholt durch [[ui-map-unseen]]: Die Schraffur sagt, wie viel man von einem Feld sieht, das Alter steht nur auf dem Zettel.
- Was die Karte am Anfang zeigt (Matter, Wachen, die Starts der Gegner), gilt als gewusst seit Zug 0: Zug 0 ist ganz ohne Schraffur, danach altert, was man nicht sieht. Ein Feld, auf dem nach diesem Wissen nichts ist, bleibt leeres Papier. Auch das ist mit [[ui-map-unseen]] anders: Schraffiert wird jedes Feld, von Zug 0 an.
- Der Zettel eines Feldes sagt oben, wann das Feld zuletzt gesehen wurde, und eigens die Einheiten, wenn das ein anderer Zug war. Von einem Gegner zeigt er die Zahl der Einheiten ohne Typ und die Gebäude. Bei einer Wache stehen die Typen, solange sie noch keine Einheit verloren hat: Womit sie anfängt, steht offen in den Settings.
- Was von einem Feld bekannt ist, steht an einer Stelle: `KnownField` legt das Eigene und das Gesehene zusammen, Karte und Zettel lesen beide daraus. Weitere Ansichten der Karte tun das auch.
- Kämpfe zeigt der Zettel nur, wenn man selbst dabei war. Die Matter eines Feldes über die Züge ist die, die man jeweils kannte.

## Offen

- Nach dem Spielende soll alles offen sein ([[ui-first-game]]). Heute bleibt der Tisch bei der Sicht des Spielers.
- Die Wahl der Perspektive gibt es im Spiel nicht, sie kommt mit dem Replay.

## Nicht Teil

Eingabe ([[ui-orders]]), der Report eines Sitzes im Logbuch (dort), ein Server, der nur die Sicht herausgibt.
