---
id: ui-table-field-slip
title: Was auf einem Feld steht, zeigt sein Zettel
status: done
completed: 2026-12-23
created: 2026-12-20
updated: 2026-12-23
parent: ui
depends_on:
- ui-table-sample-game
---
## Problem

Die Karte zeigt von einem Feld nur das Wichtigste: eine Zahl, einen Rand. Welche Einheiten und Gebäude es genau sind, was dort ausgebildet und gebaut wird, sieht man nicht. [[ui-table]] legt dafür den Zettel eines Feldes neben den Block, sodass die Karte ganz sichtbar bleibt.

## Ziel

Ein Klick auf ein Hexagon legt seinen Zettel neben den Block, zum Lesen. Bestellt wird dort erst in [[ui-orders]].

## Akzeptanzkriterien

- Der Zettel ist nicht von sich aus offen. Ein Klick auf ein Feld legt ihn hin, ein Klick auf ein anderes Feld tauscht ihn.
- Er zeigt als schlichte Liste, was auf dem Feld steht und was dort läuft.
- Die Karte bleibt ganz sichtbar, das gewählte Feld ist auf ihr markiert.
- Bei einem alten Zug zeigt der Zettel den Stand dieses Zugs.

## Entschieden und gebaut (2026-12-23)

Entworfen an einem klickbaren Mock-up mit der Karte des Beispielspiels: https://claude.ai/artifact/9aWbbN48vpucdcyHehSDkn

- Zwei Stufen. Ein Klick auf ein Feld legt seinen Zettel neben den Block, mit dem Groben. Ein Klick auf den Zettel hebt ihn hoch und zeigt die Einzelheiten ([[ui-table-closeup]]). Karte und Zettel zusammen hochzuheben ist verworfen: In einem Zug klickt man viele Felder an, die Karte spränge jedes Mal und würde kaum größer.
- Ein anderes Feld tauscht den Zettel, ohne dass man etwas schließt. Ein zweiter Klick auf das Feld oder Esc nimmt ihn weg. Ohne Auswahl liegt dort ein leerer Zettel („Choose a field“), der Platz ist nie leer.
- Beim Wechsel wird der alte Zettel vom Tisch gewischt (0,2 Sekunden), der neue lag schon darunter. Beim Blättern wird nicht gewischt: Es bleibt der Zettel desselben Feldes.
- Das gewählte Feld ist angehoben: größer, mit Schatten und einem Umriss in Tinte. Es atmet und schwankt leicht, in zwei verschieden langen Takten, sodass sich die Bewegung nicht sichtbar wiederholt. Das ist die eine Ausnahme von der Regel in [[ui-table]], dass eine Bewegung im Spiel höchstens 0,2 Sekunden dauert. Wer im System weniger Bewegung eingestellt hat, sieht keine.
- Eine Zeile pro Typ mit Zeichen, Name und Zahl. An dieselbe Stelle kommen in [[ui-orders]] − und +.
- Was unterwegs ist, hat ein Kästchen pro Zug seiner Dauer, gefüllt für die vergangenen, und den Zug, dessen Blatt es zuerst als fertig zeigt. Das ist der Zug nach dem letzten der Dauer.
- Ein Abschnitt pro Besitzer. Von mehreren Armeen bleibt nach einem Kampf höchstens eine übrig, aber eine Armee kann neben den Gebäuden eines anderen stehen, und wer dort Dots hat, darf auch bauen.
- Die Zahl an einem Kampf nennt wie bei einer Ausbildung das Blatt, das ihn zuerst zeigt: Der Kampf zwischen Blatt 1 und 2 ist „Turn 2“.
- Unter 1100 px Breite liegt der Zettel in der linken Spalte, auf dem Handy unter dem Block.
- Die große Ansicht zeigt dazu: die Einheiten als Balken (gestrichelt, was in Ausbildung ist), jedes Gebäude als ein Zeichen, die Kämpfe auf dem Feld, den letzten zuerst (einer ist gezeichnet, die anderen sind je eine Zeile mit Zug, Sieger und Rest, und ein Klick zeichnet einen anderen; ein Zeichen pro Einheit, Verluste rot durchgestrichen, beim Sieger ein schlichtes „won“, denn der Stempel bleibt dem Spielende; hat eine Seite mehr als 20 Einheiten, steht für alle Seiten ein Stapel für 5) und den Verlauf der Matter.

## Offen

- Warum ein Kampf so ausging (Konter, Stärke, Upgrades aus `Combat.Duel`) zeigt der Zettel nicht. Das ist das Kampf-Panel, für das es noch kein Item gibt ([[ui]]).
- Ein Feld lässt sich mit der Tastatur nicht wählen, die Pfeiltasten blättern. Zu klären in [[ui-movement]], wo die sechs Nachbarn Tasten bekommen.
- Freie Plätze, der Abbau pro Zug und welches Gebäude gerade ausbildet kommen mit dem Bestellen ([[ui-orders]]).

## Nicht Teil

Eingabe ([[ui-orders]]), Fog of War und Erinnerungen ([[ui-seat-view]]), der Entwurf für das Handy (offen in [[ui-table]]).
