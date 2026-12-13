---
id: ai-opponents-too-weak
title: AI-Gegner spielen zu schwach
status: done
created: 2026-11-14
updated: 2026-12-12
completed: 2026-12-12
depends_on:
- upgrade-concept
- engine-rules-for-clients
- bot-strength-measurement
- bot-game-diagnosis
- fight-rule
- client-possible-orders
---
## Problem

In einer UI soll man gegen Gegner spielen können, die nicht chancenlos sind. In einem früheren Test gegen die AI war sie sehr schlecht. Was genau schlecht war, ist nicht festgehalten.

Die Stärke der AI-Spieler wird bisher nur untereinander gemessen, in der Arena. Das sagt, welcher Bot die anderen schlägt, aber nicht, ob einer von ihnen einen Menschen fordert.

Dazu kommt, dass sich die Engine seit dem Bau der Spieler verändert hat und weiter verändert: Kämpfe laufen über `Combat.Fight`, die Bewegung über `Movement`, mit [[upgrade-concept]] bekommen die Kampfeinheiten Upgrades, und mit [[engine-rules-for-clients]] gibt die Engine weitere Regeln heraus. Die Spieler rechnen vieles davon noch selbst.

## Festgelegt

Am 2026-11-16:

- **Neuanfang.** Die vorhandenen Spieler, der Runner und die Arena werden entfernt und nicht umgebaut (siehe [[bot-strength-measurement]]).
- **Faire Bots.** Ein Bot bekommt nur die Sicht, die auch ein Mensch bekommt.
- **Zuerst zwei Spieler.**
- **Erst die Grundlagen, dann die Bots.** Dieses Item bleibt das Ziel. Davor stehen:

| Was fehlt | Item |
|---|---|
| Messen, ob ein Bot besser ist als ein anderer | [[bot-strength-measurement]] |
| Sehen, warum ein Bot verliert | [[bot-game-diagnosis]] |
| Fragen, was in einem Zug möglich ist | [[client-possible-orders]] |
| Fragen, was aus einem Zug folgt | entfallen (siehe Abschluss) |
| Einschätzen, was der Gegner hat | entfallen (siehe Abschluss) |
| Urteilen, wer vorne liegt | [[state-evaluation]] (siehe Abschluss) |

Nicht jeder Bot braucht alles davon. Ein einfacher Bot nach festen Regeln kann entstehen, sobald sich messen und fragen lässt, was möglich ist; er dient danach als Gegner, an dem sich jeder weitere messen muss.

## Der erste Bot nach Regeln

Stand 2026-11-27, aus dem Gespräch zum Start der Umsetzung.

Der erste Bot mit Plan ist ein einfacher Bot nach festen Regeln. Mit ihm gibt es die erste Paarung, in der beide Seiten verlieren können. Die Frage an die Arena: Schlägt saubere Wirtschaft den Zufall? An seinen Spielen wird auch nachgeprüft, was [[bot-game-diagnosis]] offen gelassen hat: die vier Ursachen aus dem ersten Lauf des Zufallsbots und ob sich für einen neuen Bot sagen lässt, woran er verliert.

### Welche Entscheidungen ein Bot trifft

Eine gesammelte Liste ist nie nachweislich vollständig. Die Entscheidungen sind deshalb aus dem Spiel abgeleitet:

- Von unten: Ein Bot gibt nur vier Arten von Orders ab (trainieren, bauen, forschen, bewegen), jede mit den Fragen was, wie viel, wo und wann. Jede Entscheidung endet in einer davon.
- Von der Mitte: Eine Entscheidung teilt ein knappes Mittel auf Verwendungen auf, die darum konkurrieren. Zwei Entscheidungen hängen zusammen, wenn sie am selben Mittel ziehen. „Wann" ist keine eigene Entscheidung, sondern die Bedingung, unter der eine Verwendung die andere schlägt.
- Von oben, als Gegenprobe: von Sieg (der Gegner hat kein Gebäude mehr) und Niederlage (selbst keines mehr) rückwärts, und an einzelnen Situationen.

