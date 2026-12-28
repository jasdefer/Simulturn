---
id: ui-map-views
title: Die Karte hat nur eine Ansicht
status: done
completed: 2026-12-28
created: 2026-12-22
updated: 2026-12-28
parent: ui
depends_on:
- ui-table-sample-game
---
## Problem

Die Karte zeigte nur die Overview: pro Feld die Zahl der Einheiten oder die Matter, die Fläche des Besitzers, den Rand für Gebäude. Welche Einheiten es sind, sah man nicht, und die Matter verschwand, sobald Einheiten darauf standen. In Zug 58 eines angesehenen Spiels war so auf keinem der fünf Felder mit Matter etwas davon zu sehen.

## Entschieden und gebaut (2026-12-28)

Entschieden an Bildern desselben Zugs, mit dem echten Kartencode gezeichnet.

- **Der Ring liegt auf der Hauptkarte.** Er zeigt die Aufteilung nach Typ, in derselben Reihenfolge wie der Zettel eines Feldes (Dots zuerst). [[ui-concept]] sah ihn nur in einer eigenen Ansicht Units vor.
- **Die Ansicht Units entfällt.** Mit dem Ring auf der Hauptkarte bliebe ihr nur, was in Ausbildung ist, und das hängt jetzt als gestrichelter Abschnitt mit hohlem Zeichen am Ring. Bildet ein Feld ohne Einheiten aus, liegt der Ring um die Matter.
- **Die Zeichen sitzen auf dem Ring**, nicht außen daneben wie vorher auf `/style`: Dort lagen sie auf dem Rand der Gebäude.
- **Jeder Typ hat mindestens die Länge seines Zeichens.** Ein Quadrat unter 50 Einheiten ist so zu sehen, aber größer gezeichnet, als es ist.
- **Einen Ring gibt es nur, wo die Typen bekannt sind:** bei den eigenen Einheiten und bei einer Wache, die noch niemand geschwächt hat. Bei einem Gegner zählt man nur. Was ein Kampf verrät, ist [[fight-knowledge-is-lost]].
- **Fußnote:** Unter den eigenen Einheiten steht klein die Matter des Feldes, mit dem gelben Marker. Beim Zuschauen steht sie unter allen.
- **Die Ansicht Matter** zeigt den Vorrat jedes Feldes, das je welchen hatte, egal wer darauf steht. Um die Zahl liegt ein Balken, so lang wie der Startvorrat und gelb gefüllt mit dem, was übrig ist; ein leeres Feld zeigt eine 0 im leeren Balken. Zuerst war es nur ein gelber Strich in der Länge des Rests, aber ihm sah man nicht an, wie lang der volle wäre. Aus drei Arten auf der Zeichenfläche „Matter: how much is left“ ([[ui-concept]]) ist der Kasten um die Zahl gewählt: Die Zahl bleibt an ihrem Platz, und er ist auch auf dem Handy zu erkennen. Auf der Hauptkarte bleibt der Strich so lang wie die Zahl, er sagt dort nur, dass sie Matter ist. Verschieden kräftiges Gelb hätte der Legende widersprochen: Helligkeit trägt keine Bedeutung.
- **Die Klebezettel liegen rechts am Block.** Gemessen bei 1376 × 774: Am rechten oder linken Rand bleibt die Karte 759 px breit, oben oder unten schrumpft sie auf 710, weil dort die Höhe fehlt. Rechts ist es wie bei den Registern in einem Buch, links drängen sie sich neben das Post-it. Der gewählte ragt weiter heraus, der für Matter ist gelb.
- **Tasten:** 1 ist die Karte, 2 ist Matter, 3 bleibt für Orders. Das Mausrad wechselt vorerst nichts.
- Wechseln zeichnet die Karte neu, wie Blättern auch. Alle Ansichten einmal zu zeichnen und per CSS zu wechseln ist nicht nötig.
- `/map` hat dieselben Ansichten zur Wahl.

## Offen

- Auf dem Handy (390 px) hängen die Klebezettel unter dem Block, der Ring ist erkennbar, die Fußnote zu klein zum Lesen. Das gehört in den Entwurf des Tischs auf dem Handy ([[ui-table]]).
- Eine einzelne Einheit bekommt denselben vollen Ring wie eine große Armee. Ob das bei vielen einzelnen Einheiten zu laut ist, zeigt das Spielen.
- Die Marken in den Ecken zeichnet weiterhin nur `/style`. Sie überdecken dort Teile des Rings; ihr Platz ist neu zu prüfen, wenn die Karte sie bekommt.

## Nicht Teil

Die Ansicht Orders ([[ui-orders-overview]]), Buildings und Vision (später), der Ring als Griff zum Bewegen ([[ui-movement]]).
