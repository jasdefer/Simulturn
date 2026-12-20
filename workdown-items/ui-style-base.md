---
id: ui-style-base
title: Stil-Grundlage und Rahmen der App
status: done
created: 2026-12-15
updated: 2026-12-20
completed: 2026-12-20
parent: ui
depends_on:
- ui-scaffold
---
## Ziel

Das Erscheinungsbild steht als Code, bevor Bildschirme gebaut werden: Was ein Feld, ein Knopf oder ein Zettel ist, wird einmal gebaut und danach nur noch benutzt. Grundlage sind die Zeichenflächen „Legend“, „App“ und „Desk“ aus [[ui-concept]].

## Umfang

- Die Stile als CSS-Variablen: Papier, Tinte, Bleistift, die Stifte der Spieler, Neutral, Rotstift, Textmarker; dazu die Tafel als Dark Mode. Kein Wert steht ein zweites Mal in einer Komponente.
- Die beiden Schriften, Zahlen mit fester Breite.
- Die drei Knöpfe (Umriss, gefüllt, gestrichelt in Stiftfarbe), mindestens 44 px, mit Tastaturfokus.
- Die Zeichen der Legende als Komponenten: die vier Einheiten, die fünf Gebäude, die Marken der Ecken.
- Die Zeichenmittel der Karte: Hex-Geometrie (Position, Nachbarn, Ecken), die wacklige Linie mit festem Seed pro Feld, die drei Striche (durchgezogen, gestrichelt, Bleistift), Fläche, Schraffur, Textmarker. Die Geometrie liegt als reine Funktionen vor und ist getestet.
- Der Rahmen der App: der Tisch mit Titel und einem leeren Heft (Zeichenfläche „Desk“). Der Spielbildschirm mit seinen vier Zonen war gebaut und ist wieder entfernt: Am Bildschirm wirkte er wie das Gerüst einer gewöhnlichen App. Er entsteht neu in [[ui-table]]; bis dahin ist „New game“ ohne Ziel und ausgegraut.
- Eine Seite, die alle Zeichen und Stile zeigt, als Gegenstück zur Zeichenfläche „Legend“.

## Akzeptanzkriterien

- Die Stil-Seite zeigt jede Zeile der Legende mit denselben Bedeutungen wie die Zeichenfläche.
- Der Tisch und die Stil-Seite kommen bei 1280 px und bei 390 px Breite ohne waagrechtes Scrollen aus.
- Text hat mindestens 4,5:1 Kontrast auf Papier und auf der Tafel.
- Die Linien eines Feldes zittern nicht, wenn die Karte neu gezeichnet wird.
- Kein SVG-Filter pro Element.

## Nicht Teil

Die Ansichten der Karte mit Kanälen und Quellen, die Detailansicht, Bewegen, der Zeitstrahl mit Inhalt, die Liste der Spiele.
