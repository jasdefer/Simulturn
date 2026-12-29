---
id: search-bot
title: Jede Strategie eines Bots ist von Hand geschrieben
status: in_progress
created: 2026-12-12
updated: 2026-12-29
---
## Problem

Der Regelbot (siehe [[ai-opponents-too-weak]]) spielt nach Regeln, die jemand gefunden und aufgeschrieben hat. Er leitet seine Zahlen aus den Settings ab, aber was er tut, ist von Hand vorgegeben. Jede Regeländerung am Core kann diese Regeln entwerten, und eine Strategie, die niemandem eingefallen ist, spielt er nie.

Gesucht ist ein zweiter Ansatz, der Rechenpower nutzt, statt Strategien vorzugeben, wie eine Schach-Engine. Er soll eine Regeländerung möglichst von selbst berücksichtigen, höchstens mit ein paar neu angepassten Werten.

## Grundidee

Ein Bot, der seine Entscheidungen bewertet, indem er mögliche Spielverläufe mit der Engine durchspielt. Die Folgen eines Zugs rechnet die Engine selbst, sie sind also nach jeder Regeländerung richtig.

Lernen im Selbstspiel (neuronale Netze, Millionen Spiele) bietet sich hier nicht an.

## Ergebnis

Stand 2026-12-22. Der Bot `search` steht im Katalog (`Source/Simulturn.Bots/Catalog/Search/`), der Aufbau ist in `AGENTS.md` beschrieben.

Gemessen mit 40 Karten-Seeds je Kartentyp auf beiden Plätzen (je Zelle 80 Spiele, ein Remis zählt halb, höchstens 300 Züge). Das sind nur 8 verschiedene Karten (HomeOnly: 1), und es sind dieselben, auf denen die Werte eingestellt wurden. Die Quoten sind deshalb unsicherer, als die Zahl der Spiele vermuten lässt:

| Gegner | HomeOnly | Expansions | Guarded |
|---|---|---|---|
| `rules` | 92,5 % | 93,8 % | 90,0 % |
| `rules-matter` | 100 % | 95,6 % | 87,5 % |
| `rules-scout` | 98,1 % | 97,5 % | 96,9 % |

Zusammen 94,7 % aus 720 Spielen. Gegen `idle` gewinnt er 240 von 240, gegen `random` 48 von 48. Ein Zug kostet auf dem Desktop unter Last im Mittel rund 45 ms, höchstens rund 300 ms.

### Antworten auf die offenen Fragen

- **Trägt der Ansatz?** Ja, als „kleiner Regelbot, dessen Parameter jeden Zug per Simulation gewählt werden“, wie oben vermutet. Durchsucht werden 14 Strategien und danach die nächsten Schritte der Hauptarmee.
- **Wie viel bringt die Suche gegenüber dem Planer allein?** Der Planer ohne Suche kommt gegen die drei Regelbots auf rund 87 %, mit Suche sind es rund 95 %. Im direkten Vergleich gewinnt die Suche 89 %. Der größere Teil der Stärke steckt also im Planer und in dem, was er über den Gegner glaubt.
- **Gewinnt er mit mehr Budget häufiger?** Nein. 6 und 15 Züge voraus sind praktisch gleich gut (93,5 % und 94,5 % aus je 972 Spielen), 20 und 30 Züge schlechter (rund 88 % aus je 252). Je weiter er vorausspielt, desto mehr verlässt er sich auf einen geratenen Gegner. Dieses Merkmal des Problems ist nicht erfüllt.
- **Lässt sich ein ganzer `GameState` bauen?** Ja, und anders als bei den Partikeln reicht einer: Er wird nicht gefiltert, sondern jeden Zug an die Beobachtungen angepasst. Die Korrekturregeln, vor denen oben gewarnt wird, gibt es wirklich, `Belief` ist der längste Teil des Bots.
- **Nach einer Regeländerung:** Preise, Dauern und Kämpfe kommen aus der Engine. Ob die eingestellten Werte dann noch passen, ist nicht gemessen.

### Was man dabei gelernt hat

- Was der Bot über den Gegner glaubt, war der größte Hebel. Fast jeder Sprung kam von einem behobenen Fehler dort oder im Planer, nicht von mehr Suche.
- Ein Urteil nur am Ende des Vorausspielens ist so verrauscht, dass die Suche schlechter spielt als ihr Planer. Geholfen haben der Mittelwert über mehrere Zeitpunkte und die Regel, die Standardstrategie nur für einen klaren Vorteil zu verlassen, der in keinem Szenario ein Nachteil ist.
- Die Werte hängen aneinander: Ein behobener Zählfehler machte den Bot zuerst schwächer, weil die falsche Zahl ihn vorsichtig gehalten hatte.

