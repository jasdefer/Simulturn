---
id: ui-table-material
title: Tisch und Papier sehen wie Material aus
status: done
created: 2026-12-20
updated: 2026-12-21
completed: 2026-12-21
parent: ui
depends_on:
- ui-table
---
## Problem

Die App zeigt den Tisch als flachen Ton mit dem Titel. [[ui-table]] hat entschieden, wie er aussieht: Holz von oben, darauf Papier mit Schatten, im Dark Mode dunkleres Holz mit schwarzen Blättern. Davon gibt es noch nichts, und jeder Gegenstand, der auf den Tisch kommt, braucht es. Ohne diese Grundlage erfindet jedes spätere Item sein eigenes Papier und seinen eigenen Schatten.

Der erste Anlauf am Material ist verworfen ([[ui-table]], „Was heute ist“): Korn und Deckel wirkten, der Stapel von Seitenkanten war falsch gezeichnet.

## Ziel

Die leere Tischplatte mit einem Blatt darauf, in beiden Schemata. Noch kein Spiel und kein Gegenstand mit Inhalt.

## Akzeptanzkriterien

- Der Tisch ist Holz, in jedem Schema ein eigenes, und teilt die Fläche nicht sichtbar auf.
- Ein Blatt hebt sich in beiden Schemata vom Holz ab.
- Es gibt die zwei Höhen des Schattens (liegt, angehoben), und der Schatten fällt überall in dieselbe Richtung.
- Farben und Größen stehen als Variablen in `style.css`, `/style` zeigt Holz, Blatt und beide Schatten.
- Der Kontrast-Test der Stylesheets gilt auch für Schrift auf dem neuen Papier.
- Auf einem Handy stört das Material nicht: Es kostet keinen Platz und ruckelt nicht beim Scrollen.

## Entschieden

Am 2026-12-21, abweichend von [[ui-table]] und dort nachgetragen:

- Das Holz ist ein Foto und keine gezeichnete Maserung: helle Eichenbohlen und dunkel lackierte Kirsche, beide von Poly Haven (CC0), verkleinert auf 2048 Pixel. Eine erste Maserung aus einer SVG-Kachel wirkte gestreift und künstlich.
- Das Papier bekommt ein Korn aus einer SVG-Kachel, die als Maske dient: So bleibt seine Farbe eine Variable und jede Papiersorte nutzt dieselbe Kachel. Ein Foto lohnt beim Papier nicht, es hat kaum Zeichnung und liegt unter der Schrift.
- Auf dem Holz steht kein Text. Der Kontrast-Test prüft Schrift nur auf Papier.
- Die Schemata heißen `light` und `dark`, die Tafel gibt es nicht mehr.
- Das Licht kommt von oben links.
- Das Handy bekommt dasselbe Holz. Geprüft ist das auf einem Gerät noch nicht.

## Nicht Teil

Der Block und alle anderen Gegenstände, Animationen, der Ortswechsel.
