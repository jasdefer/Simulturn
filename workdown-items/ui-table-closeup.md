---
id: ui-table-closeup
title: Ein Ding auf dem Tisch lässt sich nicht genauer ansehen
status: todo
created: 2026-12-21
parent: ui
depends_on:
- ui-table-block
---
## Idee

Die Nahansicht aus [[ui-table]] als eigenes Teil, das jeder Gegenstand benutzt: Ein Klick hebt ein Ding hoch, es ist allein und groß zu sehen, ein Klick daneben oder Esc legt es zurück. Das Angehobene trägt den größeren Schatten aus [[ui-table-material]].

Geschnitten am 2026-12-21 aus [[ui-table-logbook]], wo die Nahansicht als Teil des Logbuchs entstehen sollte. Mehrere Gegenstände brauchen sie: das Logbuch, die Spielerkarten, der Zettel unter der Schachuhr.

## Was heute ist

`style.css` hat den Schatten für Angehobenes (`lifted`). Nichts lässt sich hochheben.

## Offen

- Was mit dem Tisch darunter geschieht, solange ein Ding angehoben ist.
- Wie man mit der Tastatur hineinkommt und wieder heraus, und wo der Fokus danach steht.
- Ob das Ding beim Hochheben wächst oder ein anderer, größerer Inhalt erscheint.
- Die Nahansicht auf dem Handy, wo ohnehin nur ein Gegenstand auf einmal passt.

## Nicht Teil

Die Bewegung beim Hochheben, der Zettel eines Feldes (er liegt neben dem Block und ist keine Nahansicht), der Inhalt der einzelnen Gegenstände.
