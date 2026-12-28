---
id: fight-knowledge-is-lost
title: Was ein Kampf über ein Feld verrät, geht verloren
status: todo
created: 2026-12-27
updated: 2026-12-28
---
## Problem

Der Bericht eines Kampfes zeigt einem Spieler, der dabei war, die Armeen und Verluste aller Beteiligten. Er weiß danach also genau, was auf dem Feld übrig ist. `Knowledge` soll festhalten, was ein Spieler aus allen seinen Sichten weiß, übernimmt davon aber nur einen Teil.

Beispiel: Im Zentrum steht eine Wache aus 2 Dreiecken, 2 Kreisen und 2 Quadraten. Ein Spieler greift an, verliert alles und nimmt der Wache 3 Einheiten ab. Steht keine andere Einheit von ihm in Sichtweite, bleibt in `Knowledge` die Zahl aus der letzten Sichtung stehen, also 6.

- **Wache:** Beide Bots halten sie weiter für voll. Sieht der Spieler das Feld, stimmt die Zahl, die Typen schätzen die Bots aber auch dann, obwohl der Bericht sie gezeigt hat.
- **Gegner:** Auch von ihm fehlt, wie viele Einheiten zuletzt auf dem Feld standen. Was er im letzten Kampf behalten hat, ist bekannt, aber nicht wo.
- **UI:** Sie zeigt seit [[ui-seat-view]], was ein Spieler weiß, und damit dieselbe veraltete Zahl. Auf dem Zettel eines Feldes steht nach einem Kampf nur, wie viele Einheiten die Wache hat. Hebt man ihn hoch, steht darunter im Kampf, welche es sind.

## Funde

Stand 2026-12-27, im Code nachgelesen, nicht mit einem Test nachgestellt. Vor der Umsetzung neu zu prüfen.

- `Knowledge.Units` liest nur die Erinnerungen, und `FogOfWar.UpdateMemories` füllt sie nur aus den Beobachtungen der Sicht, nie aus dem Bericht.
- `Knowledge.LastSurvivors` hält die überlebenden Kämpfer pro Gegner, ohne Feld, ohne Zug und ohne neutrale Armeen.
- `OpponentModel.NeutralArmy` (Regelbot) und `Belief.Guards` (Such-Bot) schätzen die übrige Wache beide auf dieselbe Weise: die gesehene Zahl im Verhältnis der Startarmee.

## Gedanken

- Eine Wache bewegt sich nicht, ein Gegner kann weiterziehen. Wie viel das Wissen später noch wert ist, hängt also davon ab, von wem es handelt und wie alt es ist.
- Auch eine Wache kann inzwischen jemand anderes geschwächt haben.
- Vorschlag vom 2026-12-28, nur in `Knowledge`, die Regeln bleiben: `After` merkt sich pro Feld, was laut Bericht im letzten eigenen Kampf von der Wache übrig blieb. Solange keine spätere Sichtung weniger zählt, sind das ihre Typen, denn sie bekommt nie Einheiten dazu. Zählt eine Sichtung weniger, hat ein anderer gekämpft, und man kennt wieder nur die Zahl.
- „Start minus eigene Verluste“ genügt nicht: Hat vorher schon ein anderer gekämpft, stimmt es nicht. Was laut Bericht übrig blieb, stimmt immer.
- Geschätzt wird nur noch, was unbekannt ist, mit einer Funktion in `Simulturn.Bots` für beide Bots statt zwei.

## Offene Fragen

- Ist der Rest nach einem Kampf eine Sichtung wie jede andere, oder etwas Eigenes?
- Spielen die Bots damit anders? Das zeigt nur ein Lauf der Arena. Die Werte von `search` sind auf das heutige Verhalten abgestimmt.
- Soll der Zettel auch die Typen der Startarmee eines Gegners zeigen, solange man nichts Neueres gesehen hat? Sie stehen so offen in den Settings wie die einer Wache, gezeigt wird heute nur die Zahl.

## Woran man es merkt

- Nach einem verlorenen Kampf weiß ein Spieler, was auf dem Feld übrig geblieben ist, auch wenn er es nicht mehr sieht.
- Eine Wache, gegen die ein Bot gekämpft hat, schätzt er nicht mehr, solange nichts Neueres bekannt ist.
