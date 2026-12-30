---
id: ui-table-chess-clock
title: Man kann nicht abgeben und sieht nicht, wer es schon hat
status: in_progress
created: 2026-12-21
updated: 2026-12-30
parent: ui
depends_on:
- ui-table-block
- ui-table-sample-game
- ui-orders
- ui-movement
---
## Idee

Die Schachuhr aus [[ui-table]]: Man gibt an ihr ab und sieht seine Zeit. Hochgehoben zeigt sie auch die anderen.

Geschnitten am 2026-12-21 aus [[ui-table-turn-note]], das Post-it und Schachuhr zusammen bauen sollte. Erweitert am 2026-12-29: Abgeben gehört jetzt dazu, vorher war es Teil von [[ui-first-game]]. Ob sich die Uhr gut anfühlt, merkt man nur, wenn nach dem Drücken wirklich das nächste Blatt fällt.

## Stand

Gebaut am 2026-12-29: das laufende Spiel, das Abgeben und die analoge Uhr. Es fehlen die digitale Uhr mit der Wahl zwischen beiden, die hochgehobene Ansicht mit den Zeiten aller Spieler und das Geräusch.

Was sich beim Bauen ergab:

- Der Knopf bleibt mindestens eine halbe Sekunde unten, und genau so lange zählt kein zweites Drücken. Der Bot antwortet sofort, das Drücken sähe man sonst kaum. Bestellen kann man auf dem neuen Blatt trotzdem schon.
- Am Ende des Spiels steht „Game over“ auf dem Knopf, und die Zeit bleibt stehen. Alles andere am Spielende gehört zu [[ui-first-game]].
- Wer besiegt ist, während andere weiterspielen, lässt sie mit demselben Knopf weiterspielen: „Next turn“ statt „End turn“ (2026-12-30). „Game over“ steht erst da, wenn das Spiel vorbei ist. Heute hat keine Karte des Spiels mehr als zwei Spieler, es ist also nur im Test zu sehen.
- Shift und Enter zusammen tun nichts: Shift heißt zurücknehmen. Auf einem Knopf, den man mit Tab erreicht hat, gehört Enter diesem Knopf.
- In einem schmalen Platz liegt der Knopf unter dem Zifferblatt, in einem breiten daneben. So wird sie auf dem Handy von selbst zum Streifen.
- Vom Schreibtisch aus spielt man auf Expansions mit Seed 3 gegen `rules`. Mit Seed 0 wäre das Spiel der Bots schon nach 59 Zügen vorbei, mit Seed 3 nach 117.

## Entschieden (2026-12-29)

- **Abgeben und Uhr zusammen.** An `/game` läuft ein Spiel gegen `rules`: Man gibt ab, der Bot antwortet, das nächste Blatt fällt.
- **Platz:** unten rechts unter dem Zettel des Feldes, dort wird auch bestellt. Das Logbuch kommt dafür nach links ([[ui-table-logbook]]). Lässt sich leicht wieder verschieben.
- **Ein Klick auf den eigenen Knopf oder Enter** gibt ab, ohne Rückfrage. Für beides gilt:
  - Liegt ein altes Blatt oben, führt es zum offenen Zug zurück und gibt nichts ab.
  - Nach dem Abgeben zählt es etwa eine halbe Sekunde nicht. Der Bot antwortet sofort, ein doppeltes Enter gäbe sonst gleich den nächsten Zug leer ab.
- **Auf dem Tisch zeigt die Uhr nur dich:** eine Zeit und deinen Knopf, nichts von den Gegnern. Das ändert „ohne Zifferblätter“ und „ein Knopf pro Spieler“ aus [[ui-table]]. Ohne Limit zählt die Zeit hoch, mit einem herunter.
- **Alles ist von oben gesehen, auch der Knopf**: eine Fläche, die man drückt, nicht von der Seite.
- **Ein Geräusch** beim Drücken, dumpf und kurz. Die Aufnahme wird noch gesucht: höchstens etwa 0,2 Sekunden, CC0, am besten mit Drücken und Loslassen. Das Loslassen gehört zum neuen Zug, wenn der Knopf hochspringt.
- Die Uhr gehört zum Spiel und nicht zum Blatt: Beim Zurückblättern zeigt sie weiter den Stand von jetzt. Bei einem fertigen Spiel liegt keine da.

