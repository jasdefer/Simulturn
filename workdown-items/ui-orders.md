---
id: ui-orders
title: Auf dem Zettel eines Feldes lässt sich nichts bestellen
status: done
created: 2026-12-22
updated: 2026-12-29
completed: 2026-12-28
parent: ui
depends_on:
- ui-seat-view
- ui-table-field-slip
- ui-table-turn-note
---
## Problem

Der Zettel eines Feldes ist zum Lesen. Ausbilden und Bauen kann man nirgends.

Dafür muss kein Spiel laufen: Die Sicht eines Zugs aus dem Beispielspiel und die eingegebenen Befehle genügen, um die Engine zu fragen. Abgegeben wird erst in [[ui-first-game]].

Geschnitten am 2026-12-22 aus [[ui-first-game]].

## Was ein Zug braucht

Gezählt am 2026-12-28 in 24 Spielen zwischen Bots (`rules` gegen `rules-matter`, `search` gegen `rules`, alle Kartentypen, je 4 Seeds), etwa 6.500 Züge eines Spielers: Bestellt werden höchstens 3 Einheiten und 2 Gebäude in einem Zug, meistens eins oder nichts. Pro Typ und Feld ist es fast immer 1 und nie mehr als 2. Ein Mensch bestellt vielleicht mehr, aber die Matter begrenzt auch ihn.

Die Frage ist also selten „wie viele“, sondern „wofür“. Der Preis ist wichtiger als eine Obergrenze.

## Entschieden (2026-12-28)

Entworfen auf der Zeichenfläche „Orders on the slip“ ([[ui-concept]]). Leitsatz: Ausbilden und Bauen gehen sehr leicht und schnell.

- **Eine Leiste mit Zeichen** oben auf dem Zettel eines eigenen Feldes, eines pro Typ, mit dem Preis darunter. Ein Klick bestellt eins. Die Zeilen mit − / + und „max n“ aus der ersten Idee sind verworfen: Sie zielen auf Mengen, die kaum vorkommen, und neun davon sind höher als der ganze Zettel.
- **Jedes Gebäude steht unter der Einheit, die es ausbildet**: Dot über Plane, Triangle über Pyramid, Circle über Dome, Square über Cube, daneben die Axis. Fehlt ein Gebäude, steht es direkt unter dem grauen Zeichen. Die Leiste weicht damit als einzige Stelle von der Reihenfolge der Enums ab.
- **Bestelltes steht dort, wo es nach dem Abgeben steht**, unter „In training“ und „Under construction“, in deinem Stift und gestrichelt unterstrichen. Ein Klick auf die Zeile radiert eins weg. Diese beiden Abschnitte stehen direkt unter der Leiste, vor „Units“ und „Buildings“.
- **Was nicht geht, bleibt grau an seinem Platz.** Reicht nur die Matter nicht, bleibt der Preis stehen, grau: So sieht man, wie viel fehlt. Jeder andere Grund ist ein Wort anstelle des Preises („busy“, „no“ mit dem Zeichen des Gebäudes, „no dot“, „space“).
- **Eine Zeile unter der Leiste** nennt, worauf die Maus steht: Name, Dauer und Platz, oder den Grund in einem Satz. Auf dem Handy zeigt sie der Tipper auf ein graues Zeichen. Ihr Platz ist immer frei gehalten, damit nichts springt.
- **Hotkeys**, die so auf der Tastatur liegen wie die Zeichen in der Leiste: Q W E R bilden aus, A S D F G bauen. Shift dazu nimmt eins zurück. Die Leertaste springt zum nächsten Feld, das noch etwas bestellen kann. Die Anfangsbuchstaben gehen nicht: Dot und Dome, Circle und Cube, Plane und Pyramid beginnen gleich. Auf den Zeichen steht ihr Buchstabe klein in der Ecke, auf dem Handy nicht.
- **Solange Shift gehalten wird, nimmt der Zettel zurück** (entschieden am 2026-12-29, Zeichenfläche „Shift is the rubber“ in [[ui-concept]]): Was auf dem Feld bestellt ist, wird rot, auf der Leiste mit „−1“ statt des Preises und in den Zeilen darunter. Alles andere tritt blass zurück und bleibt an seinem Platz. Taste oder Klick nimmt eins zurück. Vorher stand Shift nirgends, und niemand hätte es gefunden. Jetzt nennt es die Zeile unter der Leiste, sobald etwas bestellt ist. Rot ist der Rotstift für alles, was wegkommt, und gehört keinem Spieler.
- **Auf der Karte erscheint Bestelltes sofort**: Einheiten im Ring, das erste Gebäude eines Feldes als Rand in Bleistift. Im Ring ist es nicht von „in Ausbildung“ zu unterscheiden, dafür sind die Teile zu klein; was sich noch ändern lässt, sagt der Zettel. Ein Gebäude auf einem schon bebauten Feld zeigt die Karte nicht, wie heute eines im Bau.
- **Alte Blätter sind nur zum Lesen.** Bestellt wird auf dem letzten. Was dort eingegeben ist, bleibt, wenn man wegblättert. Zettel und Karte zeigen auf einem alten Blatt, was in seinem Zug bestellt wurde, in denselben Zeilen, nur ohne Radieren: Man soll sehen, was passiert ist.
- **Der offene Zug steht in der Adresse** (`/game?turn=45`): Der Tisch bekommt die Blätter des Beispielspiels nur bis zu diesem Zug, und das letzte ist leer und offen, wie in einem laufenden Spiel. Ohne die Angabe liegt das ganze Spiel zum Blättern da. Vom Schreibtisch führt je ein Weg dorthin („Play a turn of a game“, „Leaf through a whole game“).
- „Same as last turn“ und „All to max“ entfallen, bei diesen Mengen sparen sie nichts.
- **Forschen kommt später**, zusammen mit den Spielerkarten ([[ui-table-player-cards]]): Ein Upgrade gehört dem Spieler und nicht dem Feld.

