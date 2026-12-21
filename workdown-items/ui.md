---
id: ui
title: Neue UI
status: in_progress
created: 2026-10-14
updated: 2026-12-21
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
5. [[ui-watch]]: einem Spiel zwischen zwei Bots zuschauen. Am 2026-12-21 geteilt: davor [[ui-map-overview]] (die Karte eines Zustands) und [[ui-table-block]] (der Block auf dem Tisch), damit jedes Teil einzeln zu sehen ist.
6. [[ui-first-game]]: ein ganzes Spiel gegen den Regelbot mit schlichter Eingabe.

Noch nicht angelegt. Jedes ersetzt ein schlichtes Teil durch das aus den Mock-ups, das Spiel bleibt spielbar; was die ersten Items zeigen, darf diese ändern:

- Die Ansichten der Karte: Kanäle, Quellen, Overview, Matter, Units, Orders.
- Bewegen: der Ring als Griff, das Etikett am Pfeil, drei Tipper auf dem Handy.
- Detailansicht und Leiste: Ausbilden und Bauen wie im Mock-up, „To do“.
- Die Seite eines Zugs: Report, Kampf-Panel, Spuren des letzten Zugs.
- Spiel anlegen als Formular.
- Später: der Speicher mit Reload und der Liste der Spiele ([[game-persistence]]), Forschen, der Replay-Viewer mit Wahl der Perspektive, Feinschliff auf dem Handy.
