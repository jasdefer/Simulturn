---
id: games-coordinator
title: Der Ablauf eines Spiels in Core mit Spiel, Sicht und Abgabe
status: in_progress
created: 2026-12-15
updated: 2026-12-16
parent: ui
depends_on:
- ui-scaffold
---
## Ziel

Eine Stelle für den Ablauf eines Spiels um die Engine herum: was ein Spiel ist, was ein Spieler davon sieht und was mit einer Abgabe geschieht. Ein Mensch, ein Bot und später ein Server rufen dieselben Funktionen. Das Konzept steht in [[ui-concept]], Abschnitt „Spiel, Sitze, Ablage“; es nennt dafür noch ein Projekt `Games` und einen Koordinator.

## Stand

2026-12-16: Der Ablauf kommt als Ordner nach `Core`, nicht in ein eigenes Projekt. Die Projekte `Simulturn.Games` und `Simulturn.Games.Test` sind entfernt, `Web.Client` verweist auf `Bots`. Der Ablauf steht in `Source/Simulturn.Core/Play/` (`GameSession`, `Session`, `SubmissionResult`) mit seinen Tests (`SessionTest`), `Match.Play` gibt die Befehle der Bots darüber ab. Die Arena spielt dieselben Spiele wie vorher (1800 Spiele `random` gegen `rules`, die Datei der Spiele ist gleich) in derselben Zeit (abwechselnd gemessen, je vier Läufe: 16,8 s vorher, 16,5 s nachher, innerhalb der Schwankung). Noch nicht committet.

## Entschieden

Der Ablauf liegt in `Core`, neben `Engine`, in einem eigenen Ordner und Namespace. Die Verweise bleiben `Core` ← `Bots` ← `Web.Client` ← `Web`.

- Ein Projekt lohnt sich, wenn etwas etwas anderes nicht kennen darf oder Abhängigkeiten mitbringt, die der Rest nicht haben soll. Der Ablauf braucht nur die Engine und bringt nichts mit. Dafür reicht ein Ordner, wie bei `Analysis` und `Assessment`.
- `Core` läuft schon im Browser und auf dem Server. Ein lokales Spiel gegen einen Bot rechnet der Browser, ein PvP-Spiel der Server, beide mit demselben Code.
- Der Ablauf kennt keinen Bot und keinen Menschen, nur Spieler, die abgeben. Die Garantie „ein Spieler erfährt nur, was `FogOfWar` ihm gibt“ gilt so einmal für alle. Weil `Bots` auf `Core` verweist, kann der Ablauf einen Bot gar nicht kennen.
- Der Ablauf besteht aus einem Wert und reinen Funktionen, er hält nichts. Wo ein Spiel liegt (im Speicher, im Speicher des Browsers, in einer Datenbank), entscheidet, wer die Funktionen ruft.
- Die Funktionen rufen niemanden. Dass die Spieler abgeben, besorgt Code außerhalb: in der Arena die Schleife `Match.Play`, in der UI der Klick auf „Submit“, später der Server im Auftrag einer App. Keine Threads, kein `async`.

Ein Projekt `Games` bekäme erst einen Grund mit dem, was Browser und Server über ein Spiel teilen und was keine Regel ist: die ID, wer auf welchem Platz sitzt (Mensch oder Bot mit Name und Seed), das gespeicherte Format, Lobby und Draft der Start-Upgrades. Das kommt mit [[game-persistence]] oder dem ersten PvP.

## Umfang

- Das Spiel als Wert (`GameSession`): die Befehle jedes aufgelösten Zugs (`Turns`, die Stelle in der Liste ist der Zug), die Abgaben des offenen Zugs (`Pending`) und der letzte aufgelöste Zug (`Current`). `Current` folgt aus den Settings und `Turns` und wird nur gehalten, damit die Arena nicht jeden Zug nachrechnet; gespeichert wird es nicht.
- Die Sicht eines Spielers (`Session.View`), der einzige Weg von einem Spiel zu einem Spieler.
- Wer noch abgeben muss (`Session.Awaited`).
- Die Abgabe (`Session.Submit`): Spieler und Befehle. Die Antwort kommt sofort: angenommen, Zug aufgelöst, Spiel vorbei oder gebrochene Regeln (auch für einen unbekannten und einen besiegten Spieler). Solange der Zug offen ist, ersetzt eine neue Abgabe die alte.
- `Match.Play` ruft diese Funktionen, damit es nur einen Ablauf gibt. `Match` bleibt in `Bots`.
- `docs/test-strategy.md` und `AGENTS.md` bekommen den neuen Ordner.