| Knappes Mittel | Konkurrierende Verwendungen |
|---|---|
| Matter | Dots, Plane auf einem neuen Feld, Axis, Trainingsgebäude, Kampfeinheiten, Forschung, zurückhalten |
| Space | Dots oder Kampfeinheiten |
| Dots | abbauen, einen Bau halten, eine Forschung halten, zu einem neuen Feld laufen, nachsehen, mitkämpfen |
| Trainingsplätze | welche Einheit in welchem Gebäude, oder leer lassen |
| Standort der Gebäude | alles auf einem Feld oder verteilt |
| Standort jeder Armee | bleiben, sammeln, teilen, wohin ziehen, was angreifen, ausweichen |
| Sicht | wohin man sieht, und was man über das Ungesehene annimmt |

Daraus werden fünf Entscheidungen:

1. Wofür geht die nächste Matter? Sie fließt durch eine Kette aus Einkommen (Dots, Planes), Durchsatz (Trainingsgebäude) und Space (Axis); die Matter gehört in das Glied, das gerade bremst. Wirtschaft, Expansion, Produktion, Space und Forschung sind Verwendungen derselben Matter und keine getrennten Entscheidungen.
2. Welche Einheiten? Die Wahl fällt in zwei Stufen, erst mit dem Trainingsgebäude, dann mit der Einheit.
3. Wo stehen die Gebäude?
4. Was tut jede Armee?
5. Womit rechnet der Bot beim Gegner?

Die Gegenprobe hat Teilentscheidungen ergänzt, die in keiner ersten Liste standen:

- Suchen: Das Startfeld des Gegners steht in den Settings, jedes später gebaute Gebäude muss gefunden werden.
- Mindestgröße je Ziel: Der Schaden an Gebäuden sammelt sich nicht über Züge. Eine Armee, die die Armor des billigsten Gebäudes nicht in einem Zug bezahlt, zerstört nie etwas.
- Dranbleiben: nach dem ersten Abriss stehen bleiben und Neubauten anderswo verfolgen.
- Schluss: Wer kein Einkommen mehr hat, setzt alles ein, sonst endet das Spiel ohne Sieger.
- Vorwarnung: Einheiten sieht man nur ein Feld weit, also einen Zug vorher.
- Wiederaufbau: Er braucht einen Dot und Matter, die nicht auf dem angegriffenen Feld liegen.
- Umzug der Dots: Ein Feld läuft leer, die Dots müssen weiter.
- Nachschub: Neue Einheiten entstehen, während die Armee unterwegs ist.

Jede Entscheidung ist von einer von drei Arten: eine Rechnung (folgt aus den Settings und dem eigenen Zustand), eine Antwort auf den Gegner, oder eine Haltung (kein Richtig, nur Tempo und Risiko; ein Parameter, den die Arena misst). Die Entscheidungen 1 bis 3 sind großteils Rechnung, 4 und 5 hängen am Gegner.

### Entschieden

