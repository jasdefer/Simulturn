---
id: ui-map-unseen
title: Ein leeres Feld sieht erkundet und unerkundet gleich aus
status: done
completed: 2026-12-30
created: 2026-12-28
updated: 2026-12-31
parent: ui
depends_on:
- ui-seat-view
---
## Problem

Die Karte schraffierte, was man nicht mehr sieht, aber nur, wo sie auch etwas zeigt ([[ui-seat-view]]). Ein leeres Feld blieb leeres Papier, egal ob man es gerade sah, vor 20 Zügen gesehen hatte oder noch nie. Dort kann längst ein Gegner stehen. Beim ersten eigenen Spiel gegen `rules` hat genau das gefehlt (2026-12-30).

## Entschieden und gebaut (2026-12-30)

Jedes Feld zeigt, wie viel man von ihm sieht, und sonst sagt die Schraffur nichts mehr: je weniger, desto dichter der Bleistift.

| Stufe | Was man sieht | Aussehen |
|---|---|---|
| ganz in Sicht | alles | klares Papier |
| halb in Sicht | Matter und Gebäude, keine Einheiten | wenige Striche |
| früher gesehen | nichts mehr, das Feld zeigt eine Erinnerung | dichte Striche |
| nie gesehen | nichts, das Feld zeigt den Start der Karte | dichte Striche in beide Richtungen |

- **Wann man ein Feld zuletzt gesehen hat, steht nicht mehr auf der Karte.** Das `t−4` ist weg, der Zettel des Feldes sagt es weiter. Damit ist auch erledigt, dass es auf dem Handy zu klein war.
- **Die Stufe gilt für jedes Feld, ab Zug 0 und in jeder Ansicht gleich.** Auch ein Feld mit eigenen Gebäuden ist schraffiert, wenn keine Einheit in der Nähe ist: Dort kann ein Gegner stehen.
- **Die Farbe des Besitzers bleibt.** Vorher ersetzte die Schraffur die Fläche und hatte ihre Farbe. Jetzt liegt sie in Bleistift darüber.
- **Erinnertes ist nicht mehr blass.** Auf der dichten Schraffur waren die Zahlen so kaum zu lesen. Seit dem 2026-12-31 gilt das auch für den Ring einer Wache: Die Schraffur sagt es schon, und blass heißt am Ring „zieht ab“.

- **Die Startarmee eines Gegners steht nur in Zug 0 auf der Karte** (2026-12-31). Danach zeigt sein Start den Rand der Gebäude und die Matter, bis man seine Einheiten einmal gesehen hat. Vorher stand dort noch in Zug 30 eine 5, die nie jemand gesehen hatte und die wie eine Erinnerung aussah. Der Zettel nennt sie weiter, mit dem Hinweis, dass sie vom Start stammt. Eine Wache bleibt immer zu sehen: Sie zieht nie weg und wächst nie.

Gewählt aus drei Arten für „nie gesehen“, gezeichnet an einem echten Spiel („Sight: how much you see of a field“, [[ui-concept]]). Verworfen sind eine graue Fläche, weil eine gefüllte Fläche einem Spieler gehört, und ein `?`, weil man es suchen muss.

## Nicht Teil

Der Ring und die weiteren Ansichten ([[ui-map-views]]).
