---
id: games-coordinator
title: Koordinator, Sitze und Sitz-Verbindung in Games
status: in_progress
created: 2026-12-15
updated: 2026-12-15
parent: ui
depends_on:
- ui-scaffold
---
## Ziel

Eine Stelle, die ein Spiel führt, und eine Schnittstelle, über die ein Sitz daran teilnimmt. Die UI und die Bots kennen danach nur die Sitz-Verbindung, nie den vollen Zustand. Das Konzept steht in [[ui-concept]], Abschnitt „Spiel, Sitze, Ablage“.

## Stand

2026-12-15: Branch `feature/games-coordinator` angelegt, noch kein Code. Die Richtung der Verweise ist entschieden, der Aufbau der Bibliothek ist ein Vorschlag, die Frage „wer treibt das Spiel“ ist offen. Nächster Schritt: die offene Frage klären, dann die Typen der vier Schichten mit Namen und Signaturen entwerfen, noch ohne Code.

## Entschieden

Die Verweise laufen `Core` ← `Games` ← `Bots` ← `Web.Client` ← `Web`, nicht wie im Gerüst `Core` ← `Bots` ← `Games`.

- Der Koordinator braucht nichts aus `Bots`: nur `Game.PlayTurn`, `FogOfWar`, `Standing` und `CommandValidator`. Ein Bot-Sitz im Spiel ist Name und Seed, also Daten.
- Ein Bot ist ein Client des Spiels wie die UI. `Web.Client` verweist auf `Games`, nicht umgekehrt; für Bots gilt dieselbe Beziehung. Der Compiler erzwingt so, dass der Koordinator keinen Bot kennt.
- Nur drei Stücke brauchen beide Seiten: der Adapter „Bot an einer Sitz-Verbindung“, `Match.Play` und das Erzeugen der Bots für die Sitze eines Spiels. Sie liegen in `Bots`.
- `Match`, `MatchResult`, `MatchLimits` und ihre Tests bleiben in `Bots`, das Lab ändert keinen Verweis.
- `Games` bleibt klein. Phasen, Ablage und DTOs kommen dort später noch hinzu.

Der Preis:

- `Bots` hat zwei Teile: die Bots selbst (brauchen nur `Core`) und das Spielen-Lassen von Bots (braucht `Games`). Wird das unhandlich, wandern die drei Stücke in ein eigenes Projekt.
- Ein gespeichertes Spiel mit Bot-Sitzen setzt jemand oberhalb von `Games` fort: `Games` rechnet die Zustände nach, der Aufrufer erzeugt die Bots aus dem Katalog und gibt ihnen alle alten Sichten.

## Umfang

- Ein Spiel in `Simulturn.Games`: eine ID, die Settings, die Sitze (Spieler-ID → Bot mit Name und Seed oder lokaler Spieler) und die Befehle aller Züge. Jeder Zustand folgt aus Settings und Befehlen.
- Ein Koordinator pro Spiel: sammelt die Abgaben der Sitze, löst über `Game.PlayTurn` auf, wenn alle abgegeben haben, und benachrichtigt die Sitze. Er verarbeitet die Abgaben eines Spiels nacheinander.
- Die Sitz-Verbindung: die Sicht des eigenen Sitzes holen (`PlayerGameState`, auch die eines früheren Zugs), Befehle abgeben, Benachrichtigung bei einem neuen Zug. Zuerst nur im Prozess.
- Ein Bot hängt als Client an einer Sitz-Verbindung, wie später ein Mensch. Der Adapter liegt in `Bots`.
- Ein Beobachter mit vollem Zustand für Spiele ohne Menschen und für beendete Spiele (Zuschauen, Replay).
- `Match.Play` baut auf dem Koordinator auf, damit es nur eine Spielschleife gibt. `Match` bleibt in `Bots`.
- Die Projektverweise drehen: `Games` verweist nur auf `Core`, `Bots` auf `Games`.
- `docs/test-strategy.md` bekommt die Schicht für `Games`, `AGENTS.md` die neue Struktur und die neue Richtung der Verweise. [[ui-concept]] nennt noch die alte Richtung.

## Vorschlag: Aufbau der Bibliothek

Vier Schichten, von innen nach außen:

1. Das Spiel als Wert: ID, Settings, Sitze, Befehle aller Züge. Unveränderlich, es wird nur angehängt. Das ist später, was gespeichert wird.
2. Die Regeln einer Zugrunde als reine Funktionen: wer noch abgeben muss, ob eine Abgabe angenommen wird, wann aufgelöst wird. Im Stil der Engine.
3. Der Koordinator: hält das laufende Spiel und die offenen Abgaben und ruft die Funktionen. Die einzige veränderliche Stelle.
4. Die Türen: die Sitz-Verbindung, an eine Spieler-ID gebunden (der Client kann keine andere wählen), und getrennt davon der Beobachter mit vollem Zustand.

## Worauf zu achten ist

