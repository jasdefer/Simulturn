---
id: fight-rule
title: Die Kampfregel kippt an einzelnen Einheiten
status: in_progress
created: 2026-11-27
updated: 2026-11-30
---
## Problem

Der Ausgang eines Kampfes soll dem folgen, was sich gegenübersteht. Heute entscheidet bei gemischten Armeen oft eine einzelne Einheit zwischen „kein Verlust" und „alle tot", und bei kleinen Armeen wirkt der Exponent kaum. Wer einen Kampf plant, ein Mensch wie ein Bot, kann sich auf das Ergebnis nicht verlassen.

Gefunden am 2026-11-27 bei der Durchsicht der Standardwerte für den ersten Bot nach Regeln ([[ai-opponents-too-weak]]).

## Absicht der Regel

Festgehalten am 2026-11-27:

- Viele Einheiten desselben Typs werden durch den Exponenten belohnt.
- Ein einzelner Typ ist schlecht gegen seinen Konter.
- Es soll also einen Anreiz geben, alles auf einen Typ zu setzen, und zugleich einen, möglichst gleichmäßig zu verteilen.

## Funde

Stand 2026-11-27. T, S, C sind Triangle, Square, Circle, gemischte Armeen stehen als T/S/C.

- **Die Regel heute.** Von jedem Typ werden die Einheiten gestrichen, die der Gegner kontert. Der Rest zählt hoch Exponent (1,2), ein Dot ein Viertel. Der Verlierer verliert alles, der Sieger den Anteil „Stärke des Verlierers durch Stärke des Siegers", je Typ aufgerundet.
- **Der Rest entscheidet über die ganze Armee.** Die Stärke wird nach dem Streichen gerechnet. Bei 4/4/4 gegen 4/4/3 bleibt 1 gegen 0, und der Sieger verliert nichts. Bei 5/5/5 gegen 5/4/6 bleibt 1 gegen 1, und beide sind tot. Gestrichene Einheiten richten keinen Schaden an und stehen beim Sieger wieder auf.
- **Das Aufrunden frisst den Exponenten.** Bei 10 gegen 5 Triangles wären es 4,35 Verluste, daraus werden 5, genau wie ohne Exponent. Bis etwa 10 Einheiten wirkt der Exponent kaum.
- **Siege ohne Überlebende.** Durch das Aufrunden kann der Sieger alles verlieren (6 T gegen eine Wache aus 2/2/2).
- **Der Konter zählt doppelt.** Eine konternde Einheit streicht eine gegnerische und kämpft selbst mit voller Stärke. 5 S sind ein Gleichstand gegen 10 T, und 10 S + 1 C schlagen 10 T + 10 S.
- **Die Belohnung für einen Typ ist bei 1,2 fast unsichtbar.** Eine reine Armee aus 12 schlägt 4/4/4 und behält 1 Einheit.

## Erwogen

Stand 2026-11-27, nichts davon ist entschieden oder umgesetzt. Alle Zahlen kommen aus einem Skript, das die Regeln nachbaut, nicht aus der Engine; das Skript ist nicht aufbewahrt. Die Kämpfe der Tabellen sind deshalb an der Engine nachzuprüfen. „A 6/10" heißt: A gewinnt, 6 von 10 überleben.

