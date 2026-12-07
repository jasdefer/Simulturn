---
id: fight-rule
title: Die Kampfregel kippt an einzelnen Einheiten
status: done
created: 2026-11-27
updated: 2026-12-05
completed: 2026-12-05
---
## Problem

Der Ausgang eines Kampfes soll dem folgen, was sich gegenübersteht. Mit der alten Regel entschied bei gemischten Armeen oft eine einzelne Einheit zwischen „kein Verlust" und „alle tot" (4/4/4 gegen 4/4/3: der Sieger verliert nichts; 5/5/5 gegen 5/4/6: beide tot), und bei kleinen Armeen wirkte der Exponent kaum. Gekonterte Einheiten wurden nur aus der Stärke gestrichen und standen beim Sieger wieder auf, die Verluste wurden je Typ aufgerundet. Wer einen Kampf plant, ein Mensch wie ein Bot, kann sich auf das Ergebnis nicht verlassen.

Gefunden am 2026-11-27 bei der Durchsicht der Standardwerte für den ersten Bot nach Regeln ([[ai-opponents-too-weak]]).

## Absicht der Regel

- Viele Einheiten desselben Typs werden durch den Exponenten belohnt.
- Ein einzelner Typ ist schlecht gegen seinen Konter.
- Es soll also einen Anreiz geben, alles auf einen Typ zu setzen, und zugleich einen, möglichst gleichmäßig zu verteilen.

## Varianten

Die Varianten, die näher betrachtet wurden. Das Beispiel ist 10 Squares gegen 10 Triangles (Squares kontern Triangles), Exponent 1,2. Die Zahlen kamen aus einem Skript, nicht aus der Engine. Weitere verworfene Ideen und alle Tabellen stehen in der Git-Historie dieser Datei.

**A. Der Konter tötet einen Teil (0,75).** War zeitweise im Branch `feature/rule-bot` umgesetzt und ist dort durch B ersetzt.
- Vorteile: Auch der falsche Typ kostet den Gegner etwas (10 S behalten 8).
- Nachteile: Halbe Einheiten, die Regel braucht dafür eine zweite Armee-Struktur aus Kommazahlen. Für Spieler schwer abzuzählen. Der Nutzen gegenüber B ist klein.
- Untervariante: In der Konter-Phase abrunden. Ganze Zahlen, aber Stufen; ein einzelner Konter tötet nichts.

**B. Der Konter tötet 1:1.**
- Vorteile: Ganze Zahlen in der Konter-Phase, abzählbar, kein Setting, kein Kippen, eine eigene Einheit schadet nie.
- Nachteile: Der reine Konter in mindestens gleicher Zahl gewinnt ohne Verlust (10 S behalten 10) und zieht in voller Stärke weiter. Eine gekonterte Armee nimmt dem Gegner nichts ab. Eine Konter-Einheit wiegt zwei Ziele auf. Wer die Zusammensetzung des Gegners kennt, kämpft ohne Risiko.

**C. Der Konter tötet 1:1, Gekonterte zählen noch einen festen Wert.** Ohne Exponent und Upgrade, ein Setting je Einheitentyp.
- Vorteile: Mit 0,25 kein verlustfreier Sieg mehr (10 S behalten 8). Mit dem Wert 0 ist es B, lässt sich also nachrüsten. Ein mögliches Ziel für ein Upgrade.
- Nachteile: Ein Setting mehr, wieder ein Kommawert. Das Zurückschlagen wird bei großen Armeen schwächer (20 % bei 10 gegen 10, 10 % bei 100 gegen 100).
- Untervariante: Die Gekonterten zählen als eigener Stapel mit Exponent, aber nur zu einem Teil. Dann wirken sie bei jeder Größe gleich.

**D. Ein Stärkewert je Einheitentyp** (Stärke, Exponent, Stärke als Gekonterter, etwa 100, 1,2 und 25).
- Keine eigene Regel, sondern eine andere Schreibweise der Stärke; mit B oder C kombinierbar.
- Vorteile: Der Dot ist kein Sonderfall mehr. Ein Upgrade kann jeden der drei Werte ändern.
- Nachteile: Mehr Settings. Der Exponent und die Stärke eines Stapels bleiben Kommazahlen.

Für alle gilt: Der Verlust des Siegers ist wegen des Exponenten ein Bruchteil seiner Einheiten, gerundet wird also immer irgendwo. Fast gleiche gemischte Armeen löschen sich aus; das liegt an der Verlustformel, nicht am Konter.

## Entscheidung

Entschieden am 2026-12-05: **B, der Konter tötet 1:1.** An A störten die zweite Armee-Struktur aus Kommazahlen und die Kommazahlen und das Runden an sich. Statt weiter zu planen, soll das Spiel zeigen, ob der verlustfreie Sieg des reinen Konters stört; dann ist C der nächste Schritt.

Die Regel:

1. Jede Einheit tötet eine Einheit des Typs, den sie kontert, soweit der Gegner sie hat. Beide Seiten gleichzeitig, aus den Armeen gerechnet, wie sie kamen. Die Getöteten sind auch beim Sieger tot.
2. Die übrigen Einheiten messen ihre Stärke wie bisher: ein Typ zählt seine Zahl hoch Exponent, ein Dot die Dot-Stärke.
3. Der Schwächere verliert alles, der Stärkere den Anteil seiner übrigen Einheiten, der dem Verhältnis der Stärken entspricht. Gleich starke Seiten vernichten sich.
4. Kämpfe mit mehr als zwei Armeen bleiben paarweise, die Verluste einer Armee addieren sich über ihre Paarungen.

Aus 0,75 wird 1; ein Konter-Wert in den Settings hat damit keine Aufgabe mehr. Die Verlustformel und der Exponent bleiben, wie sie sind.

Gerundet wird je Paarung, auf die nächste Einheit, damit die Regel mit ganzen Einheiten auskommt. Bei zwei Armeen ergibt das dasselbe wie einmal je Armee am Ende, bei drei oder mehr weicht es höchstens um eine halbe Einheit je Gegner ab. Das ist bewusst in Kauf genommen. Gerundet wird die Summe der Verluste einer Paarung; die Einheiten, die das Runden hinzufügt, kommen von den Typen mit dem größten Rest. Immer abzurunden wurde verworfen, weil es jeden Sieger begünstigt, auch im Kampf zweier Armeen. Die Verluste einer Armee über alle Paarungen enden an der Armee selbst.

Umgesetzt am 2026-12-05: `Combat.Duel` rundet und rechnet nur noch mit ganzen Einheiten, `FractionalArmy` und `CounterStrength` sind entfernt.

## Offene Fragen

Die Fragen zu den Werten (Anreiz für die gleichmäßige Armee, Verlustformel, Exponent, gemischte Wachen) beantwortet erst ein Bot, der Armeen baut. Sie stehen in [[ai-opponents-too-weak]].

## Woran man es merkt

- Eine Einheit mehr oder weniger ändert das Ergebnis eines Kampfes nur wenig.
- Eine zusätzliche eigene Einheit macht eine Armee nie schwächer.
- Der Exponent ist auch bei kleinen Armeen im Ergebnis zu sehen.
- Die README beschreibt die Regel, die die Engine rechnet.

Ein knapper Sieger darf ohne Einheit bleiben (bewusst so seit 2026-11-29).