- Abgabe sofort prüfen. `Game.PlayTurn` lehnt erst ab, wenn alle abgegeben haben; für einen Menschen ist das zu spät. Die Befehle eines Spielers lassen sich allein prüfen (`CommandValidator.Validate`), also kann die Abgabe gleich antworten: angenommen, gebrochene Regeln, schon abgegeben, falscher Zug, besiegt, Spiel vorbei. Das wäre ein eigenes `union`, kein `TurnAttempt`.
- Die Abgabe nennt ihren Zug. Sonst landet eine verspätete oder doppelte Abgabe übers Netz im nächsten Zug.
- Die Sitz-Verbindung klein halten: Jedes Mitglied muss später als Nachricht übers Netz gehen können.
- Der Koordinator kennt kein Zuglimit, wie die Engine. Zuglimit und Stillstand (`MatchLimits`, `Match.IsStill`) sind Sache dessen, der ein Spiel ohne Menschen laufen lässt. [[ui-watch]] soll enden wie `replay` im Lab, also gehört die Endregel in eine reine Funktion, die die Arena und die UI beide fragen.
- Ein Bot braucht jede Sicht genau einmal und in der Reihenfolge der Züge (`IBot`), weil er sein Wissen selbst hält. Der Adapter sorgt dafür, auch beim Fortsetzen.
- Die Arena nicht bremsen: Doppelte Prüfung der Befehle und aufgehobene Zustände kosten pro Zug. Die Laufzeit der Arena vorher und nachher messen.
- Namen: `Simulturn.Core.Engine.Game` gibt es schon, dazu den Namespace `Simulturn.Games`. Ein Typ `Game` in `Games` wäre die dritte Bedeutung.
- Eine Exception der Engine beim Auflösen: Der Zustand vor dem Zug und die Abgaben bleiben. Zu klären ist, was das Spiel danach ist (ein Zustand „gestört“, den die Sitze sehen und den man exportieren kann).

## Akzeptanzkriterien

- Über die Sitz-Verbindung ist nichts zu erfahren, was `FogOfWar` dem Sitz nicht gibt. Ein Test belegt das an einem Spiel mit zwei Sitzen.
- Ein Spiel zwischen zwei Bots über den Koordinator endet wie dasselbe Spiel über das bisherige `Match.Play` (gleiche Settings, gleiche Seeds). Die Arena und `replay` liefern dieselben Ergebnisse wie vorher.
- Ein Zug wird erst aufgelöst, wenn alle nicht besiegten Sitze abgegeben haben. Eine zweite Abgabe für denselben Zug wird abgelehnt.
- Ungültige Befehle kommen als gebrochene Regeln zum Sitz zurück, der Zug bleibt offen. Für einen Bot bleibt das ein Fehler (`InvalidBotCommandsException`).
- Eine Exception aus der Engine beendet das Spiel nicht: Der Zustand vor dem Zug und die Abgaben bleiben erhalten.
- `Games` verweist auf kein ASP.NET, kein Dateisystem und nicht auf `Bots`.

## Nicht Teil

Der Speicher (serialisierte Form, DTOs, Reload) kommt als eigenes Item, ebenso die Sitz-Verbindung übers Netz, Lobby und Phasen.

## Offen

Wer treibt das Spiel? Die Frage war im Gespräch noch nicht verständlich erklärt, deshalb hier ausführlich.

Der Koordinator löst einen Zug auf, sobald die letzte Abgabe da ist. Danach muss jeder Sitz erfahren, dass ein neuer Zug begonnen hat, und wieder abgeben. Es gibt zwei Arten, das zu bauen:

- Der Koordinator ruft die Sitze. Nach dem Auflösen meldet er jedem Sitz „neuer Zug“, und ein Bot antwortet in dieser Meldung sofort mit seiner Abgabe. Die letzte Abgabe löst wieder auf, das meldet wieder, der Bot gibt wieder ab: Ein Aufruf steckt im anderen, bei 1000 Zügen 1000 tief. Im Browser gibt es nur einen Thread, die UI stünde, bis das Spiel vorbei ist.
- Der Koordinator ruft niemanden zum Spielen (Vorschlag). Er nimmt Abgaben an, löst auf und sagt, dass es einen neuen Zug gibt, mehr nicht. Dass die Sitze abgeben, besorgt Code außerhalb, hier „Treiber“ genannt. In der Arena ist der Treiber eine Schleife: jeden Bot nach seinen Befehlen fragen, abgeben, bis das Spiel vorbei ist; das ist das heutige `Match.Play`. In der UI ist der Treiber der Klick des Menschen auf „Submit“ und ein Stück Code, das den Bot rechnen lässt, ohne die UI anzuhalten, und das man pausieren kann.

Dazu gehört: Der Koordinator selbst hat keine Threads und kein `async`. Die Arena spielt tausende Spiele parallel und braucht die schlichte, schnelle Form; `async` kommt nur an den Rändern vor (Bot in der UI, später das Netz).
