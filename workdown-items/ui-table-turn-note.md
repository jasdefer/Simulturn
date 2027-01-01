---
id: ui-table-turn-note
title: Zug und Matter stehen neben dem Block
status: done
completed: 2026-12-28
created: 2026-12-20
updated: 2026-12-28
parent: ui
depends_on:
- ui-table-sample-game
---
## Problem

Auf dem Tisch lag nur der Block mit der Karte eines Zugs ([[ui-table-sample-game]]). Wer hinsah, sah nicht, welcher Zug es ist und wie viel Matter er hat. Eine Kopfzeile dafür ist verworfen ([[ui-table]]): Die Zahlen stehen auf einem Post-it neben dem Block. Die Schachuhr ist seit dem 2026-12-21 ein eigenes Item ([[ui-table-chess-clock]]).

## Entschieden und gebaut (2026-12-28)

- Das Post-it zeigt einen einzigen Spieler, den, der am Tisch sitzt. Im Beispielspiel ist das der erste Sitz, der schon mit dem eigenen Stift gezeichnet ist. Ein Abschnitt pro Spieler für das Zuschauen ist verworfen: `/game` ist der Tisch eines Spielers und kein Replay.
- Drei Zeilen unter dem Zug: Matter (`310 → 35`), Next income (`+310`), Space (`66 +4 / 80`). Was die Befehle des Zugs ändern, steht getrennt daneben, im eigenen Stift: die Matter nach den Befehlen und der Platz, den die bestellten Einheiten dazu nehmen. Ohne Befehle fehlt beides. Was schon in Ausbildung ist, steckt in der ersten Zahl des Platzes.
- Das Einkommen ist das, was der kommende Zug mit diesen Befehlen bringt.
- Alle Zahlen kommen aus der Engine (`Costs`, `Harvest.Forecast`), gefragt mit der Sicht des Sitzes und seinen Befehlen. Mit eigenen Befehlen geht es in [[ui-orders]] genauso. Im Beispielspiel sind es die des Bots, beim Spielen mitgeschrieben. Alles auf dem Post-it kommt aus den Blättern des Spielers ([[ui-seat-view]]).
- Es ist blassgrün (`--note`), im Dark Mode dunkelgrün, das einzige farbige Papier auf dem Tisch.
- Hochgehoben ([[ui-table-closeup]]) zeigt es daneben drei Verläufe bis zum Zug, der oben liegt: die Matter zu Beginn jedes Zugs, das Einkommen und den Platz (belegt als Fläche, vorhanden als Linie darüber). Eine Linie geht immer über die ganze Breite, ihr rechter Rand ist der Zug, der oben liegt: Wie lange das Spiel noch dauert, weiß im Spiel niemand. Die Matter auf dem Zettel eines Feldes ist genauso gezeichnet.
- Es liegt links vom Block, unter 1100 px Breite über dem Zettel des Feldes, auf dem Handy unter dem Block.

## Offen

- Für wen das Post-it im Replay gilt. Das hängt an der Wahl der Perspektive, die es erst im Replay gibt.
- Das Einkommen pro Feld zeigt es nicht.

## Nicht Teil

Die Schachuhr ([[ui-table-chess-clock]]), die Spielerkarten ([[ui-table-player-cards]]), das Logbuch, eigene Befehle eingeben ([[ui-orders]]).