- **Neu runden:** Der Verlust der ganzen Armee wird auf die nächste Einheit gerundet statt je Typ aufgerundet. Unabhängig von allem anderen. Behebt die meisten Siege ohne Überlebende, nicht das Kippen. Bei sehr knappen Kämpfen bleibt ein Sieger ohne Überlebende möglich.
- **Bonus:** Ein Stapel zählt mehr, je mehr seiner Einheiten ein Konter-Ziel finden. Verworfen: Eine eigene Einheit mehr kann die eigene Armee schwächen (10 T + 1 C verlieren gegen 10 T).
- **Konter-Faktor:** Eine gekonterte Einheit wird nicht gestrichen, sondern zählt noch einen Teil. Der Wert 1 ist die heutige Regel. Kein Kippen mehr, der Konter wird weicher, ein Wert mehr in den Settings.
- **Stärke vor und nach dem Streichen mischen:** Als Mischung der Stärken fast dasselbe wie der Konter-Faktor. Als Mischung nur der Verluste (Sieger wie heute) bleibt das Kippen zur Hälfte.
- **Der Konter tötet wirklich:** Erst tötet jede Einheit eine gegnerische des Typs, den sie kontert, gleichzeitig und aus den Anfangszahlen gerechnet. Dann kämpft der Rest nach der heutigen Formel, ohne weiteren Konter. Fast die heutige Regel, nur stehen die gestrichenen Einheiten des Siegers nicht wieder auf. Kein Kippen mehr, kein neuer Wert, im Kopf rechenbar, aber gemischte Kämpfe werden sehr verlustreich und der Konter zählt weiter doppelt. Mit einem Preis für die konternde Seite enden gemischte Kämpfe fast immer mit zwei toten Armeen.
- **Der Konter tötet nur einen Teil:** Wie „Der Konter tötet wirklich", aber eine Einheit tötet weniger als ein ganzes Ziel; die überlebenden Ziele kämpfen in der zweiten Phase mit. Mit dem vollen Konter verlieren 100 T gegen 100 S alles, ohne Schaden anzurichten; mit 0,75 behalten die Squares etwa 81, und 4/4/4 behält gegen 4/4/3 etwa 2 von 12 (von Hand gerechnet). In reinen Konter-Kämpfen ergibt das dasselbe wie der Konter-Faktor, in gemischten sterben die gekonterten Einheiten wirklich. Als Startwert war 0,75 im Gespräch.
- **Kampf in Runden:** Nicht durchgerechnet, deutlich mehr Regel.

Alle Spalten mit Exponent 1,2, alle außer „heute" neu gerundet:

| Kampf (A gegen B) | heute | Konter-Faktor 0,75 | Konter-Faktor 0,5 | Konter tötet, ohne Preis | Konter tötet, Preis 0,5 |
|---|---|---|---|---|---|
| 10 T gegen 5 T | A 5/10 | A 6/10 | A 6/10 | A 6/10 | A 6/10 |
| 10 T gegen 3 S | A 6/10 | A 7/10 | A 7/10 | A 4/10 | A 6/10 |
| 10 T gegen 5 S | beide tot | A 2/10 | A 4/10 | beide tot | A 3/10 |
| 10 T gegen 6 S | B 2/6 | B 1/6 | A 2/10 | B 2/6 | A 1/10 |
| 10 T gegen 8 S | B 6/8 | B 5/8 | B 2/8 | B 6/8 | B 2/8 |
| 10 T gegen 10 S | B 10/10 | B 8/10 | B 6/10 | B 10/10 | B 5/10 |
| 4/4/4 gegen 4/4/3 | A 12/12 | A 4/12 | A 2/12 | A 1/12 | beide tot |
| 4/4/4 gegen 3/3/3 | A 12/12 | A 8/12 | A 5/12 | A 3/12 | beide tot |
| 4/4/4 gegen 2/2/2 | A 12/12 | A 10/12 | A 9/12 | A 6/12 | A 3/12 |
| 5/5/5 gegen 4/4/5 | A 15/15 | A 7/15 | A 4/15 | A 2/15 | beide tot |
| 5/5/5 gegen 5/4/6 | beide tot | B 0/15 | B 0/15 | beide tot | beide tot |
| 5/5/5 gegen 5/4/7 | B 7/16 | B 4/16 | B 2/16 | B 1/16 | beide tot |
| 12 T gegen 4/4/4 | A 1/12 | A 2/12 | A 2/12 | A 1/12 | A 1/12 |
| 6/6/0 gegen 4/4/4 | B 0/12 | A 0/12 | A 1/12 | B 1/12 | B 2/12 |
| 10 T + 10 S gegen 10 S + 1 C | B 1/11 | A 2/20 | A 5/20 | B 1/11 | A 5/20 |
| 10 T + 1 C gegen 10 T | beide tot | A 0/11 | A 0/11 | beide tot | A 1/11 |
| 6 T gegen Wache 2/2/2 | A 0/6 | A 1/6 | A 1/6 | A 1/6 | A 0/6 |

Sechs Aufteilungen von 12 Einheiten gegeneinander, mit „Konter tötet, ohne Preis" und Exponent 1,5. Die Zahl sind die Überlebenden des Siegers: „+" heißt, die Zeile gewinnt, „−" die Spalte, 0 beide tot.

