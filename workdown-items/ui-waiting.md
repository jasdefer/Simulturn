---
id: ui-waiting
title: Beim Warten auf den Gegner ist nicht klar, dass man fertig ist
status: todo
created: 2026-12-29
updated: 2026-12-30
parent: ui
depends_on:
- ui-table-chess-clock
---
## Problem

Wer abgegeben hat und auf einen anderen Spieler wartet, kann nichts mehr bestellen. Am Tisch zeigt das nur der gedrückte Knopf der Schachuhr ([[ui-table-chess-clock]]), und dorthin sieht man dabei nicht. Es wirkt dann, als reagiere das Spiel nicht. Und wem gleich nach dem Abgeben ein Fehler auffällt, der kann ihn nicht mehr ändern, obwohl noch nichts geschehen ist.

Gegen den Regelbot kommt beides nicht vor: Er braucht wenige Millisekunden. Deshalb ist es ein eigenes Item und kommt erst mit einem Gegner, auf den man wirklich wartet.

## Idee

**Es wird klar, aber nichts wird gesperrt** (2026-12-29): Karte, Ansichten, Zettel, Nahansicht und alte Züge bleiben beim Warten wie immer. Nur Bestellen und Bewegen ruhen. Kein Dialog, nichts liegt über der Karte.

- Auf der Karte werden die eigenen Befehle von gestrichelt zu fester Tinte.
- Auf dem Zettel eines eigenen Feldes steht statt der Leiste, dass abgegeben ist und auf wen gewartet wird („Handed in, waiting for Player 2“).
- An der Uhr ist der Knopf gedrückt. Auf wen gewartet wird, steht auf dem Zettel; die Uhr zeigt es nur hochgehoben ([[ui-table-chess-clock]]).
- Wer trotzdem eine Taste zum Bestellen drückt, bekommt den Grund gesagt, wie bei jeder anderen Ablehnung.
- Der Hinweis kommt erst nach etwa 0,3 Sekunden. Sonst flackert er bei jedem Zug, auf den sofort geantwortet wird.

Dafür muss der Tisch zwei Fälle unterscheiden, die heute einer sind (aus dem Review vom 2026-12-30). `_handedIn` in `PlayerTable` heißt erst „abgegeben, die Antwort fehlt noch“ und danach „das neue Blatt liegt da, nur der Knopf ist noch gesperrt“. Im ersten Fall ruht das Bestellen, im zweiten ist es erlaubt. Heute geht beides immer, und der erste Fall dauert nur einen Augenblick. Dass abgegeben ist, weiß dann besser, wer das Spiel hält, und reicht es dem Tisch mit `RunningGame`; der Tisch behält nur die halbe Sekunde.

**Die Abgabe zurücknehmen**, solange noch jemand fehlt: ein Klick auf den eigenen, gedrückten Knopf. Er springt hoch, die Befehle liegen wieder offen auf dem Blatt.

- Es ist fair: Bis zur letzten Abgabe hat niemand etwas Neues erfahren. Mit ihr ist der Zug aufgelöst, danach geht nichts mehr zurück.
- Nur mit einem Klick, nicht mit Enter: Ein doppeltes Enter nähme die Abgabe gleich wieder zurück.
- Es ändert die Entscheidung aus [[games-coordinator]] und [[ui-concept]], dass eine Abgabe endgültig ist, und es braucht den Core: `Game` kann eine Abgabe heute nicht zurückgeben.

## Offen

- Ob der Gegner sieht, dass jemand seine Abgabe zurückgenommen hat. Hochgehoben zeigt die Uhr, wer abgegeben hat.
- Wie es im Netz ausgeht, wenn das Zurücknehmen und die letzte Abgabe gleichzeitig kommen. Wer das `Game` hält, nimmt eins nach dem anderen; der Client muss damit rechnen, dass er zu spät war.
- Ob ein Hinweis kommt, wenn der neue Zug da ist und man gerade in alten Zügen blättert.

## Nicht Teil

Ein Zeitlimit, das Spiel übers Netz.
