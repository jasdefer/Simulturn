---
id: ui-movement
title: Einheiten lassen sich nicht bewegen
status: done
created: 2026-12-22
updated: 2026-12-29
completed: 2026-12-29
parent: ui
depends_on:
- ui-orders
---
## Problem

Bestellt wird auf dem Zettel eines Feldes. Eine Bewegung hat aber zwei Felder, und sie gehört auf die Karte.

## Was ein Zug braucht

Gezählt am 2026-12-29 in 24 Spielen zwischen Bots (4.850 Bewegungen, alle Kartentypen):

- In 61 % der Züge bewegt sich nichts, mehr als drei Bewegungen sind selten.
- 90 % der Bewegungen mit Kämpfern nehmen alle Kämpfer des Feldes mit.
- Ziehen nur Dots, ist es in 88 % der Fälle genau einer.

Die ganze Armee ist deshalb ein Tastendruck oder ein Ziehen, und nur das Teilen darf länger dauern.

## Entschieden am 2026-12-29

Gezeichnet auf der Fläche „Moving: an arrow per army“ ([[ui-concept]]).

**Wer geht:** alle Triangles, Circles und Squares, die Dots bleiben. Stehen nur Dots auf dem Feld, geht einer. Ein Dot, der gerade baut, kann nicht weg. Zieht man statt am Feld an einem Zeichen im Ring des gewählten Feldes, geht nur dieser Typ, bei den Dots einer. So geht ein Dot auch neben Kämpfern los, die stehen bleiben (11 bis 15 % der Bewegungen nur mit Dots). Mit Tasten allein geht das nicht.

**Wohin:**

- Am gewählten eigenen Feld zeigen sechs kleine Spitzen zu den Nachbarn, jede mit ihrer Taste: U I oben, H K links und rechts, N M unten. Die Taste oder ein Klick auf die Spitze schickt die Armee los.
- Mit der Maus geht es auch in einem Zug und ohne das Feld vorher zu wählen: auf dem Startfeld drücken, halten, auf dem Ziel loslassen. Dabei sind die Ziele markiert. Loslassen woanders oder Esc tut nichts. Danach ist das Startfeld gewählt, damit sein Zettel zum Teilen daliegt.
- Ein Klick ohne Ziehen wählt ein Feld wie bisher, auch einen Nachbarn. Es gibt also keinen Modus.

**Umentscheiden:**

- Eine andere Richtung dreht den Pfeil, sie ist kein zweiter Befehl. Hat der Zettel Kämpfer stehen gelassen, schickt die Taste diese los, und es gibt einen zweiten Pfeil.
- Dieselbe Richtung noch einmal nimmt einen Dot mit.
- Shift ist der Radiergummi, wie beim Bestellen: Shift mit der Richtung nimmt den ganzen Pfeil zurück. Ein Klick auf den Pfeil oder auf sein × tut dasselbe.

**Teilen** auf dem Zettel: Sobald es einen Pfeil gibt, hat die Liste der Einheiten eine Spalte „stay“ und eine pro Pfeil. Ein Klick auf eine Zahl bringt eine Einheit dorthin.

**Auf der Karte:** Der Pfeil liegt über jeder Ansicht und trägt die Zahl seiner Einheiten. Wo zwei Armeen tauschen, rücken beide Pfeile nach rechts, damit sie sich nicht verdecken. Ein Typ, von dem jemand geht, ist im Ring blass. Die Zahl in der Mitte bleibt, denn bis zum Ende des Zugs stehen alle noch da; blass wird sie, wenn alle gehen.

**Leertaste:** Sie hält auch auf einem Feld, auf dem Kämpfer ohne Befehl stehen. Hat das Feld einen Pfeil, ist es dafür erledigt. Sie hält damit auch bei einer Wache, die stehen bleiben soll.

Die Richtungstasten bewegen also und wählen kein Nachbarfeld, wie es [[ui-hotkeys]] vorhatte.

## Gebaut am 2026-12-29

Alles aus „Entschieden“, in einem Pull Request. Was sich erst beim Bauen ergab:

- Kann etwas nicht gehen, fehlt dorthin die Spitze. Hat das Feld schon einen Pfeil, steht der Grund unter der Tabelle auf dem Zettel, etwa „The dots left here build“.
- Stehen zwei Pfeile da und niemand mehr, der kämpft, dreht eine neue Richtung den letzten Pfeil, auf dem Kämpfer gehen.
- Ein Pfeil lässt sich in einem seltenen Fall nicht zurücknehmen: wenn der Dot, der ankommt, anderswo eine Forschung am Leben hält, deren letzter Dot auch geht. Dann bleibt er, und der Grund steht auf dem Zettel.
- Der Pfeil ist breit, in der Farbe des Spielers gefüllt und trägt die Zahl in sich (B auf der Fläche „Moving: what the arrow looks like“). Zuerst war er eine dünne Linie auf einem weißen Rand. Der Rand stanzte Löcher in Umrisse und Ringe, und die Zahl daneben verdeckte Zeichen. Der breite Pfeil heißt immer „Befehl dieses Zugs“, eine dünne Linie „letzten Zug gegangen“; er braucht deshalb keinen Bleistift.
- Beim Ziehen rastet der Pfeil auf dem Nachbarn unter der Maus ein und zeigt schon, was herauskäme. Der Stift zeichnet ihn erst beim Loslassen.

## Offen

- Das Handy: Eine Spitze ist dort etwa 27 px breit, zu klein für einen Finger. Ein ganzes Feld hat etwa 54 px, Ziehen könnte also gehen, wenn es sich mit dem Scrollen der Seite verträgt. Gehört zum Entwurf des Tischs auf dem Handy ([[ui-table]]).

## Dabei: der Stift

Ein Pfeil wird gezeichnet und radiert wie jede Bestellung ([[ui-orders-drawn]]). `drawn-order.js` fand die Dinge vorher zum Teil über Klassen, die für das Aussehen da sind; wer eine umbenannte, schaltete die Bewegung ab, ohne einen Fehler zu sehen. Jetzt sagt jedes Ding dem Stift mit dem Attribut `data-pen`, was es ist, und ein Test vergleicht die Namen im Skript mit denen auf der Seite.

Was sich geändert hat, sagt dem Stift der Vergleich der Befehle vorher und nachher (`OrderChanges`), für Pfeile und Bestellungen gleich. Zuerst suchte das Skript die geänderten Pfeile auf der Seite. Beim Ziehen stand dort aber schon die Vorschau, und ein Dot, der dazukam, zeichnete den ganzen Pfeil neu.

In TypeScript steht das Skript weiter nicht: Es bräuchte einen zweiten Schritt im Build, und das fehlende Attribut fängt nun der Test.

## Nicht Teil

Die Prognose eines Kampfs am Ziel, Abgeben ([[ui-first-game]]), die Liste aller Tasten ([[ui-hotkeys]]).

Geschnitten am 2026-12-22 aus [[ui-first-game]].
