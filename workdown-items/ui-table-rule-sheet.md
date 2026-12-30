---
id: ui-table-rule-sheet
title: Die Regeln eines Spiels stehen nirgends in der App
status: todo
created: 2026-12-30
parent: ui
depends_on:
- ui-table-closeup
---
## Problem

Was etwas kostet, zeigt die Leiste auf dem Zettel eines Feldes. Alles andere muss man auswendig wissen oder im Code nachsehen: wie lange etwas dauert, wie viel Platz es braucht, wer wen kontert, wie weit man zieht und sieht. Aufgefallen am 2026-12-30 beim ersten eigenen Spiel gegen `rules`.

## Idee

Ein Regelblatt liegt auf dem Tisch und lässt sich hochheben wie jedes andere Ding ([[ui-table-closeup]]). [[ui-concept]] nennt es schon als Gegenstand auf dem Schreibtisch, mit „vielleicht“.

Die Werte kommen aus den Settings des laufenden Spiels und sind nirgends abgeschrieben. Die Settings sind Teil jeder Sicht, also allen Spielern offen.

Was darauf stehen könnte:

- Einheiten: Kosten, Dauer, Platz, Reichweite, Schaden an Gebäuden, wo sie ausgebildet werden
- Gebäude: Kosten, Dauer, Platz, den sie geben, Panzerung
- Kampf: wer wen kontert, wie viel ein Dot zählt
- Ernte: was ein Dot pro Zug bringt, wie viele auf einem Feld ernten ([[ui-field-harvest]])
- Sicht: wie weit man alles sieht, wie weit nur Gebäude und Matter
- Upgrades: Stufen, Kosten, Dauer, Wirkung

## Offen

- Wo es liegt. Links ist die Spalte mit den Spielerkarten voll, und das Logbuch kommt auch dorthin ([[ui-table]]).
- Was man sieht, ohne es hochzuheben. Vielleicht nur, wer wen kontert, vielleicht gar nichts.
- Ob es auch auf dem Schreibtisch liegt, dann mit den Standardregeln.
- Ob die Einstellungen der Karte dazugehören (Größe, Vorkommen, Wachen) oder nur die Regeln.

Das klärt am besten ein Mock-up.

## Nicht Teil

Regeln ändern, eine Anleitung für Anfänger.