## Worauf zu achten ist

- Abgabe sofort prüfen. `Game.PlayTurn` lehnt erst ab, wenn alle abgegeben haben; für einen Menschen ist das zu spät. Die Befehle eines Spielers lassen sich allein prüfen (`CommandValidator.Validate`). Die Antwort ist ein eigenes `union`, kein `TurnAttempt`.
- Die Abgabe nennt ihren Zug nicht. Lokal und in der Arena liegt nichts zwischen Sicht und Abgabe, der Zug wäre dort ein Parameter ohne Nutzen. Übers Netz kann eine verspätete oder doppelte Nachricht im nächsten Zug landen, und die Prüfung der Befehle fängt das nicht sicher ab; die Sicherung gehört zu dem, der die Nachricht empfängt.
- Die Abgaben eines offenen Zugs gehören zum Wert. In einem PvP-Spiel liegen Stunden zwischen zwei Abgaben, und dazwischen hält niemand etwas im Speicher.
- Der Ablauf kennt kein Zuglimit, wie die Engine. Zuglimit und Stillstand (`MatchLimits`, `Match.IsStill`) sind Sache dessen, der ein Spiel ohne Menschen laufen lässt.
- Ein Bot braucht jede Sicht genau einmal und in der Reihenfolge der Züge (`IBot`), weil er sein Wissen selbst hält.
- Die Arena nicht bremsen: Doppelte Prüfung der Befehle und nachgerechnete Zustände kosten pro Zug. Die Laufzeit der Arena vorher und nachher messen.
- Namen: `Simulturn.Core.Engine.Game` gibt es schon, `Match` in `Bots`. Der Wert heißt `GameSession`, die Funktionen `Session`, der Ordner `Play`.
- `Submit` prüft jede Abgabe einzeln und löst mit `TurnResolution.Resolve` auf, damit nichts doppelt geprüft wird. `Game.PlayTurn` (alle Befehle auf einmal) bleibt für die Konsole und die Tests.

## Akzeptanzkriterien

- Über die Sicht ist nichts zu erfahren, was `FogOfWar` dem Spieler nicht gibt. Ein Test belegt das an einem Spiel mit zwei Spielern.
- Ein Spiel zwischen zwei Bots endet wie dasselbe Spiel über das bisherige `Match.Play` (gleiche Settings, gleiche Seeds). Die Arena und `replay` liefern dieselben Ergebnisse wie vorher.
- Ein Zug wird erst aufgelöst, wenn alle nicht besiegten Spieler abgegeben haben. Solange der Zug offen ist, ersetzt eine zweite Abgabe eines Spielers seine erste; mit der letzten erwarteten Abgabe ist der Zug aufgelöst und nichts daran mehr zu ändern.
- Ungültige Befehle kommen als gebrochene Regeln zurück, der Zug bleibt offen. Für einen Bot bleibt das ein Fehler (`InvalidBotCommandsException`).
- Der Ordner des Ablaufs hängt nur von `Model` und `Engine` ab, nichts in `Engine` oder `Model` hängt von ihm ab.

## Nicht Teil

- Wer ein Spiel hält: das Objekt im Speicher für die UI kommt mit [[ui-first-game]], der Beobachter mit vollem Zustand mit [[ui-watch]].
- Der Speicher (serialisierte Form, Reload) und das Nachrechnen eines Spiels aus seinen Befehlen (Replay, die Sicht eines früheren Zugs) mit [[game-persistence]].
- Abgaben übers Netz mit ihrer Sicherung gegen verspätete und doppelte Nachrichten, Lobby, Draft der Start-Upgrades.

## Offen

- Eine Exception der Engine beim Auflösen geht durch `Submit` hindurch. Das Spiel vor der Abgabe ist unveränderlich und bleibt beim Aufrufer. Ob ein Spiel einen Zustand „gestört“ bekommt, den die Spieler sehen, entscheidet sich, wenn die UI ihn anzeigen soll.
- Ob `Game.PlayTurn` weg kann, wenn die Konsole über `Session` spielt.
