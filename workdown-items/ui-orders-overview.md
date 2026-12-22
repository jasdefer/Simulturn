---
id: ui-orders-overview
title: Vor dem Abgeben sieht man nicht, was bestellt und was offen ist
status: todo
created: 2026-12-22
parent: ui
depends_on:
- ui-orders
- ui-movement
- ui-map-views
- ui-table-chess-clock
- ui-table-closeup
---
## Problem

Was man in einem Zug bestellt hat, steht nur auf den Zetteln der einzelnen Felder. Ob ein Feld vergessen wurde oder Matter übrig ist, merkt man erst nach dem Abgeben.

## Idee

Zwei Teile aus [[ui-table]] und [[ui-concept]]:

- Die Ansicht Orders zeigt auf der Karte, was in diesem Zug bestellt ist.
- Der Zettel unter der Schachuhr sagt, was noch offen ist („To do“, ungenutzte Matter). Er liegt nur da, wenn etwas offen ist, und nennt auf dem Tisch nur die Zahl. Welche Felder es sind, zeigt die Nahansicht; ein Tipper auf ein Feld dort legt den Zettel zurück und wählt das Feld.

## Offen

- Was „offen“ heißt: ein freier Trainingsplatz, eine Armee, die steht, Matter, die für etwas reicht. Das ist eine Einschätzung der UI und keine Regel.
- Ob beide Teile zusammengehören oder zwei Items sind. Das zeigt sich, wenn [[ui-orders]] steht.
- „Same as last turn“.

## Nicht Teil

Abgeben ([[ui-first-game]]).
