---
id: search-bot
title: Jede Strategie eines Bots ist von Hand geschrieben
status: todo
created: 2026-12-12
---
## Problem

Der Regelbot (siehe [[ai-opponents-too-weak]]) spielt nach Regeln, die jemand gefunden und aufgeschrieben hat. Er leitet seine Zahlen aus den Settings ab, aber was er tut, ist von Hand vorgegeben. Jede Regeländerung am Core kann diese Regeln entwerten, und eine Strategie, die niemandem eingefallen ist, spielt er nie.

Gesucht ist ein zweiter Ansatz, der Rechenpower nutzt, statt Strategien vorzugeben, wie eine Schach-Engine. Er soll eine Regeländerung möglichst von selbst berücksichtigen, höchstens mit ein paar neu angepassten Werten.

## Grundidee

Ein Bot, der seine Entscheidungen bewertet, indem er mögliche Spielverläufe mit der Engine durchspielt. Die Folgen eines Zugs rechnet die Engine selbst, sie sind also nach jeder Regeländerung richtig.

Lernen im Selbstspiel (neuronale Netze, Millionen Spiele) bietet sich hier nicht an.

## Gedanken

Stand 2026-12-12, aus einem ersten Gespräch. Exploratives Nachdenken, nichts davon ist festgelegt.

### Was der Gegner hat

- Partikel: mehrere vollständige Spielzustände, vom Start an mit den eigenen, echten Befehlen und angenommenen Zügen des Gegners simuliert. Was den eigenen Beobachtungen widerspricht, wird gestrichen oder geringer gewichtet. Bleibt zu wenig übrig, geht man ein paar Züge zurück und zweigt neu ab.
- Jeder Zustand eines Partikels hat die Engine erzeugt. Er ist also gültig, und neue Zustandsgrößen sind von selbst drin. Einen Zustand aus der eigenen Sicht zusammenzubauen ist nicht nötig.
- Der eigene Zustand und die eigenen Kampfberichte müssen im Partikel genau stimmen. Dann bleiben die eigenen Befehle dort gültig, und die Kampfberichte (Zusammensetzung, Upgrades) sind starke Indizien.
- Ein Partikel aus nur dem echten Zustand ergibt einen Bot mit voller Sicht, zum Debuggen.

### Was der Bot erwägt

- Nicht jeder mögliche Befehl, sondern Optionen: Gruppen und Absichten bei der Bewegung (angreifen, verteidigen, aufklären), Anteile der Matter bei der Wirtschaft. Umgesetzt über `Orders.Possible`.
- Eine Option gilt vielleicht über mehrere Züge. Dann muss ein Ziel mitlaufen („nächstes bekanntes Gebäude“ statt eines festen Felds).
- Das Vokabular der Optionen ist die Stelle, an der doch Wissen von Hand hineinkommt. Was es nicht ausdrücken kann, spielt der Bot nie.

### Wie er wählt

- Gleichzeitige Züge: eigene Optionen gegen Optionen des Gegners aus demselben Vokabular, jede Kombination auf mehreren Partikeln durchgespielt. Aus der Matrix entsteht eine gemischte Strategie, aus der mit dem Seed gezogen wird.
- Mögliche Verfahren: Monte Carlo Sampling, MCTS, ISMCTS, Rolling Horizon Evolutionary Algorithm, Enumeration überschaubarer Teile, Anytime-Suche.

### Wie er bewertet

- Am Ende des Horizonts ein Urteil über den Zustand (siehe [[state-evaluation]]): Matter, Planes samt dem, was dort noch abzubauen ist, auch im Bau, Gebäude, Aufträge, die Armee relativ zum Gegner über `Combat.Fight`.
- Die Gewichte werden nicht gesetzt, sondern aus aufgezeichneten Spielen bestimmt.
- Später eine Suche nach der besten Bewertung: erst, welche den Sieger am besten vorhersagt, dann, mit welcher ein Bot in der Arena am häufigsten gewinnt. Nach Regeländerungen läuft sie neu.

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
- Wer zieht in den Partikeln für den Gegner: Zufall aus dem Vokabular oder eine eigene Suche? Die Suche wäre realistischer, kostet aber die Suche hoch die Zahl der Partikel.
- Wie lange überleben Partikel, wenn sich der Gegner lange nicht zeigt?
- Reicht ein kurzer Horizont, wenn sich eine Expansion erst viel später auszahlt?
- Die Suche sieht keinen Wert in Aufklärung, denn in jedem Partikel weiß sie alles.
- Wo liegt eine Bewertung, die auf vollständigen Zuständen von Partikeln arbeitet? Weder `Analysis` noch `Assessment` passt genau.
- Lohnt es sich, solange Regeln und Upgrades noch nicht stehen?

## Woran man es merkt

- Mit mehr Budget gewinnt der Bot häufiger.
- Nach einer Regeländerung spielt er ohne Änderung am Bot weiter, höchstens mit neu angepassten Werten.
