---
id: ui-map-fight-mark
title: Der Karte sieht man nicht an, wo gerade gekämpft wurde
status: todo
created: 2026-12-31
parent: ui
depends_on:
- ui-table-logbook
---
## Problem

Nach einem Kampf stehen auf dem Feld nur weniger Einheiten oder andere. Ob dort gerade gekämpft, etwas zerstört oder abgebrochen wurde, sagt die Karte nicht. Das Logbuch nennt den Kampf ([[ui-table-logbook]]), aber wo er war, zeigt es auf dem Tisch erst nach einem Klick.

## Idee

Die Zeichen dafür gibt es schon in der Legende: eine Marke in der Ecke des Feldes, der Kampf oben links, Abgebrochenes unten links, Fertiges unten rechts ([[ui-concept]]). `/style` zeigt sie, die Karte zeichnet sie noch nicht. Zu sehen wären sie in dem Zug, dessen Blatt das Ergebnis als erstes zeigt.

## Offen

- Welche der Marken die Karte braucht. Fertiges sieht man an den Gebäuden selbst.
- Ob ein zerstörtes Gebäude ein eigenes Zeichen bekommt. Es hat bisher keines.
- Ob die Marken in jeder Ansicht stehen.
- Ob sie auf dem Handy groß genug sind.

## Nicht Teil

Die Spuren der Bewegungen des letzten Zugs, eine Taste zum nächsten Kampf ([[ui-hotkeys]]).
