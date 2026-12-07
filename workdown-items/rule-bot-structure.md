---
id: rule-bot-structure
title: Wissen, Regeln und Vermutungen des Regelbots liegen durcheinander
status: done
created: 2026-12-06
updated: 2026-12-07
completed: 2026-12-07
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

Am 2026-12-06 und 2026-12-07, in der Besprechung der Review. Alles wird in einem Durchgang umgesetzt.

- **Wissen aus der Sicht gehört in den Core** (`Assessment`): was über ein Feld bekannt ist, jeweils mit dem Zug der Sichtung, was die Gegner im letzten Kampf behalten haben und die bekannten Upgrades eines Gegners (Start-Upgrades aus den Settings, was ein Kampf gezeigt hat). Beide Bots benutzen es. Der `RandomBot` liest dann die Matter auch in `PlaneSites` mit Erinnerung; das ändert ihn leicht und kommt in einen eigenen Commit.
- **Ein Kampf bei Ungewissheit gehört in den Core:** Eingabe sind die eigene Armee mit Upgrades, die neutrale Armee und je Gegner, unter seiner echten Spieler-Id und mit seinen bekannten Upgrades, eine gegebene, gewichtete Verteilung seiner Armee. So kämpft wie im echten Zug jeder gegen jeden, und es braucht keine erfundene Id wie `"Estimate"`. Ausgabe ist jeder Ausgang mit seinem Gewicht, nicht eine gerundete Mittelarmee; ein Mittel ist nur ein Helfer darauf.
- **Annahmen bleiben im Bot:** wie die Verteilung entsteht (Mischungen, Gewichte, erwartete Mischung), die Dots auf Plane-Feldern, die Wache nach Verlusten. In den Core kommen nur wirklich gute Methoden; die Grenzen aus den Regeln (was mit dem Bekannten vereinbar ist) wären ein Kandidat. `Compositions` verlässt den Core.
- **Heuristiken bleiben je Bot getrennt**, auch wenn sie sich ähneln. Der `RandomBot` ist der Maßstab und darf sich durch Arbeit am Regelbot nicht mitändern.
- **Sicht und Reichweite fragt der Bot die Engine.** Die Engine gibt heraus, welche Sicht eine Distanz ergibt (`GetVisibility` benutzt das selbst), ob eine Einheit unbekannten Typs eine Distanz erreicht und wie viele Züge ein Weg dauert; beides auf `Movement.ReachableArmy` aufgebaut. `Visibility.Unknown` entfällt, die Docs von `Mapped` und `Occupied` beschreiben, was `GetVisibility` tut.
- **Zwei benannte Prädikate für Felder:** frei für einen Pionier, und überhaupt noch zu beanspruchen (auch hinter einer Wache). Ob der Bot noch verdienen kann, entscheidet die Wirtschaft. Das Finale zählt bewachte Felder mit, wenn die Armee die Wache schlägt.
- **Die erwartete Mischung ist ein eigener Typ aus Anteilen**, keine `Army`. Namen: `ExpectedMix`, `Mean` für das gewichtete Mittel, `LastSurvivors` statt `KnownOpponents`, `SightedUnits` statt `Opponents`.
- **Grundbegriffe stehen einmal:** die kämpfenden Typen im Model, `Hexagon` ist vergleichbar (nach X, dann Y), keine Orders auf einem Feld fragt man die Engine (`PossibleOrders.On`). Bot-eigene Helfer (alle eigenen Gebäude, nächstes Feld mit gewürfeltem Gleichstand) stehen einmal im Regelbot.
- **`Situation` hält nur, was der Bot besitzt und wo er steht.** Vermutungen über den Gegner bekommen eine eigene interne Klasse im Regelbot (`OpponentModel`); sie halten die Einheiten je Gegner, statt sie zu summieren. Wirtschaftsheuristiken gehen nach `Economy`. `Situation` weiß nichts vom Scout; welchen Dot der Scout belegt, reicht der Bot weiter.
- **Sichtungen werden nicht addiert:** Für die Bedrohung eines Felds zählt das Größere aus aktueller Sicht und Erinnerung. Das ändert das Verhalten und kommt in einen eigenen Commit. Die Doku von [[opponent-estimate]] ist korrigiert.

- **`AGENTS.md` beschreibt den Regelbot vollständig:** was er über Züge behält (auch Scout und letzte Überlebende) und der Scout als Variante `rules-scout`. Der Absatz wird beim Umsetzen mit den neuen Namen geschrieben.
- **Die Reserve ist kein Bedarf.** Sie steht nicht in der Liste der Bedarfe; `Economy` gibt den Betrag daneben zurück. Jeder Bedarf sagt selbst, ob er die Reserve angreifen darf und ob der Bot für ihn spart. Das Verhalten bleibt gleich.
- **Replay ohne doppelte Werte:** Das Einkommen eines Zugs kommt aus der Differenz des Ledgers, nicht aus `Holdings`. Die neuen CSV-Spalten heißen eindeutig (`TriangleCount`, …, `BuildingCount`), Summen über `Sum()`.
- **Replay zählt keine Typen von Hand auf:** Spalten und Verlaufstext kommen aus den Enums, im Verlauf mit vollem Typnamen statt Kürzel.
- **Die spielbaren Kartentypen stehen einmal**, bei den Presets des Kartengenerators; Arena und Bot-Tests lesen sie. `Open` bleibt als Preset für Tests und Konsole und ist so dokumentiert.
- **Die Bot-Tests spielen über `Match.Play`**, mit `IdleBot` als Gegner und einem Beobachter; der Helfer steht einmal für beide Bot-Tests.
- **Die Grenzen eines Spiels stehen nur in `MatchLimits`.** Ein Profil nennt sie nur, wenn es bewusst abweicht.
- **Forschung** bleibt im Regelbot nicht umgesetzt und ist in [[ai-opponents-too-weak]] so markiert.
- **`rules-scout` bleibt** als Variante.

## Umgesetzt

Am 2026-12-07 in einem Durchgang auf `feature/rule-bot` (PR #29), alle Punkte von „Festgelegt“:

- Der reine Umbau (Core: `Knowledge`, `UncertainFight`, `FogOfWar.VisibilityAt`, `Movement.MayReach`/`Turns`, vergleichbare `Hexagon`, `Army.FightingUnits`, `PossibleOrders.On`; Bot: `Situation`, `OpponentModel`, `Economy` mit `IsToClaim`/`IsFreeForAPioneer`, `Plan` statt `ReserveNeed`, `ExpectedMix`) spielt jede Partie der Arena wie vorher (`rules`, `rules-matter`, `rules-scout`, `random`, 4 Karten je Typ, 288 Partien identisch).
- Eigene Commits ändern das Verhalten: der `RandomBot` liest die Matter mit Erinnerung, die Bedrohung ist das Größere aus Sicht und Erinnerung, das Finale zählt bewachte Felder mit, deren Wache die Armee schlägt, und die Vorhersage rechnet mit den bekannten Upgrades der Gegner. Danach gewinnen die Regelbots weiter alle Partien gegen `random`; unter sich enden etwas weniger Partien unentschieden.

Offen, nicht entschieden:

- Die Grenzen aus den Regeln (welche Armeen mit dem Bekannten vereinbar sind) wären ein Kandidat für den Core; bisher gibt es dafür keine Methode.
- `UnitChoice` rechnet mit mehreren Gegnern jeden einzeln und nimmt den schlechtesten Fall und das Mittel über alle; mit zwei Spielern ist das dasselbe wie vorher, mit mehr ist es nicht gemessen.
