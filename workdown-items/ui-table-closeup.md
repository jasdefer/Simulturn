---
id: ui-table-closeup
title: Ein Ding auf dem Tisch lässt sich nicht genauer ansehen
status: done
completed: 2026-12-23
created: 2026-12-21
updated: 2026-12-23
parent: ui
depends_on:
- ui-table-block
---
## Idee

Die Nahansicht aus [[ui-table]] als eigenes Teil, das jeder Gegenstand benutzt: Ein Klick hebt ein Ding hoch, es ist allein und groß zu sehen, ein Klick daneben oder Esc legt es zurück. Das Angehobene trägt den größeren Schatten aus [[ui-table-material]].

Geschnitten am 2026-12-21 aus [[ui-table-logbook]], wo die Nahansicht als Teil des Logbuchs entstehen sollte. Mehrere Gegenstände brauchen sie: das Logbuch, die Spielerkarten, der Zettel unter der Schachuhr.

## Was vorher war

`style.css` hatte den Schatten für Angehobenes (`lifted`), hochheben ließ sich nichts.

## Entschieden und gebaut (2026-12-23)

Vorgezogen und zusammen mit [[ui-table-field-slip]] gebaut, dem ersten Ding, das man hochhebt.

- `Closeup` (`Table`) bekommt zwei Inhalte: was das Ding auf dem Tisch zeigt und was man sieht, wenn es angehoben ist. Es erscheint also ein anderer, größerer Inhalt, das Ding wächst nicht nur.
- Das große Blatt kommt vom Platz des kleinen hoch (0,22 Sekunden) und geht dorthin zurück (0,16). Sein Platz ist so lange leer. Der Tisch dahinter wird dunkel und nimmt nichts an.
- Angehoben wird mit einem Klick auf das Blatt. Eine Ecke unten rechts ist der Knopf für die Tastatur. Knöpfe, die auf dem kleinen Blatt liegen, halten ihren Klick selbst auf.
- Zurück geht es mit einem Klick daneben oder Esc. Der Fokus steht danach, wo er vorher war.
- Anheben und Zurücklegen sind zu hören, leiser und kürzer als das Umblättern. Beide Töne sind aus einer Aufnahme von Freesound geschnitten (CC0, `wwwroot/sound`). Das Hexagon hat keinen Ton, das Wegwischen eines Zettels einen sehr leisen.

## Offen

- Im angehobenen Zettel kommt man zu einem anderen Feld nur, indem man ihn erst zurücklegt.
- Die Nahansicht auf dem Handy, wo ohnehin nur ein Gegenstand auf einmal passt.

## Nicht Teil

Der Inhalt der einzelnen Gegenstände.
