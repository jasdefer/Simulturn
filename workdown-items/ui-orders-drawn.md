---
id: ui-orders-drawn
title: Eine Bestellung ist einfach da, man sieht und hört nicht, was sie ändert
status: todo
created: 2026-12-29
parent: ui
depends_on:
- ui-orders
---
## Problem

Ein Klick auf ein Zeichen ändert vier Stellen auf einmal, weit über den Tisch verteilt: Die Leiste rechnet neu, auf dem Zettel erscheint eine Zeile und schiebt alles darunter weg, auf der Karte kommt ein Zeichen in den Ring, und auf dem Post-it ändern sich Matter und Platz. Alles springt im selben Moment. Beim ersten Mal sieht man deshalb nicht, was der Klick bewirkt hat (aufgefallen am 2026-12-29).

Zu hören ist auch nichts, obwohl Blättern und Anheben schon Töne haben.

Alles hier ist ein Vorschlag, entschieden ist noch nichts. Ein bewegtes Muster mit Ton zum Ausprobieren: https://claude.ai/artifact/VMVApvqW7au2cBRsuhhRif

## Vorschlag: Bestellen ist Zeichnen, Zurücknehmen ist Radieren

Auf dem Papier würde man eine Bestellung hinzeichnen. Das gibt Bewegung und Ton zugleich:

- **Bestellen.** Der Stift zeichnet die Form der Einheit Strich für Strich, auf dem Zettel und im selben Moment im Ring auf der Karte. Die Zeile macht dafür weich Platz, statt zu springen. Danach ändert sich die Zahl auf dem Post-it. So wandert der Blick vom Zeichen zur Zeile und weiter zu dem, was es kostet.
- **Zurücknehmen.** Dieselbe Zeile wird wegradiert, dann schließt sich die Lücke.
- **Jede Einheit klingt anders, weil sie anders gezeichnet wird**: ein Dot ist ein Tupfer, ein Triangle drei kurze Striche, ein Circle ein langer runder, ein Square vier Striche. Ein Gebäude ist langsamer und kräftiger, wie am Lineal gezogen. Radieren klingt für alle gleich.

Grenzen dafür:

- Kurz: zusammen etwa eine halbe Sekunde, und nichts wartet darauf. Eine zweite Taste mitten in der Bewegung bestellt sofort.
- Wer im System weniger Bewegung eingestellt hat, bekommt das Ergebnis ohne Bewegung, wie beim Blättern.
- Leiser als das Blättern, denn es kommt öfter vor.

## Aufnahmen

Gesucht am 2026-12-29 auf Freesound, wo auch die bisherigen Töne her sind. Alle sind CC0, die Lizenz ist auf der Seite jeder Aufnahme geprüft. Das Muster nimmt die erste jeder Zeile, die übrigen sind Ersatz, wenn der Klang nicht gefällt.

| Wofür | Aufnahme |
|---|---|
| ein einzelner Strich | [Drawing a Single Hard Line](https://freesound.org/people/JelloApocalypse/sounds/802603/), [pencil_strokes](https://freesound.org/people/sirrealist2/sounds/278159/) |
| Radieren | [Pencil Eraser](https://freesound.org/people/esperri/sounds/119143/), [erasing with eraser on paper](https://freesound.org/people/123jorre456/sounds/46627/), [Pencil_erasing](https://freesound.org/people/tmkappelt/sounds/85701/) |

## Offen

- Ob das Zeichnen gefällt und ob das Tempo stimmt. Das zeigt das Muster.
- Bleistift, Kugelschreiber oder Filzstift: Die eigenen Sachen sind blau, das klingt eher nach Kugelschreiber.
- Ob auch das Post-it und die Karte einen Ton haben. Vorschlag: nein, ein Klick ist ein Ton.
- Töne abstellen und leiser stellen. Es gibt noch keine Einstellungen ([[ui-table-sample-game]]); mit mehr Tönen wird das dringender.
- Eine zurückgenommene Einheit mitten in der Reihe: Die Zeilen darunter rücken nach, und wer schnell klickt, trifft die falsche.