| Zeile gegen Spalte | 12/0/0 | 0/12/0 | 0/0/12 | 6/6/0 | 8/2/2 | 4/4/4 |
|---|---|---|---|---|---|---|
| 12/0/0 | 0 | −12 | +12 | −6 | +2 | +2 |
| 0/12/0 | +12 | 0 | −12 | +8 | +8 | +2 |
| 0/0/12 | −12 | +12 | 0 | 0 | −7 | +2 |
| 6/6/0 | +6 | −8 | 0 | 0 | +5 | −1 |
| 8/2/2 | −2 | −8 | +7 | −5 | 0 | +1 |
| 4/4/4 | −2 | −2 | −2 | +1 | −1 | 0 |

Gemessen an der Absicht: Ein Typ ist eine Wette (alles oder nichts gegen einen anderen reinen Typ), gleichmäßig ist die Versicherung (verliert nie hoch, gewinnt nie hoch, lässt sich nicht gezielt kontern). Die Härte des Konters steuert das Risiko der Wette, der Exponent ihre Belohnung: Eine reine Armee behält gegen eine gleichmäßige bei Exponent 1,2 eine von 12 Einheiten, bei 1,5 zwei von 12 und fünf von 24.

## Entscheidungen

Entschieden am 2026-11-29 und in diesem Branch umgesetzt. Die Werte sind Startwerte; ob sie ein gutes Spiel ergeben, zeigt erst die Arena.

- **Der Konter tötet nur einen Teil.** Jede Einheit tötet 0,75 Einheiten des Typs, den sie kontert, soweit der Gegner sie hat. Die Getöteten sind auch beim Sieger tot. Der Wert steht in den Settings. Gewollt ist: Eine reine Armee schlägt eine gleichmäßige derselben Größe knapp und verliert gegen deutlich weniger Konter-Einheiten. Die gleichmäßige Armee ist die Wahl, wenn man die Zusammensetzung des Gegners nicht kennt. Mit 0,75 statt 1 kostet auch der falsche Typ den Gegner etwas.
- **Warum kein Bonus für den Konter.** Ein Bonus im Exponenten lässt eine eigene Einheit die eigene Armee schwächen. Ein Bonus außerhalb des Exponenten verliert mit der Größe der Armeen an Gewicht. Das Abziehen ist von der Größe unabhängig, und eine eigene Einheit schadet nie.
- **Einmal je Armee runden,** auf die nächste Einheit, nach dem Addieren über alle Kämpfe eines Feldes. Ein knapper Sieger darf ohne Einheit bleiben. Ein einzelner Dot tötet in einer großen Armee nichts mehr; vorher kostete er eine Einheit je Typ.
- **Die Regel für zwei Armeen ist mit ihren Zwischenwerten abfragbar,** damit eine UI oder eine Analyse einen Kampf erklären kann. Der Kampfbericht bleibt, wie er war: Was die Konter getötet haben, lässt sich aus ihm nachrechnen.
- **Kämpfe mit mehr als zwei Spielern** bleiben paarweise, jede Paarung aus den Armeen, wie sie kamen.

Die Verlustformel (Verlust nach dem Verhältnis der Stärken) und der Exponent sind unverändert.

Abweichung von der Tabelle oben: Die Spalten dort rechnen den Konter voll oder als Faktor auf die Stärke. Mit der umgesetzten Regel behält 4/4/4 gegen 4/4/3 2 von 12, 12 T gegen 4/4/4 2 von 12, und 10 S gegen 10 T behalten 8.

## Wieder offen: Bruchteile und Stärkewerte

Stand 2026-11-30. Die umgesetzte Regel (Konter tötet 0,75) steht im Branch und im offenen PR, ist aber nicht mehr die Wunschlösung. Nichts aus diesem Abschnitt ist entschieden oder umgesetzt. Die Zahlen kommen aus einem Skript, das die Varianten nachbaut, nicht aus der Engine; das Skript ist nicht aufbewahrt.

### Was an der umgesetzten Regel stört

