---
id: rule-bot-structure
title: Wissen, Regeln und Vermutungen des Regelbots liegen durcheinander
status: todo
created: 2026-12-06
depends_on:
- ai-opponents-too-weak
---
## Problem

Die Architektur-Review von PR #29 (Regelbot) hat gezeigt, dass der Bot Wissen, Regeln der Engine und eigene Vermutungen vermischt:

- Was ein Spieler aus seiner Sicht weiß (Matter, Gebäude und Einheiten eines Felds), steht im Bot und wörtlich ein zweites Mal im `RandomBot` (`Situation.cs`, `RandomBot.cs`: `KnownUnits`, `KnownBuildings`, `RemainingMatter`).
- Der Bot rechnet Sicht und Reichweite selbst nach (`Situation.OpponentsReaching`, `Situation.WalkTurns`, `Scouting.IsPost`), statt die Engine zu fragen.
- Was eine Annahme ist (welche Mischungen ein Gegner haben kann, wie sie gewichtet werden, dass auf einem Plane-Feld Dots ernten, wie viel von einer Wache übrig ist), liegt zum Teil im Core (`Compositions`), obwohl es keine begründete Methode ist.
- „Ein Feld zum Beanspruchen“ ist dreimal verschieden definiert, „kann noch verdienen“ steht in der Armeephase (`Economy.Reserve`, `Situation.FreeFields`, `ArmyMoves.CanEarnAgain`).
- `Situation` hat keine Verantwortung, die sich in einem Satz sagen lässt.
- Kleine Grundbegriffe stehen mehrfach: die kämpfenden Typen, die Reihenfolge der Felder, keine Orders auf einem Feld, alle eigenen Gebäude.
- Die Bedrohung eines Felds addiert Sichtung und Erinnerung, entgegen der Entscheidung, Sichtungen nicht zu addieren.

## Festgelegt

Am 2026-12-06, in der Besprechung der Review (Punkte 1 bis 8). Alles wird nach der Besprechung aller Punkte in einem Durchgang umgesetzt.

- **Wissen aus der Sicht gehört in den Core** (`Assessment`): was über ein Feld bekannt ist, jeweils mit dem Zug der Sichtung, und was die Gegner im letzten Kampf behalten haben. Beide Bots benutzen es. Der `RandomBot` liest dann die Matter auch in `PlaneSites` mit Erinnerung; das ändert ihn leicht und kommt in einen eigenen Commit.
- **Ein Kampf bei Ungewissheit gehört in den Core:** Eingabe sind die eigene Armee mit Upgrades, die neutrale Armee und eine gegebene, gewichtete Verteilung der Gegner. Ausgabe ist jeder Ausgang mit seinem Gewicht, nicht eine gerundete Mittelarmee; ein Mittel ist nur ein Helfer darauf.
- **Annahmen bleiben im Bot:** wie die Verteilung entsteht (Mischungen, Gewichte, erwartete Mischung), die Dots auf Plane-Feldern, die Wache nach Verlusten. In den Core kommen nur wirklich gute Methoden; die Grenzen aus den Regeln (was mit dem Bekannten vereinbar ist) wären ein Kandidat. `Compositions` verlässt den Core.
- **Heuristiken bleiben je Bot getrennt**, auch wenn sie sich ähneln. Der `RandomBot` ist der Maßstab und darf sich durch Arbeit am Regelbot nicht mitändern.
- **Sicht und Reichweite fragt der Bot die Engine.** Die Engine gibt heraus, welche Sicht eine Distanz ergibt (`GetVisibility` benutzt das selbst), ob eine Einheit unbekannten Typs eine Distanz erreicht und wie viele Züge ein Weg dauert; beides auf `Movement.ReachableArmy` aufgebaut. `Visibility.Unknown` entfällt, die Docs von `Mapped` und `Occupied` beschreiben, was `GetVisibility` tut.
- **Zwei benannte Prädikate für Felder:** frei für einen Pionier, und überhaupt noch zu beanspruchen (auch hinter einer Wache). Ob der Bot noch verdienen kann, entscheidet die Wirtschaft. Das Finale zählt bewachte Felder mit, wenn die Armee die Wache schlägt.
- **Die erwartete Mischung ist ein eigener Typ aus Anteilen**, keine `Army`. Namen: `ExpectedMix`, `Mean` für das gewichtete Mittel, `LastSurvivors` statt `KnownOpponents`, `SightedUnits` statt `Opponents`.
- **Grundbegriffe stehen einmal:** die kämpfenden Typen im Model, `Hexagon` ist vergleichbar (nach X, dann Y), keine Orders auf einem Feld fragt man die Engine (`PossibleOrders.On`). Bot-eigene Helfer (alle eigenen Gebäude, nächstes Feld mit gewürfeltem Gleichstand) stehen einmal im Regelbot.
- **`Situation` hält nur, was der Bot besitzt und wo er steht.** Vermutungen über den Gegner bekommen eine eigene interne Klasse im Regelbot, Wirtschaftsheuristiken gehen nach `Economy`. `Situation` weiß nichts vom Scout; welchen Dot der Scout belegt, reicht der Bot weiter.
- **Sichtungen werden nicht addiert:** Für die Bedrohung eines Felds zählt das Größere aus aktueller Sicht und Erinnerung. Das ändert das Verhalten und kommt in einen eigenen Commit. Die Doku von [[opponent-estimate]] ist korrigiert.

## Noch nicht besprochen

Punkte 9 bis 15 der Review:

- `AGENTS.md` beschreibt den Regelbot unvollständig: Er behält auch den Scout und die letzten Überlebenden über Züge, `rules-scout` und `Scouting` fehlen.
- `ReserveNeed` ist kein Bedarf, sondern eine Regel für alle folgenden Bedarfe; ob ein Bedarf spart, steckt im Rückgabewert von `Purchasing`.
- Replay: `Holdings.Income` zählt doppelt zum Ledger (Differenz von `Harvested`), die CSV hat zwei Spalten `Dots` und zwei `Buildings`, `Aggregate` statt `Sum()`.
- Replay zählt Einheiten- und Gebäudetypen von Hand auf (`ReplayTable`).
- Die Liste der spielbaren Kartentypen steht dreimal (`ArenaMaps`, `RandomBotTest`, `RuleBotTest`); `MapGeneratorOptions.Open` benutzen nur noch Tests und Konsole.
- Die Bot-Tests haben eine eigene Spielschleife neben `Match.Play` (`RuleBotTest.Play`, `RandomBotTest.Play`).
- `MaxTurns` und `StallTurns` stehen in `MatchLimits` und in jedem Profil von `appsettings.json`.
- Nebenbei: Die Spieler-Id `"Estimate"` in `FightForecast` ist nicht reserviert; die Vorhersage ignoriert bekannte Upgrades des Gegners (Start-Upgrades, `FightReport.UpgradeLevels`).

## Offene Fragen

- Name der internen Klasse für die Vermutungen über den Gegner: `OpponentModel` oder `Threats`?
- `ai-opponents-too-weak` führt Forschung unter „Entschieden“, der Regelbot forscht aber nie. Bewusst verschoben?
- `rules-scout` verliert gegen `rules`. Als Variante behalten, obwohl der Scout das Wissen über gegnerische Trainingsgebäude liefert?
