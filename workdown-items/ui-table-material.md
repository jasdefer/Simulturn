---
id: ui-table-material
title: Tisch und Papier sehen wie Material aus
status: todo
created: 2026-12-20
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

- Der Tisch ist Holz nach den Entscheidungen in [[ui-table]]: dunkel oder entsättigt, schwache Maserung in eine Richtung, keine Fugen.
- Ein Blatt hebt sich in beiden Schemata vom Holz ab.
- Es gibt die zwei Höhen des Schattens (liegt, angehoben), und der Schatten fällt überall in dieselbe Richtung.
- Farben und Größen stehen als Variablen in `style.css`, `/style` zeigt Holz, Blatt und beide Schatten.
- Der Kontrast-Test der Stylesheets gilt auch für Schrift auf dem neuen Papier.
- Auf einem Handy stört das Material nicht: Es kostet keinen Platz und ruckelt nicht beim Scrollen.

## Nicht Teil

Der Block und alle anderen Gegenstände, Animationen, der Ortswechsel.