- **Halbe Einheiten.** Bei 0,75 tötet die Konter-Phase Bruchteile (10 Squares töten 7,5 Triangles). Die Regel rechnet deshalb bis zum Runden mit einem zweiten Armee-Typ aus Kommazahlen (`FractionalArmy`), der dieselbe Struktur wie `Army` noch einmal aufbaut.
- **Schwer zu erklären.** „Jede Einheit tötet drei Viertel eines Ziels" kann ein Spieler nicht abzählen.
- **Die Regel für zwei Armeen ist öffentlich** (`Combat.Duel`, `DuelReport`), aber außer `Combat.Fight` und den Tests ruft sie niemand auf. Der Kommazahl-Typ ist nur deshalb öffentlich. Eine UI gibt es noch nicht; ob ein Spieler die Aufschlüsselung nach Konter braucht, ist offen.
- **Der Nutzen von 0,75 ist klein.** Der Verlierer verliert in jedem Fall alles. Dem perfekten Konter bleiben bei 10 gegen 10 dann 8 statt 10 Einheiten.

### Wo gerundet werden kann

- Einmal je Armee am Ende (umgesetzt): kein Verlust an Genauigkeit.
- Nach jeder Paarung: bei zwei Armeen dasselbe, bei drei oder mehr höchstens eine halbe Einheit Fehler je Gegner. Die Rechnung der Paarung selbst braucht trotzdem Bruchteile.
- Schon in der Konter-Phase, mit 0,75 abgerundet: Ein einzelner Konter tötet nichts, bei 2 Einheiten wirkt er mit 0,5, erst ab 4 mit 0,75, und es gibt Stufen (die fünfte Einheit bringt nichts). Das alte Kippen kommt nicht zurück, aber der Konter wirkt bei kleinen Armeen anders als bei großen, und kleine Armeen sind im frühen Spiel der Normalfall.

### Erwogen: Konter töten 1:1

Jede Einheit tötet genau ein Ziel, das sie kontert, ohne Setting. Die Konter-Phase ist reines Abziehen in ganzen Zahlen, der zweite Armee-Typ entfällt. Preis: Der perfekte Konter in mindestens gleicher Zahl gewinnt ohne Verlust (10 Squares gegen 10 Triangles behalten 10). Das war der Grund für 0,75 und stört weiter.

### Erwogen: Konter töten 1:1, Gekonterte zählen noch etwas

Gekonterte Einheiten sterben auf jeden Fall, auch beim Sieger, tragen aber noch einen festen Wert zur Stärke ihrer Seite bei, ohne Exponent und ohne Upgrade. Der Wert wäre ein eigenes Setting je Einheitentyp, nicht an die Dot-Stärke gekoppelt, und später ein mögliches Ziel für ein Upgrade (das Gegenstück zum Exponenten: Der Exponent erhöht die Wette auf einen Typ, dieser Wert versichert sie). Mit dem Wert 0 ist es die harte Regel.

Mit Exponent 1,2, Verluste einmal je Armee auf die nächste Einheit gerundet. Die Zahl sind die Überlebenden des Siegers:

| Kampf | Wert 0 | Wert 0,25 | Wert 0,5 |
|---|---|---|---|
| 10 T gegen 10 S | S 10/10 | S 8/10 | S 7/10 |
| 100 T gegen 100 S | S 100/100 | S 90/100 | S 80/100 |
| 10 T gegen 6 S | S 2/6 | S 1/6 | S 0/6 |
| 12 T gegen 4/4/4 | T 1/12 | T 1/12 | T 1/12 |
| 12 T gegen 6 S | beide tot | T 1/12 | T 2/12 |
| 12 T gegen 7 S | S 2/7 | S 1/7 | T 0/12 |
| 12 T gegen 8 S | S 5/8 | S 3/8 | S 2/8 |
| 4/4/4 gegen 4/4/3 | 1/12 | 0/12 | 0/12 |
| 8/8/8 gegen 4/4/4 | 12/24 | 10/24 | 9/24 |
| 10 T + 10 S gegen 10 S + 1 C | die 11 gewinnen, 1/11 | die 20 gewinnen, 0/20 | die 20 gewinnen, 1/20 |