### Offen

- Gegen Rusher ist er schwach. Ein Bot, der auf einem Feld bleibt und früh angreift (sein eigener Planer ohne Suche), verliert gegen ihn nur 50 bis 66 % der Spiele, je nach Karten (Karten mit variierter Größe, Vorkommen und Startgeld, 2026-12-23). In den Niederlagen fehlen früh die Kämpfer, und die Dots sterben allein. Mehrere einfache Gegenmittel haben auf neuen Karten nicht nachweisbar geholfen.
- Auf Guarded verliert er noch rund jedes zehnte Spiel. Eine einzelne klare Ursache ist nicht gefunden.
- Seit `Belief` Armeen mit `Army.ScaleToTotal` aufteilt (Pull Request #49, 2026-12-27), gewinnt er auf HomeOnly gegen `rules` nur noch 12 statt 15 von 16 Spielen. Gegen alle vier Gegner auf allen Karten sind es vorher wie nachher 130 von 136. In dem einen nachgespielten verlorenen Spiel trainiert er fast nur Kreise, und seine Armee verlässt die Basis kurz vor dem letzten Angriff. Die Tabelle oben ist von vor dieser Änderung.
- An zwei Stellen teilt er Armeen noch ungenau auf: `BalanceBooks` streicht unbezahlte Einheiten einzeln und damit immer von der häufigsten Sorte, und `Steward.BestType` rundet jede Sorte für sich, sodass die Vergleichsarmee nicht ganz die gewollte Größe hat. Wer das ändert, muss neu messen.
- Die Rechenzeit im Browser ist nicht gemessen. Mit `Horizon` 6 halbiert sie sich fast ohne Verlust.
- Alle Messungen laufen gegen Bots. Wie er gegen Menschen spielt, die sich auf ihn einstellen, ist offen.
- Seit 2026-12-29 gibt es einen stärkeren Bot, der auf demselben Planer aufbaut (siehe [[learned-bot]]). `search` bleibt unverändert im Katalog, als Maßstab für andere Bots.

## Gedanken

Stand 2026-12-13, aus zwei Gesprächen. Exploratives Nachdenken, nichts davon ist festgelegt.

### Verworfen: den Zustand des Gegners rekonstruieren

Die erste Idee waren Partikel: vollständige Spielzustände, mit den eigenen Befehlen und angenommenen Zügen des Gegners simuliert und an den Beobachtungen gefiltert. Das trägt nicht:

- Die Beobachtungen sind exakt (Zahl der Einheiten je Feld, Gebäude, Kampfberichte mit Zusammensetzung und Upgrades). Ein simuliertes Partikel trifft sie praktisch nie, gefiltert bleibt nach dem ersten Kontakt nichts übrig.
- Den Zustand an die Beobachtungen anzupassen braucht viele Korrekturregeln, die an den Spielregeln hängen.
- Gegnerbefehle zu suchen, die die Beobachtungen erklären, hat dieses Problem nicht, ist aber kombinatorisch: Beobachtungen hängen an aufsummierten Größen. Eine Armee in Zug 25 braucht die Planes aus Zug 5, eine frühe Änderung verschiebt das ganze Budget danach.
- Einen angenommenen Zustand des Gegners direkt zu bauen braucht wieder viel Logik, die an den Regeln hängt.
- Gleichzeitige Züge mit Optionen beider Seiten vervielfachen den Aufwand.

### Die eigenen Züge planen, der Gegner als wenige Annahmen

- Der Bot kennt den eigenen Zustand vollständig. Was aus den eigenen Aufträgen wird, rechnet die Engine exakt über viele Züge. Gesucht werden nur eigene Pläne, keine Kombinationen mit Zügen des Gegners. Das macht einen längeren Horizont bezahlbar (etwa 20–30 Züge), in dem sich eine Expansion auszahlt.
- Der Gegner geht über wenige Annahmen ein: seine Zusammensetzung (Konter), seine ungefähre Größe über die Zeit und wohin er ziehen kann. Kämpfe rechnet `Combat.Fight` bzw. `UncertainFight` gegen die erwarteten Zusammensetzungen.
- Größe des Gegners: Die Karten sind symmetrisch, er hat ungefähr, was man selbst bis jetzt hätte haben können. Das lässt sich aus dem Start rechnen und durch Sichtungen korrigieren.
- Bewegung des Gegners, zwei Annahmen: Er bleibt, wo er gesehen wurde (lohnt sich ein Angriff dort?), oder er kommt mit allem auf die schwächste eigene Stelle (übersteht man den Gegenangriff?). Was seit der Sichtung in Reichweite gekommen sein kann, zählt mit.
- Ein Plan wird gegen mehrere Annahmen geprüft und nach dem schlechtesten Fall gewertet, weil der Gegner im Modell nicht reagiert.
- Was der Gegner jetzt verdeckt hat, bleibt eine Annahme des Bots, wie beim Regelbot. Die Folgen der eigenen Züge rechnet die Engine.

### Wie er bewertet

- Am Ende des Horizonts ein Urteil über den Zustand (siehe [[state-evaluation]]): Matter, Gebäude, Aufträge, die Armee gegen den erwarteten Gegner über `Combat.Fight`.
- Zukünftige Einnahmen werden abgezinst (ein Faktor je Zug, in der Suche üblich): Je später, desto unsicherer. Die Matter, die auf den eigenen Feldern noch liegt, zählt als abgezinste Ernte, eine Plane im Bau damit von selbst weniger als eine fertige.
- Wissen über den Gegner bekommt einen Bonus: Standorte seiner Gebäude und die Zusammensetzung seiner Armeen. Er verfällt mit dem Alter der Sichtung, sonst sähe eine Suche über die eigenen Züge keinen Grund aufzuklären. Später vielleicht begründeter: Wissen ist so viel wert, wie es die Streuung der Kampfprognosen verkleinert.
- Von Hand bleiben wenige Werte, alle in der Arena einstellbar: der Zins, Gewicht und Verfall des Wissens, das Verhältnis von Armee zu Wirtschaft.

### Was der Bot erwägt

- Nicht jeder mögliche Befehl, sondern Optionen: Gruppen und Absichten bei der Bewegung (angreifen, verteidigen, aufklären), Zeitpunkte und Anteile in der Wirtschaft. Umgesetzt über `Orders.Possible`.
- Eine Option gilt vielleicht über mehrere Züge. Dann muss ein Ziel mitlaufen („nächstes bekanntes Gebäude“ statt eines festen Felds).
- Das Vokabular der Optionen ist die Stelle, an der doch Wissen von Hand hineinkommt. Was es nicht ausdrücken kann, spielt der Bot nie.
- Ein erster Schritt könnte nur die Wirtschaft planen (wann expandieren, wie viele Dots, welche Gebäude) und die Armeezüge des Regelbots übernehmen. Das lässt sich in der Arena direkt gegen `rules` messen.

### Durchgespielt

Stand 2026-12-13, an den Standardregeln, nichts davon gemessen außer der Rechenzeit unten.

- Funde im Code: Die Sicht enthält den eigenen `PlayerState` vollständig. `GameState.FromParts` baut einen Zustand aus Teilen und ist laut Doku für What-if-Simulationen von Bots gedacht; die Konsistenz liegt beim Aufrufer. `TurnResolution.Resolve` prüft nicht, ob das Spiel vorbei ist, das tut nur `Game.Submit`.
- Ein simulierter Zustand könnte aus dem eigenen Teil und einem passiven Gegner bestehen: seine bekannten Gebäude und Armeen aus `Knowledge`, ohne Aufträge und ohne Befehle. Das ist die Annahme „er bleibt stehen“, und Kämpfe und Zerstörungen rechnet die Engine. Offen ist, ob `StateValidator` so einen Gegner annimmt (etwa eine gesehene Armee ohne genug bekannten Space).
- „Er kommt mit allem“ braucht eine Größe. Weil die Karten symmetrisch sind, kann der Bot mit der Engine ausrechnen, was der Gegner bei reinem Armeeaufbau vom Start an höchstens hat. Sichtungen korrigieren diese Schranke: viele Dots oder eine zweite Plane heißen weniger Armee.
- Eröffnung auf HomeOnly: Ein Dot (75) erntet 10 je Zug; bei einem Zins von 0,95 je Zug ist seine Ernte etwa 200 wert. Die Bewertung kauft also von selbst Dots bis zur Kapazität des Felds. Ob danach früh angegriffen oder weiter aufgebaut wird, entscheidet fast nur das Gewicht von Armee gegen Wirtschaft.
- Budget, geschätzt: Ein simulierter Zug mit einem Spieler ohne Validierung, Sicht und Ledger kostet vielleicht 0,3 ms. Ein Plan über 25 Züge gegen 3 Annahmen kostet dann etwa 22 ms, bei 1 s je Zug sind das etwa 45 Pläne. Eine Arena mit 600 Spielen à 80 Züge braucht etwa 13 Kernstunden. Für eine Suche über einzelne Befehle reicht das nicht, nur über wenige Parameter.
- Damit ist ein Plan praktisch ein Satz von Parametern (Dots bis, Expansion ab, Zahl der Trainingsgebäude, Mischung, Angriff ab welcher Stärke), und etwas übersetzt ihn in jedem simulierten Zug in Befehle. Diese Übersetzung ist ein kleiner Regelbot. Der Ansatz wird so zu einem Regelbot, dessen Parameter jeden Zug per Simulation gewählt werden: Zeitpunkte und Mengen folgen aus Kosten, Dauer und Zins und passen sich Regeländerungen an, das Vokabular und die Übersetzung bleiben von Hand.
- Die Parametrisierung selbst lässt sich kalibrieren: verschiedene Vokabulare und Gewichte in der Arena gegeneinander spielen lassen und die besten behalten.

Wo es scheitern könnte:

- Die Übersetzung in Befehle wird so kompliziert wie die Wirtschaft des Regelbots, dann steht die Logik doppelt da.
- Das Gewicht von Armee gegen Wirtschaft dominiert, und die Suche hat wenig zu entscheiden. Zu merken daran, dass mehr Budget kaum mehr Siege bringt.
- Die Schranke „was er höchstens hat“ ist zu vorsichtig: Der Bot verteidigt zu viel und wird wirtschaftlich überholt.

Mögliche Experimente, billig zuerst:

- Messen, was ein simulierter Zug mit einem Spieler wirklich kostet. Das legt das Budget fest.
- Nur die Wirtschaft auf HomeOnly mit 3–4 Parametern per Simulation wählen, die Armeezüge vom Regelbot, in der Arena gegen `rules` mit steigendem Budget.
- Gegenprobe: dieselben Parameter fest auf ihre besten Werte. Spielt dieser Bot gleich gut, steckt der Gewinn in den Parametern, nicht in der Suche.

### Rechenzeit

Am 2026-12-12 grob gemessen mit der Arena auf 20 Kernen, einschließlich Validierung, Sicht und Ledger:

- `idle` gegen `idle`, also fast nur die Engine: etwa 1.700 Züge pro Sekunde und Kern, rund 0,6 ms pro Zug.
- `random` gegen `idle`: etwa 350 Züge pro Sekunde und Kern. Der Random-Bot kostet mehr als die Engine.

Daraus folgt:

- Die Züge im Rollout müssen viel billiger sein als ein Bot.
- Ein schneller Pfad ohne Validierung und Ledger bringt vielleicht Faktor 3–10. Das ist geschätzt, nicht profiliert.
- Eine zweite, schnelle Engine würde jede Regel doppelt halten und kommt nicht in Frage.
- Ein Budget in simulierten Zügen statt in Sekunden hält ein Spiel reproduzierbar (`replay`).

## Offene Fragen

- Trägt der Ansatz überhaupt, und welches der Suchverfahren passt?
- Die Engine braucht einen ganzen `GameState`. Lässt sich einer aus dem eigenen Teil der Sicht und einem Gegner bauen, der nur nicht stört? Enthält die Sicht den eigenen Zustand vollständig?
- Wie stark verzerrt es die Pläne, dass der Gegner im Modell nicht reagiert?
- Wie viel bringt die Suche gegenüber einem Bot, der nur die Bewertung gierig nutzt? Ist der Abstand klein, steckt die Strategie in der Bewertung, nicht in der Suche.
- Lohnt es sich, solange Regeln und Upgrades noch nicht stehen?
- Wie viel der Browser rechnet, ist gemessen ([[ui-scaffold]], 2026-12-15): Ein ganzes Spiel zwischen zwei Regelbots braucht dort gut eine Sekunde bei rund 120 Zügen, ein gespielter Zug mit beiden Bots und der Auflösung also rund 10 ms, auf dem Desktop wie auf einem Pixel 10 Pro. Eine Suche, die Züge mit dem Regelbot vorausspielt, schafft im Browser damit rund 100 vorausgespielte Züge pro Sekunde auf einem Thread. Das reicht für kaum eine Suche: Sie braucht einen Web Worker, eine billigere Art vorauszuspielen oder den Server. `/measurement` der Web-App misst es nach, wenn es einen ersten Such-Bot gibt.

## Woran man es merkt

- Mit mehr Budget gewinnt der Bot häufiger.
- Nach einer Regeländerung spielt er ohne Änderung am Bot weiter, höchstens mit neu angepassten Werten.