## Aussehen

Gezeichnet auf der Zeichenfläche „Clock“ ([[ui-concept]], Mock-ups). Dort ist die analoge 202 Pixel hoch, die digitale 146; bei einem Bildschirm von 1376 × 774 bleiben dem Zettel des Feldes 508 oder 564.

- Ein flaches Gehäuse, darin übereinander: oben die Zeit, darunter der Knopf, so breit wie das Gehäuse. Breit statt rund, weil er dann leicht zu treffen ist und wenig Höhe kostet: Die Höhe teilt sich die Uhr mit dem Zettel des Feldes. Die analoge braucht mehr davon als die digitale. Gedrückt ist er eingesunken: ohne Schatten nach außen, dafür mit einem nach innen, und dunkler.
- Der Knopf ist aus Holz und nicht in deiner Stiftfarbe: Blau gefiel nicht (2026-12-29), und es gibt nur einen Knopf, der ist immer deiner. Gewählt ist A, helles Holz mit eingebranntem Wort; daneben gezeichnet waren einer aus dem Holz des Gehäuses und einer mit einer dünnen Linie in deinem Stift. Die digitale Uhr hat eine helle Taste aus Kunststoff.
- Der Zustand steht auch als Wort auf dem Knopf („End turn“, „Done“; „Go to turn 45“, solange ein altes Blatt oben liegt): Von oben ist „gedrückt“ allein nicht deutlich genug.
- Hochgehoben zeigt die Uhr alle Spieler, je eine Zeile: ob er abgegeben hat, seine Zeit in diesem Zug und im ganzen Spiel. Ein besiegter ist durchgestrichen.
- Ohne Limit ist die Zeit auf dem Tisch die des offenen Zugs und beginnt mit jedem Zug neu.
- Zwei verschiedene Uhren, eine analoge und eine digitale. Beide zeigen dasselbe und haben den Knopf an derselben Stelle, nur das Gehäuse und die Anzeige sind anders. Der Spieler wählt eine, der Browser merkt sie sich.
- Auf dem Handy klebt sie am unteren Rand, unter dem Daumen, dort als flacher Streifen mit der Zeit neben dem Knopf.

## Offen

- Wo man zwischen den beiden Uhren wählt. Vorschlag: Man hebt die Uhr hoch wie jedes Ding auf dem Tisch, dort liegen beide nebeneinander.
- Was mit der Zeit geschieht, wenn man das Spiel verlässt oder neu lädt ([[game-persistence]]). Heute beginnt das Spiel dann neu.

## Idee für später: Spiele mit Zeit

Aus dem Gespräch vom 2026-12-29, nichts davon ist entschieden.

- Ein Limit pro Zug: Es muss für den längsten Zug reichen und ist für die meisten zu lang.
- Ein Budget für das ganze Spiel, wie beim Schach: Wer am Anfang schnell ist, hat später mehr Zeit. Es passt wohl besser, weil die Züge verschieden viel zu tun geben. Dann hat jeder Spieler seine eigene Restzeit.
- Bei null könnte abgegeben werden, was auf dem Blatt steht. Das ist immer gültig (`Entered.Try`). Offen ist, was mit dem nächsten Zug geschieht, wenn ein Budget leer ist.
- Die Uhr muss davon nichts wissen: Sie bekommt eine Zeit gereicht und zeigt sie.

## Nicht Teil

Der Hinweis beim Warten und das Zurücknehmen einer Abgabe ([[ui-waiting]]), der Einstieg vom Schreibtisch, das offene Spielende und der Zettel bei einem Fehler ([[ui-first-game]]), der Zettel unter der Uhr ([[ui-orders-overview]]), der Stempel am Spielende ([[ui-watch]]), ein Zeitlimit.
