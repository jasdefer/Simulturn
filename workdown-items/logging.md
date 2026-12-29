---
id: logging
title: Geht etwas schief, erfährt es niemand
status: todo
created: 2026-12-29
---
## Problem

Unser eigener Code schreibt fast nichts ins Log. Seit dem 2026-12-29 meldet der Client, wenn ein Skript des Tischs nicht geladen wird oder abbricht (`TableScripts`), das ist alles. Hängt ein Spiel oder verhält sich etwas falsch, bleibt nur, es noch einmal zu versuchen.

Gewünscht am 2026-12-29: eine saubere Strategie, mit der wir debuggen und überwachen können, und nicht jede Stelle für sich. Alles hier sind Ideen, entschieden ist noch nichts.

## Was heute ist

- Was der Client über `ILogger` schreibt, geht über den Server ans Aspire-Dashboard, zusammen mit den Logs, Metriken und Traces des Servers.
- Das gilt nur, wenn der AppHost läuft. Ohne ihn, etwa bei einem Release-Build für das Handy, sendet der Client nichts. Dann stehen seine Logs nur in der Konsole des Browsers.
- Der Weg vom Browser zum Dashboard hängt an einem Vorschau-Paket und ist nicht für den Betrieb gedacht ([[ui-scaffold]]).

## Ideen

- **Der Client sendet an unseren Server**, auch ohne Aspire. Dann sieht man auch Fehler, die auf einem Handy oder bei einem fremden Spieler auftreten.
- **Zum Debuggen ein ganzes Spiel statt vieler Zeilen.** Ein Spiel folgt aus den Settings und den Befehlen aller Spieler. Hängen die an einer Fehlermeldung, lässt es sich genau nachspielen. Das passt zu [[game-persistence]].
- **Was ein Log wert sein könnte:** unerwartete Fehler, Start und Ende eines Spiels, eine Abgabe, die abgelehnt wird (die UI sollte nie eine schicken), Züge eines Bots, die lange dauern.
- **Zum Überwachen eher Zahlen als Text:** laufende Spiele, Fehler pro Stunde, Dauer eines Zugs.
- **Der Core schreibt selbst nichts.** Er meldet weiter über Rückgabewerte und Exceptions, und wer ihn benutzt, entscheidet, was ins Log gehört.

## Offen

- Wohin die Logs ohne Aspire gehen und wie lange sie bleiben: eine Datei, ein fertiger Dienst, etwas anderes.
- Was der Client sendet: alles, nur Warnungen und Fehler, oder erst auf einen Klick („Problem melden“).
- Welche Stufe wofür steht, damit eine Warnung etwas bedeutet.
- Was von einem Spieler im Log stehen darf, sobald andere mitspielen.
- Fehler, die in einem Skript erst nach dem Aufruf passieren, etwa in einem Ton, der nicht lädt. Die sieht C# heute nicht.
- Ob das ein Item bleibt. Debuggen und Überwachen lassen sich auch getrennt bauen.

## Wann

Heute gibt es nur Beispielspiele, die man neu laden kann. Nützlich wird es mit dem ersten Spiel, das wirklich läuft ([[ui-first-game]]), nötig mit Spielern an anderen Geräten ([[games-coordinator]]).