## Wie gebaut ist

- Die eingegebenen Befehle liegen auf dem Blatt des Zugs (`PlayerSheet.Commands`), dort, wo auch die Befehle der alten Züge stehen. Wer die Blätter hält, tauscht das letzte gegen eines mit den neuen Befehlen. Post-it, Zettel und Karte lesen schon das Blatt und folgen von selbst, Blättern verliert nichts, und abgegeben wird später genau das, was dort steht. Der `record` mit einem `union` der Nachrichten und einer Funktion `Update`, den [[ui-concept]] vorschlägt, ist dafür nicht nötig.
- Ob ein Zeichen etwas bestellt und warum nicht, sagt `CommandValidator.Validate`, gefragt mit genau einem Stück mehr. Welches Feld als nächstes noch etwas bestellen kann, sagt `Orders.Possible`. Die UI schreibt keine Regel auf.
- Zurücknehmen kann jetzt der `CommandsBuilder` (`TakeBackTraining`, `TakeBackConstruction`). Im Core kam sonst nur `GameStanding.TakesOrders` dazu: wer noch bestellen darf, an einer Stelle (Review vom 2026-12-29).
- Beim Bauen dazugekommen: Eine Taste ohne Wirkung sagt in der Zeile unter der Leiste ihren Grund. Der leere Zettel nennt die Leertaste, denn sie steht auf keinem Zeichen. Der angehobene Zettel hat die Leiste auch, dort aber ohne Tasten.
- Ein Klick mit der Maus lässt den Fokus auf dem Tisch. Sonst drückte die Leertaste den zuletzt geklickten Knopf noch einmal, statt weiterzuspringen.

## Akzeptanzkriterien

- Die UI bietet keinen Befehl an, den `CommandValidator` ablehnt. Ein Test gibt dazu Zufallsbefehle über die Funktion der UI ein.
- Die UI rechnet keine Regel selbst: Grenzen, Gründe und Preise kommen aus `Engine`.
- Jedes graue Zeichen nennt einen Grund.
- Ein Zug, der nur auf dem gewählten Feld ausbildet, ist ein Tastendruck.

## Nicht Teil

Bewegen ([[ui-movement]]), Abgeben ([[ui-first-game]]), Forschen, „To do“ und die Ansicht Orders ([[ui-orders-overview]]).
