---
id: games-coordinator
title: Koordinator, Sitze und Sitz-Verbindung in Games
status: todo
created: 2026-12-15
parent: ui
depends_on:
- ui-scaffold
---
## Ziel

Eine Stelle, die ein Spiel führt, und eine Schnittstelle, über die ein Sitz daran teilnimmt. Die UI und die Bots kennen danach nur die Sitz-Verbindung, nie den vollen Zustand. Das Konzept steht in [[ui-concept]], Abschnitt „Spiel, Sitze, Ablage“.

## Umfang

- Ein Spiel in `Simulturn.Games`: eine ID, die Settings, die Sitze (Spieler-ID → Bot mit Name und Seed oder lokaler Spieler) und die Befehle aller Züge. Jeder Zustand folgt aus Settings und Befehlen.
- Ein Koordinator pro Spiel: sammelt die Abgaben der Sitze, löst über `Game.PlayTurn` auf, wenn alle abgegeben haben, und benachrichtigt die Sitze. Er verarbeitet die Abgaben eines Spiels nacheinander.
- Die Sitz-Verbindung: die Sicht des eigenen Sitzes holen (`PlayerGameState`, auch die eines früheren Zugs), Befehle abgeben, Benachrichtigung bei einem neuen Zug. Zuerst nur im Prozess.
- Ein Bot hängt als Client an einer Sitz-Verbindung, wie später ein Mensch.
- Ein Beobachter mit vollem Zustand für Spiele ohne Menschen und für beendete Spiele (Zuschauen, Replay).
- `Match.Play` baut auf dem Koordinator auf, damit es nur eine Spielschleife gibt. `Match` zieht dafür nach `Games`, das Lab verweist auf `Games`.
- `docs/test-strategy.md` bekommt die Schicht für `Games`, `AGENTS.md` die neue Struktur.

## Akzeptanzkriterien

- Über die Sitz-Verbindung ist nichts zu erfahren, was `FogOfWar` dem Sitz nicht gibt. Ein Test belegt das an einem Spiel mit zwei Sitzen.
- Ein Spiel zwischen zwei Bots über den Koordinator endet wie dasselbe Spiel über das bisherige `Match.Play` (gleiche Settings, gleiche Seeds). Die Arena und `replay` liefern dieselben Ergebnisse wie vorher.
- Ein Zug wird erst aufgelöst, wenn alle nicht besiegten Sitze abgegeben haben. Eine zweite Abgabe für denselben Zug wird abgelehnt.
- Ungültige Befehle kommen als gebrochene Regeln zum Sitz zurück (`TurnAttempt`), der Zug bleibt offen. Für einen Bot bleibt das ein Fehler (`InvalidBotCommandsException`).
- Eine Exception aus der Engine beendet das Spiel nicht: Der Zustand vor dem Zug und die Abgaben bleiben erhalten.
- `Games` verweist auf kein ASP.NET und kein Dateisystem.

## Nicht Teil

Der Speicher (serialisierte Form, DTOs, Reload) kommt als eigenes Item, ebenso die Sitz-Verbindung übers Netz, Lobby und Phasen.

## Offen

- Die Richtung zwischen `Games` und `Bots`. Heute verweist `Games` auf `Bots` (`Core` ← `Bots` ← `Games`), damit der Koordinator Bots aus dem Katalog erzeugen kann und `Match` nach `Games` zieht. Die Alternative ist `Core` ← `Games` ← `Bots`: Der Koordinator kennt nur Sitz-Verbindungen, ein Bot ist ein Client wie ein Mensch, und wer ein Spiel mit Bot-Sitzen anlegt oder fortsetzt, erzeugt die Bots außerhalb von `Games`; `Match` bliebe dann in `Bots`. Zu entscheiden, sobald der Koordinator geschrieben wird. Das Projekt `Simulturn.Games` ist bis dahin leer.
