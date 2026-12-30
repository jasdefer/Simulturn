---
id: ui-first-game
title: Ein ganzes Spiel gegen den Regelbot
status: todo
created: 2026-12-15
updated: 2026-12-30
parent: ui
depends_on:
- ui-orders
- ui-movement
- ui-seat-view
- ui-table-turn-note
- ui-table-chess-clock
---
## Ziel

Ein Mensch spielt ein ganzes Spiel gegen den Regelbot, mit Fog of War. Ab hier lässt sich prüfen, wie sich das Spiel anfühlt, und ob ein Mensch, der die Regeln kennt, gegen den Regelbot verlieren kann (das offene Kriterium aus [[ai-opponents-too-weak]]).

Verkleinert am 2026-12-22. Vorher brachte dieses Item alles auf einmal: die Sicht eines Sitzes, Bestellen, Bewegen, Abgeben, den Report. Jetzt entstehen die Gegenstände einzeln an einem Beispielspiel ([[ui-table-sample-game]]): die Sicht in [[ui-seat-view]], Bestellen in [[ui-orders]], Bewegen in [[ui-movement]]. Hier kommt das Spiel dazu, das wirklich läuft.

## Was bleibt

- Ein Einstieg auf dem Tisch startet ein Spiel gegen `rules` mit Vorgaben für Karte, Sitz und Seed. Ein einfacher ist seit dem 2026-12-29 da: „Play a game“ auf dem Schreibtisch, immer dieselbe Karte.
- Das laufende `Game` und das Abgeben sind seit dem 2026-12-29 mit der Schachuhr da ([[ui-table-chess-clock]]).
- Zurückblättern zeigt alte Blätter aus den aufgehobenen Sichten, ohne Eingabe.
- Nach dem Spielende ist alles offen: Der Tisch zeigt den vollen Zustand. Dafür muss `BotGame` den `TurnResult` jedes Zugs aufheben; heute hält es nur die Blätter des Spielers. `SampleGame` hebt sie schon auf: Hier entscheiden, ob beide dieselbe Aufzeichnung nutzen (aus dem Review vom 2026-12-30).
- Ein Fehler der Engine erscheint als Zettel, die eingegebenen Befehle bleiben.

## Wann

Technisch braucht dieses Item nur Bestellen, Bewegen, die Sicht eines Sitzes, das Post-it und die Schachuhr. Geplant ist es nach allen Gegenständen ([[ui]]). Ob ein Zettel gut aussieht, zeigt das Beispielspiel; ob sich ein Zug gut eingibt, merkt man erst beim Spielen. Es kann deshalb vorgezogen werden, sobald [[ui-movement]] steht.

## Offen

- Wo das laufende Spiel im Browser lebt. Heute hält es die Seite `/game` (`BotGame`), und Neuladen beginnt es neu. Die alten Züge hebt der Tisch als Blätter auf (`PlayerSheet`: Sicht, Befehle und Wissen, seit [[ui-seat-view]]). Dort liegen seit [[ui-orders]] auch die Befehle, die gerade eingegeben werden, auf dem letzten Blatt.
- Der Report des letzten Zugs: Mit dem Logbuch ([[ui-table-logbook]]) steht er dort, aus dem `PlayerTurnReport`. Ohne Logbuch braucht es eine schlichte Liste.

## Akzeptanzkriterien

- Ein Spiel gegen `rules` lässt sich von Zug 1 bis zum Ende spielen, auf dem Desktop und auf einem Handy.
- Eine Abgabe kommt nie mit gebrochenen Regeln zurück.
- Während des Spiels zeigt die UI nichts, was nicht aus den eigenen Sichten folgt.
- Für einen Zug 20 aus einem echten Spiel stehen die gezählten Klicks in diesem Item, als Vergleichswert für später.

## Nicht Teil

Forschen, das Kampf-Panel, die Prognose gegen eine Wache, „To do“ und die Ansicht Orders ([[ui-orders-overview]]), der Speicher mit Reload ([[game-persistence]]).
