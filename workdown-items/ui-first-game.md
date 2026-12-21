---
id: ui-first-game
title: Ein ganzes Spiel gegen den Regelbot
status: todo
created: 2026-12-15
updated: 2026-12-20
parent: ui
depends_on:
- ui-watch
- ui-table-turn-note
- ui-table-chess-clock
- ui-table-logbook
- ui-table-field-slip
---
## Ziel

Ein Mensch spielt ein ganzes Spiel gegen den Regelbot, mit Fog of War und schlichter Eingabe. Ab hier lässt sich prüfen, wie sich das Spiel anfühlt, und ob ein Mensch, der die Regeln kennt, gegen den Regelbot verlieren kann (das offene Kriterium aus [[ai-opponents-too-weak]]). Jedes spätere Item ersetzt ein schlichtes Teil durch das aus den Mock-ups von [[ui-concept]].

## Umfang

- Das leere Heft auf dem Tisch startet ein Spiel gegen `rules` mit Vorgaben für Karte, Sitz und Seed.
- Die UI hängt an der Sitz-Verbindung und zeigt nur die Sicht des eigenen Sitzes. Was nicht mehr in Sicht ist, zeigt sie als Erinnerung (`Knowledge`), schraffiert und mit dem Zug der Sichtung.
- Der Zettel eines eigenen Feldes: pro Einheitentyp und pro Gebäudetyp eine Zeile mit − / +, der Zahl und „max n“ aus `Orders.Possible`. Nach jeder Änderung wird neu gefragt. Was nicht geht, ist grau mit dem Grund.
- Bewegen schlicht: Feld wählen, greifen, Ziel wählen; bewegt werden alle beweglichen Kämpfer, auf einem Feld mit nur Dots ein Dot. Die Menge lässt sich im Zettel ändern. Die Ziele kommen aus `Movement.Destinations`.
- Die Leiste: Zug, Matter vorher → nachher und Einkommen (`Costs.Budget`, `Harvest.Forecast`), Platz, Abgeben.
- Abgeben ist endgültig. Danach wartet die Seite auf den Bot, dann kommt die nächste.
- Der Report des letzten Zugs als Liste aus dem `PlayerTurnReport`: Kämpfe mit den Armeen vorher und nachher, Abgebrochenes, Fertiges, Einkommen.
- Zurückblättern zeigt alte Seiten aus den aufgehobenen Sichten, ohne Eingabe.
- Nach dem Spielende ist alles offen: Der Zeitstrahl zeigt den vollen Zustand.
- Ein Fehler der Engine erscheint als Zettel, die eingegebenen Befehle bleiben.

## Akzeptanzkriterien

- Ein Spiel gegen `rules` lässt sich von Zug 1 bis zum Ende spielen, auf dem Desktop und auf einem Handy.
- Die UI bietet keinen Befehl an, den `CommandValidator` ablehnt: Eine Abgabe kommt nie mit gebrochenen Regeln zurück. Ein Test spielt dazu Zufallszüge über das `Update` der UI.
- Während des Spiels zeigt die UI nichts, was nicht aus den eigenen Sichten folgt.
- Die UI rechnet keine Regel selbst: Grenzen, Preise, Einkommen und Ziele kommen aus `Engine`.
- Für einen Zug 20 aus einem echten Spiel stehen die gezählten Klicks in diesem Item, als Vergleichswert für die späteren Items.

## Nicht Teil

Forschen, der Ring als Griff und das Etikett am Pfeil, die Ansichten Matter, Units und Orders, das Kampf-Panel, die Prognose gegen eine Wache, „To do“ und „Same as last turn“, der Speicher mit Reload.