- **Aus den Settings gerechnet.** Die Standardwerte sind nicht durchdacht und werden sich noch stark ändern. Der Bot baut keine Zahl fest ein, sondern leitet seine Regeln aus den Settings ab. So zeigt er in der Arena auch, was ein Wert bewirkt.
- **Mit Vorlauf.** Eine Order wird für den Zug entschieden, in dem sie fertig wird, nicht für den jetzigen. Eine Axis wird bestellt, wenn der Space nach ihrer Bauzeit nicht mehr für einen Zug reicht; wie viel ein Zug verbraucht, hängt an Trainingsplätzen und Einkommen.
- **Erst rechnen, was fehlt, dann fragen, was davon geht.** Der Bedarf eines Zugs folgt aus der eigenen Lage und den Settings, in einer Reihenfolge, die zugleich die Priorität ist. Erst beim Bestellen fragt der Bot die Engine, wie viel davon erlaubt ist.
- **Dots bleiben, bis ihr Feld leer ist.** Nur ein Dot geht vorher, rechtzeitig für Weg und Bau der Plane auf dem nächsten Feld, oder ein neuer, wenn alle Abbauplätze belegt sind.
- **Gebäude zu Hause.**
- **Verteidigen als Grundhaltung.** Die Armee steht bei den eigenen Gebäuden, zieht zu einer gesehenen Bedrohung, wenn sie den Kampf gewinnt, und greift an, wenn sie klar gewinnt. Wie klar, ist eine Haltung, die die Arena misst.
- **Eine Zielmischung für Gebäude und Einheiten.** Der Bot baut den Typ, dessen Konter gegen die geschätzte Mischung des Gegners ihm am meisten fehlt, Trainingsgebäude wie Einheiten. Die Mischung schätzt er aus dem letzten Kampf, sonst aus den gesehenen Trainingsgebäuden des Gegners; ohne beides ist sie gleich verteilt.
- **Forschung, wenn sie mehr bringt als Einheiten.** Ein Upgrade lohnt, wenn es der eigenen Armee mehr Stärke gibt als dieselbe Matter in Einheiten, und nur ohne Bedrohung. Im Regelbot nicht umgesetzt (Stand 2026-12-07).
- **Sichtungen werden nicht addiert.** Die Sicht gibt Armeen keine Identität, eine Armee kann in mehreren Erinnerungen stehen. Als Größe des Gegners zählt die größte Summe, die in einem Zug gleichzeitig zu sehen war, als Bedrohung die größte Armee, die zuletzt nahe bei eigenen Gebäuden stand. Gebäude bewegen sich nicht, dort gilt die jüngste Sichtung je Feld.
- **Gewürfelt, wo alles gleich ist,** auch beim ersten Trainingsgebäude: Eine feste Wahl lässt sich bei gleichzeitigen Zügen auskontern. Der Bot würfelt mit dem Seed, mit dem er erzeugt wird.
- **Schätzungen gehören allen Clients.** Was ein Spieler aus seiner Sicht schätzt (Mischung und Größe des Gegners, Bedrohung, was lohnt), braucht eine UI genauso wie ein Bot. Es ist keine Regel und steht nicht in der Engine, aber auch nicht in einem Bot. Was ein Bot daraus macht, bleibt im Bot. Damit entsteht ein erster Teil einer Schätzung des Gegners früher als vorgesehen. Am 2026-12-06 präzisiert: In den Core kommen nur das Wissen aus der Sicht und begründete Methoden; Annahmen über das Ungesehene bleiben im Bot, bis es eine begründete Methode gibt (siehe [[rule-bot-structure]]).
- **Dots zählen im Kampf** ein Viertel, ohne Exponent (umgesetzt am 2026-11-27).
- **Mehr Matter je Feld** (umgesetzt am 2026-11-27).
- **Ziele der Armee.** Jede Gruppe hat genau ein Ziel aus allen möglichen: eigene Felder, Feindarmeen, neutrale Wachen, Gebäude des Gegners. Ein Feind kann immer ziehen, eine Wache nie; eine Gruppe muss gegen alles gewinnen, was das Feld erreichen kann. Aufteilen nur bei klarer Übermacht, sonst gebündelt. Zwei Reihenfolgen treten gegeneinander an: fest nach Art und nach Matter (umgesetzt am 2026-12-06).
- **Fight-Exponent 1,5** statt 1,2: Ein reiner Konter soll eine gleich verteilte Armee klar schlagen (30 gegen 10/10/10 behalten 6 statt 3). **Alle Trainingsgebäude kosten 150**, auch der Dome. Die Plane bleibt vorerst bei 10 Space (umgesetzt am 2026-12-05).

### Beantwortet

Stand 2026-12-12, so wie der Regelbot es umsetzt:

- Dots bleiben beim Abbau. In den Kampf gehen sie erst, wenn der Bot nie mehr verdienen kann; dann greift alles an.
- Fehlt die Matter für eine Axis oder Plane, spart der Bot für sie und bestellt in diesem Zug nichts mehr.

### Zu beobachten

Fragen an die Spiele des Bots, keine Entscheidungen davor:

- Die Werte der Kampfregel ([[fight-rule]]): Reicht „nicht konterbar" als Anreiz für eine gemischte Armee? Sind Kämpfe zu verlustreich? Reicht der Exponent 1,5? Sind gemischte Wachen zu teuer?
- Die Standardwerte der Wirtschaft: Eine Plane gibt 10 Space, ein Feld fasst 12 Abbauer, damit gleichen sich die ersten Züge jedes Spiels. Upkeep fehlt ([[upkeep]]).


## Funde

Stand 2026-11-14 an den alten Spielern. Sie werden entfernt; die Funde bleiben als Liste dessen, woran ein neuer Bot denken muss.

- Es gab sechs Spieler: `IdlePlayer`, `RandomPlayer` (mit vier Varianten), `StateMachinePlayer`, `CommanderPlayer`, `SimulatorPlayer` und `TacticianPlayer`.
- `CommanderPlayer`, `StateMachinePlayer` und `CompositionOptimizer` lasen `GameSettings.FightExponent` direkt. Sie schätzten Kämpfe ohne Upgrades ein, die eigenen wie die des Gegners.
- Nur `CommanderPlayer` und `RandomPlayer` forschten. `CommanderPlayer` nahm die erforschbaren Upgrades der Reihe nach, sobald genug Matter übrig war, ohne zu fragen, was ein Upgrade bringt.
- Die Auswertung der Settings (`GameSettingsAnalyzer`, `CompositionOptimizer`) las die Preise direkt statt über `Costs`.
- Neutrale Armeen (Wachen): Ob sich ein Angriff auf eine Wache lohnt, wog kein Spieler ab; `StateMachinePlayer` schickte Dots auch auf bewachte Expansionen.
- In einem Spiel mit mehr als zwei Spielern rechneten die Spieler nicht damit, dass ein Gegner besiegt ist und seine Armeen stehen bleiben.
- Die Spieler zogen nur auf Nachbarfelder (siehe [[movement-range]]). Eine größere Reichweite nutzten sie nicht.

## Offene Fragen

- Was heißt gut genug? Ein Maß für die Stärke gegen einen Menschen fehlt. Die Messung der Bots untereinander ist nur der Filter davor.
- Welche Arten von Bots braucht es: feste Regeln, Züge durchspielen, beides gemischt?
- Braucht ein Gegner für Menschen verschiedene Stärken oder verschiedene Spielweisen?
- Wird die AI vor oder nach der ersten spielbaren UI überarbeitet? Erst im Spiel gegen sie zeigt sich, was ihr fehlt. Andererseits macht ein Test der UI gegen chancenlose Gegner wenig Freude.

## Woran man es merkt

- Ein Mensch, der die Regeln kennt, kann gegen mindestens einen AI-Gegner verlieren.
- Die AI-Spieler fragen jede Regel bei der Engine und rechnen keine selbst.
- Die AI-Spieler berücksichtigen Upgrades, eigene und die, die sie vom Gegner kennen.
- Kein Bot hat einen einfachen Gegner, gegen den er klar verliert.

## Abschluss

Am 2026-12-12 geschlossen. Mit dem Regelbot gibt es einen Bot mit Plan, der den Zufallsbot klar schlägt (586 Siege, 5 Niederlagen, 9 Unentschieden auf 100 Karten-Seeds und beiden Sitzen). Gegen ihn muss sich jeder weitere Bot messen.

- Die Bots fragen jede Regel bei der Engine.
- Eigene Upgrades und die bekannten des Gegners gehen in jede Kampfprognose ein. Selbst forschen tut der Regelbot nicht.
- Ob ein Mensch, der die Regeln kennt, gegen ihn verlieren kann, lässt sich erst mit einer UI prüfen. Das Kriterium geht an [[ui]].
- Die Voraussetzungen, die der Regelbot nicht braucht, sind entfallen. Was aus den eigenen Zügen folgt, rechnet ein Bot, der mit der Engine simuliert; was der Gegner hat, bleibt dort eine Annahme des Bots (siehe [[search-bot]]). [[state-evaluation]] bleibt offen, ein solcher Bot braucht sie als Bewertung.
