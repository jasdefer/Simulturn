---
id: ui-map-unseen
title: Ein leeres Feld sieht erkundet und unerkundet gleich aus
status: todo
created: 2026-12-28
updated: 2026-12-30
parent: ui
depends_on:
- ui-seat-view
---
## Problem

Die Karte schraffiert, was man nicht mehr sieht, aber nur, wo sie auch etwas zeigt ([[ui-seat-view]]). Ein leeres Feld bleibt leeres Papier, egal ob man es gerade sieht, vor 20 Zügen gesehen hat oder noch nie. Dort kann längst ein Gegner stehen. Nur der Zettel des Feldes sagt, wann es zuletzt gesehen wurde.

Beim ersten eigenen Spiel gegen `rules` hat genau das gefehlt (2026-12-30): Man will drei Arten von Feldern unterscheiden, gerade in Sicht, früher gesehen und noch nie gesehen. Das Item ist deshalb vorgezogen.

Das `t−30` auf dem Start eines Gegners führt auch in die Irre: Es klingt nach „vor 30 Zügen gesehen“, dabei hat man die Einheiten nie gesehen und kennt sie nur vom Start der Karte.

## Idee

| Feld | Aussehen |
|---|---|
| gerade in Sicht | klares Papier, wie heute |
| früher gesehen | schraffiert mit `t−4`, auch wenn es leer war |
| nie gesehen | schraffiert mit `?` statt des Alters |

Was die Karte vom Start her zeigt und man nie gesehen hat, behält seine Zahl und bekommt das `?`. Das ändert [[ui-concept]], wo nie Gesehenes leeres Papier bleibt.

## Was heute ist

`SharedChannels.Age` setzt das Alter eines Feldes (`FieldChannels.Age`) für alle Ansichten, und nur, wenn das Feld etwas zeigt, das nicht einem selbst gehört. `KnownField` sagt für Gebäude und Matter und eigens für die Einheiten, ob sie in Sicht sind, früher gesehen wurden oder nie (`Sight`). Die Ansichten nehmen davon nur das Alter, und das zählt bei „nie gesehen“ seit Zug 0.

## Offen

- Am Anfang wäre fast die ganze Karte schraffiert. Ob das unruhig wirkt und leere Felder eine leichtere Schraffur brauchen, zeigen Bilder von Zug 0, 10 und 30.
- Am Rand der Sicht sieht man Gebäude und Matter, aber keine Einheiten. Vorschlag: Das Feld gilt als nicht ganz gesehen und bleibt schraffiert.
- Das Alter ist auf dem Handy zu klein zum Lesen.

## Nicht Teil

Der Ring und die weiteren Ansichten ([[ui-map-views]]).