- Das gewollte Bild hält bei 0,25: 12 reine schlagen 4/4/4 knapp und verlieren gegen 7 oder 8 Konter. Bei 0,5 reichen 7 Konter nicht mehr.
- Eine zusätzliche eigene Einheit hat in 800 000 zufälligen Kämpfen (Werte 0,25 bis 1) nie dem Gegner geholfen.
- „11 Einheiten schlagen 20" ist mit 0,25 weg.
- Das Zurückschlagen wird bei großen Armeen schwächer (20 % bei 10 gegen 10, 10 % bei 100 gegen 100), weil Gekonterte einzeln zählen und Überlebende mit Exponent. Der Konter selbst bleibt bei jeder Größe gleich hart. Eine Variante, die das vermeidet: Die Gekonterten zählen als eigener Stapel mit Exponent, aber nur zu einem Teil.
- Fast gleiche gemischte Armeen löschen sich aus, der Sieger bleibt oft ohne Einheit. Das liegt nicht an dem Wert, sondern daran, dass sich gemischte Armeen 1:1 auskontern. Gemischte Kämpfe sind etwas verlustreicher als reine (bei doppelter Übermacht behält 8/8/8 gegen 4/4/4 10 von 24, 24 T gegen 12 T behalten 14). Der Hebel dafür wäre die Verlustformel.

### Erwogen: ein Stärkewert je Einheitentyp

Heute stecken drei Dinge in einer Formel, und nur eines ist ein Setting: wie viel eine Einheit eines Typs zählt (fest 1 für Kampfeinheiten, nur beim Dot ein Setting), wie stark ein großer Stapel belohnt wird (Exponent, beim Dot ignoriert) und wie viel eine gekonterte Einheit zählt (nichts). Der Dot ist deshalb ein Sonderfall.

Die Idee: Jeder Typ hat eine Stärke, einen Exponenten und eine Stärke als Gekonterter, zum Beispiel 100, 1,2 und 25 für die Kampfeinheiten und 25 und 1,0 für den Dot. Ein Stapel zählt Stärke mal Anzahl hoch Exponent. Mit diesen Werten ergibt sich dasselbe wie heute.

- Die Stärke wäre eine echte ganze Zahl in Punkten, keine verkleidete Dezimalzahl: Es zählt nur das Verhältnis beider Seiten.
- Der Dot wäre kein Sonderfall mehr.
- Ein Upgrade könnte die Stärke, den Exponenten oder die Stärke als Gekonterter eines Typs ändern.
- Der Exponent bliebe eine Dezimalzahl in Hundertsteln, und die Stärke eines Stapels bliebe eine Kommazahl. Ganzzahlig würde das nur mit einem anderen Stapel-Bonus (etwa ein fester Aufschlag je weiterer Einheit im Stapel); der wächst aber mit der Größe immer weiter, während beim Exponenten nur das Verhältnis der Armeen zählt.

### Fragen dazu

- Soll die Regel für zwei Armeen öffentlich bleiben, oder reicht `Combat.Fight` mit ganzen Einheiten, bis eine UI die Aufschlüsselung braucht?
- Ist ein Stärkewert je Typ das, was gemeint war, oder etwas Grundlegenderes?
- Stört der Exponent selbst (nicht im Kopf rechenbar) oder nur die Schreibweise in Hundertsteln?
- Welcher Wert für Gekonterte, und zählen sie einzeln oder als Stapel mit Exponent?
- Ist akzeptabel, dass sich fast gleiche gemischte Armeen auslöschen?
- Kämpfe mit drei oder mehr Armeen: Jede Paarung rechnet mit den Armeen, wie sie kamen. Eine Einheit wirkt also in jeder Paarung voll, und zwei verbündete Armeen legen ihre Einheiten nicht zusammen (12 Squares in einer Armee schlagen 20 Triangles, zweimal 6 nicht). Beides galt schon vorher. Gewollt?
- Geht der offene PR mit der 0,75-Regel so nach `develop`, oder erst mit der Regel, die am Ende gewählt wird?

## Offene Fragen

Die Fragen zu den Werten (Anreiz für die gleichmäßige Armee, Verlustformel, Exponent, Konter-Stärke, gemischte Wachen) beantwortet erst ein Bot, der Armeen baut. Sie stehen seit dem 2026-11-29 in [[ai-opponents-too-weak]].

## Woran man es merkt

- Eine Einheit mehr oder weniger ändert das Ergebnis eines Kampfes nur wenig.
- Eine zusätzliche eigene Einheit macht eine Armee nie schwächer.
- Der Exponent ist auch bei kleinen Armeen im Ergebnis zu sehen.
- Die README beschreibt die Regel, die die Engine rechnet.

„Wer gewinnt, hat Überlebende" stand hier und ist am 2026-11-29 bewusst aufgegeben: Ein knapper Sieger darf ohne Einheit bleiben.
