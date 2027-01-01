---
id: ui-hotkeys
title: Vieles auf dem Tisch hat keine Taste, und keine lässt sich ändern
status: todo
created: 2026-12-29
updated: 2026-12-31
parent: ui
depends_on:
- ui-orders
---
## Problem

Ausbilden und Bauen gehen seit [[ui-orders]] mit Tasten, das meiste andere nur mit der Maus. Außerdem sind die Tasten fest eingebaut und stehen an fünf Stellen im Code: Q W E R und A S D F G in `OrderStrip`, U I / H K / N M in `MoveKeys`, 1 und 2 in `MapViews`, die Pfeile, Pos1 und Ende in `Leafing`, Leertaste, Esc, Enter und Shift in `PlayerTable`.

Gewünscht am 2026-12-29. Alles hier ist ein Vorschlag, entschieden ist noch nichts.

## Vorschlag

Drei Teile, jeder für sich zu bauen:

1. **Eine Liste aller Tasten** („was passiert“ → „welche Taste“), die der Tisch bekommt. Zeichen, Klebezettel und Hinweise lesen ihre Taste aus ihr, und ein Test prüft, dass keine zweimal vergeben ist.
2. **Tasten für das, was heute keine hat**, siehe die Tabelle.
3. **Eine Seite für die Tasten**: alle auf einen Blick und jede änderbar, gespeichert im Browser.

Zu 1 gehört wohl auch die Frage, was ein Tastendruck gerade bedeutet (aus dem Review vom 2026-12-29). Heute entscheidet das `OnKey` in `PlayerTable` der Reihe nach: Esc, Strg und Alt, Ansicht, Bestellen und Bewegen mit oder ohne Shift, Leertaste, Enter, Blättern. Dort kommt kein Test heran. Dass keine Taste zwei Dinge bedeutet, prüft bis dahin `TableKeysTest`, der Leertaste, Esc und Enter selbst aufzählen muss. Eine eigene Funktion könnte aus der Liste und dem Tastendruck sagen, was gemeint ist („bestelle Dot“, „blättere zurück“), und der Tisch führt es nur aus, mit denselben Methoden wie bei einem Klick. Sobald ein Spieler die Tasten ändern kann, steht die Belegung nicht mehr fest im Code. Dann braucht es so eine Stelle ohnehin.

Die sechs Richtungen U I / H K / N M gehören seit dem 2026-12-29 dem Bewegen ([[ui-movement]]). Alles andere bekommt seine Taste mit dem Item, das es baut, und trägt sie in die Liste ein.

## Was eine Taste brauchen könnte

| Was | Heute | Vorschlag |
|---|---|---|
| Nachbarfeld wählen | nur Maus | offen; U I / H K / N M bewegen die Armee ([[ui-movement]]) |
| ein Feld zurückspringen | nur vorwärts mit der Leertaste | Shift + Leertaste |
| zum eigenen Start | nur Maus | offen |
| zum nächsten Feld mit einem Kampf | nur Maus | offen |
| den Zettel des Feldes anheben | Tab und Enter | offen |
| das Post-it anheben | Tab und Enter | offen |
| auf dem angehobenen Zettel bestellen | nur Maus | dieselben Tasten wie auf dem Tisch |
| alles auf einem Feld zurücknehmen | einzeln mit Shift | Entf |
| Bewegen und zurücknehmen ([[ui-movement]]) | U I / H K / N M, mit Shift zurück | so lassen |
| Forschen, Spielerkarten ([[ui-table-player-cards]]) | gibt es noch nicht | offen |
| Ansicht Orders ([[ui-orders-overview]]) | gibt es noch nicht | 3, in [[ui-map-views]] freigehalten |
| das Logbuch anheben ([[ui-table-logbook]]) | Tab und Enter | offen |
| Abgeben ([[ui-table-chess-clock]]) | Enter | so lassen (entschieden am 2026-12-29) |
| alle Tasten zeigen | gibt es noch nicht | ? |

U I / H K / N M liegen auf einer deutschen und einer englischen Tastatur gleich.

## Offen

- Wo die Seite für die Tasten liegt: auf dem Schreibtisch, auf dem Tisch oder an beiden Stellen. Ohne eine solche Seite muss man jede Taste an ihrem Zeichen ablesen.
- Welcher Buchstabe auf einem Zeichen steht. Das Bestellen merkt sich den Platz der Taste, die Ansichten und das Blättern ihr Zeichen. Auf einer französischen Tastatur trägt der Platz von Q ein A, und wer Y oder Z belegt, sähe auf einer deutschen den falschen Buchstaben.
- Was geschieht, wenn man eine Taste vergibt, die schon belegt ist.
