---
id: ui
title: Neue UI
status: in_progress
created: 2026-10-14
updated: 2027-01-01
depends_on:
- upgrade-concept
- engine-rules-for-clients
---
Die Blazor-UI aus dem Tag `archive/add-web-ui` (ehemaliger Branch) wird verworfen und neu gebaut. Dieses Item sammelt die UI-Arbeit. Zuerst wird das Konzept erarbeitet ([[ui-concept]]); die Umsetzungs-Items entstehen bei dessen Bearbeitung.

Mit der ersten UI wird geprüft, ob ein Mensch, der die Regeln kennt, gegen den Regelbot verlieren kann. Das ist das letzte Kriterium aus [[ai-opponents-too-weak]], das sich ohne UI nicht prüfen ließ.

## Umsetzung

Stand 2026-12-15. Ein Item ist ein Pull Request und endet mit etwas, das man sieht oder das ein Test belegt. Geschnitten wird nach spielbaren Scheiben, nicht nach Schichten.

Angelegt, in dieser Reihenfolge:

1. [[ui-scaffold]]: die Projekte mit Aspire und WebAssembly, eine Karte im Browser, die Messung. Erledigt am 2026-12-15 (Pull Request #32).
2. [[games-coordinator]]: Ein Zug wird durch Abgaben gespielt, `Game` im Core hält das Spiel; `Match.Play` baut darauf auf. Einen Koordinator gibt es nicht, Sitze und Sitz-Verbindung entstehen in [[ui-first-game]]. Erledigt am 2026-12-20 (Pull Request #35).
3. [[ui-style-base]]: Stile, Zeichen der Legende, Zeichenmittel der Karte, der Rahmen der App. Erledigt am 2026-12-20 (Pull Request #36). Der Rahmen ist der Tisch, nicht mehr der Umschlag; Zahlen stehen in Shantell Sans. Der Spielbildschirm und das leere Heft sind nicht Teil davon, beides entwirft [[ui-table]].
4. [[ui-table]]: den Tisch als Oberfläche des Spiels entwerfen, statt der vier Zonen des Spielbildschirms. Angelegt am 2026-12-20, nachdem der gebaute Spielbildschirm nicht nach einem Heft aussah. Der Bau folgt in Items, die der Entwurf schneidet.
5. Die Gegenstände des Tischs, einer nach dem anderen (siehe unten). Erledigt am 2026-12-21: [[ui-table-material]] (Holz, Papier, Schatten), [[ui-map-overview]] (die Karte eines Zustands), [[ui-table-block]] (der Block auf dem Tisch).
6. [[ui-first-game]]: ein ganzes Spiel gegen den Regelbot.
7. [[ui-watch]]: ein Spiel zwischen zwei Bots, das läuft, während man zusieht.

### Erst die Gegenstände, dann das Spiel

Stand 2026-12-22. Bis dahin sollte nach spielbaren Scheiben geschnitten werden: erst zuschauen ([[ui-watch]]), dann ein ganzes Spiel ([[ui-first-game]]), danach jedes schlichte Teil durch das aus den Mock-ups ersetzen. Das ist geändert. [[ui-watch]] hätte ein laufendes Spiel gebraucht, bevor die Karte genug zeigt, um ihm zu folgen, und [[ui-first-game]] war größer als alles davor zusammen.

Jetzt entstehen zuerst alle Gegenstände des Tischs, jeder in einem kleinen Item. Ein Spiel läuft dabei nicht: Auf dem Tisch liegt ein fertig gespieltes Spiel zwischen zwei Bots als Platzhalter ([[ui-table-sample-game]]). Es liefert für jeden Zug den vollen Zustand, die Sicht jedes Sitzes und den Report, also echte Daten für jeden Gegenstand. Auch Bestellen geht so: Die Sicht eines Zugs und die eingegebenen Befehle genügen, um die Engine zu fragen. Erst Abgeben braucht ein Spiel.

Zwei Dinge gelten dabei:

- Ein Gegenstand weiß nichts vom Spiel und bekommt seinen Inhalt gereicht, wie der Block und die Karte. Gefüllt wird er aus den Blättern des Spielers am Tisch, nie aus dem vollen Zustand (geändert am 2026-12-28 mit [[ui-seat-view]]): Im PvP hat ein Client nichts anderes. Zuschauen und Replay füllen dieselben Gegenstände später aus dem vollen Zustand; für Karte und Zettel gibt es das mit `KnownField.Of(state, hexagon)` schon. Nur die Schachuhr und das Bestellen gibt es allein im Spiel.
- Ob ein Zettel gut aussieht, zeigt der Platzhalter. Ob sich ein Zug gut eingibt, merkt man erst beim Spielen. [[ui-first-game]] kann deshalb vorgezogen werden, sobald Bestellen und Bewegen stehen.

Die Kette. Der erste Schritt trägt alle anderen, danach ist die Reihenfolge frei, soweit `depends_on` nichts anderes sagt:

1. [[ui-table-sample-game]]: das Beispielspiel auf dem Tisch, die Ecken des Blocks blättern.
2. [[ui-table-field-slip]]: der Zettel eines Feldes, zum Lesen. Zusammen damit gebaut am 2026-12-23: die Nahansicht (5.), an der sich der Zettel hochheben lässt.
3. [[ui-table-turn-note]]: das Post-it mit Zug, Matter, Einkommen und Platz. Erledigt am 2026-12-28.
4. [[ui-table-player-cards]]: die Spielerkarten.
5. [[ui-table-closeup]]: die Nahansicht.
6. [[ui-table-logbook]]: das Logbuch, eine Zeile pro Zug. Erledigt am 2027-01-01.
7. [[ui-table-chess-clock]]: die Schachuhr und das Abgeben, mit einem laufenden Spiel gegen den Regelbot (erweitert am 2026-12-29). Beides ist seit dem 2026-12-29 da, mit der analogen Uhr; es fehlen die digitale, die hochgehobene Ansicht und das Geräusch.
8. [[ui-map-views]]: der Ring und die Matter unter den Einheiten auf der Karte, dazu die Ansicht Matter an Klebezetteln. Erledigt am 2026-12-28, die Ansicht Units entfällt.
9. [[ui-seat-view]]: die Sicht eines Sitzes, Fog of War und Erinnerungen. Vorgezogen und erledigt am 2026-12-28, zusammen mit dem Post-it (3.), damit Spielerkarten und Logbuch gleich darauf entstehen.
10. [[ui-map-unseen]]: die Schraffur zeigt auf jedem Feld, wie viel man von ihm sieht, auch auf leeren und nie gesehenen. Erledigt am 2026-12-30.
11. [[ui-orders]]: bestellen auf dem Zettel, mit einer Leiste aus Zeichen und mit Tasten. Vorgezogen und erledigt am 2026-12-28; Forschen kommt mit den Spielerkarten (4.).
12. [[ui-movement]]: bewegen, mit sechs Tasten, mit den Spitzen am Feld oder durch Ziehen. Erledigt am 2026-12-29.
13. [[ui-orders-overview]]: die Ansicht Orders und der Zettel unter der Schachuhr.
14. [[ui-hotkeys]]: Tasten für alles, was noch keine hat, und eine Seite zum Ändern. Vorschlag vom 2026-12-29. Die sechs Richtungen gehören dem Bewegen (12.).
15. [[ui-orders-drawn]]: eine Bestellung wird gezeichnet und wegradiert, zu sehen und zu hören. Erledigt am 2026-12-29.
16. [[ui-waiting]]: der Hinweis beim Warten und das Zurücknehmen einer Abgabe. Angelegt am 2026-12-29, erst nötig mit einem Gegner, auf den man wartet.
17. [[ui-bot-worker]]: Bots rechnen im Hintergrund, in einem Web Worker. Angelegt am 2026-12-30.
18. [[ui-field-harvest]]: auf dem Zettel eines Feldes steht, wie viele Dots ernten und wie viele es höchstens können. Erledigt am 2026-12-30.
19. [[ui-table-rule-sheet]]: ein Regelblatt mit den Settings des Spiels. Angelegt am 2026-12-30.
20. [[ui-map-fight-mark]]: ein Zeichen auf der Karte, wo gerade gekämpft wurde. Angelegt am 2026-12-31.

Als Nächstes (Stand 2026-12-31): [[ui-map-fight-mark]], [[ui-table-rule-sheet]], dann [[ui-first-game]].

Noch nicht angelegt, was danach kommt:

- Bewegen auf dem Handy: die Spitzen am Feld sind zu klein für einen Finger ([[ui-movement]]).
- Die Seite eines Zugs: Kampf-Panel, Spuren des letzten Zugs.
- Der Stapel der anderen Spiele in der Ecke, das Hauptmenü, Spiel anlegen.
- Der Tisch auf dem Handy. Er braucht vor dem Bau seinen Entwurf ([[ui-table]]).
- Die Animationen und der Ortswechsel, zuletzt.
- Später: der Speicher mit Reload und der Liste der Spiele ([[game-persistence]]), Forschen, der Replay-Viewer mit Wahl der Perspektive, die Ansicht Buildings.
