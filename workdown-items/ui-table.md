---
id: ui-table
title: Den Tisch als Oberfläche des Spiels entwerfen
status: todo
created: 2026-12-20
parent: ui
depends_on:
- ui-style-base
---
## Idee

Gespielt wird an einem Tisch, auf dem Zettel liegen. Es gibt keine Zonen einer App (Kopfleiste, Seitenleiste, Panel, Fußleiste), nur Gegenstände. Derselbe Tisch ist Menü und Spiel: aufgeräumt liegen die Hefte da, für ein Spiel wird er aufgebaut.

Dieses Item entwirft den Tisch, es baut ihn nicht. Am Ende steht er auf der Zeichenfläche, und was entschieden ist, steht in [[ui-concept]]. So entstand auch die Legende.

## Was heute ist

[[ui-style-base]] hatte den Spielbildschirm mit vier Zonen gebaut, wie ihn die Zeichenfläche „App“ zeigt (Leiste oben, Laschen links, Zettel rechts, Seiten unten), und ein leeres Heft auf dem Tisch. Am Bildschirm wirkte der Spielbildschirm wie das Gerüst einer gewöhnlichen App, auf Papier gemalt, und nicht wie ein Heft; die Flächen waren flach, Seiten sah man nicht. Beides ist wieder entfernt. Die App zeigt den Tisch als leere Fläche mit dem Titel.

Ein erster Anlauf am Material vom 2026-12-20 liegt auf dem Branch `feature/ui-table`, zum Abschauen und nicht zum Weiterbauen: Korn und Schatten für Papier, ein Karton-Deckel für das Heft, ein Stapel von Seitenkanten unter der Spielseite. Korn und Deckel wirkten. Der Stapel war falsch gezeichnet: Unten liefen die Kanten erst gerade und dann schräg, die Ecke unten rechts stimmte nicht.

## Entschieden

- Ein Tisch mit Zetteln. Die Doppelseite (links Notizen, rechts Karte) ist verworfen: Die Karte ist immer die größte Fläche.
- Alles hat einen festen Platz, nichts wird frei verschoben.
- Was auf dem Tisch liegt, zeigt geschlossen schon das Wichtigste; die Karte ist immer zu sehen. Öffnen fügt Tiefe hinzu und deckt nichts Grundlegendes erst auf.
- Der Zettel zu einem Feld ist nicht von sich aus offen.
- Auf dem Handy gibt es weniger Effekte, dort fehlt der Platz.

## Ideen

Aus dem Gespräch, nichts davon ist entschieden.

- Jede Art von Gegenstand bedeutet eine Sache, wie in der Legende: ein Heft ist etwas mit Verlauf (Öffnen ist eine Ebene tiefer), ein Zettel eine Sache, die man gerade ansieht (ein Feld, ein Kampf, ein Fehler), ein Werkzeug eine Art hinzusehen.
- Für jede Art von Gegenstand ein Baustein, der Aussehen, Platz und Öffnen regelt und den Inhalt gereicht bekommt. Ein Heft im Spiel und ein Heft im Replay sind vielleicht derselbe Gegenstand mit anderem Inhalt, vielleicht zwei.
- Was zum Zug gehört, steht auf der Seite und bleibt beim Zurückblättern (Karte, Kopfzeile mit Zug und Matter, Report als Randnotiz, die eigenen Befehle). Was man nur gerade ansieht, ist ein loser Zettel.
- Werkzeuge als Ansichten: der gelbe Marker ist Matter, der Bleistift Orders, kein Werkzeug die Übersicht. Die Legende sagt schon „Textmarker = Skala einer Ansicht“. Für Aktionen eher nicht: Wer erst zum Stift greifen muss, tippt bei jedem Befehl einmal mehr.
- Die Ansichten als Registerlaschen, die aus dem Heft ragen, oder als Folien über der Karte.
- Blättern an den Ecken der Seite, ein Lesebändchen springt zum aktuellen Zug, Abgeben schlägt die Seite um.
- Vorder- und Rückseite eines Zettels für zwei Seiten derselben Sache (ein Kampf: vorn das Ergebnis, hinten die Rechnung). Was hinten steht, findet niemand von allein.
- Animationen: vom Tisch wischen, einzelne Dinge herunternehmen. Häufiges kurz, die große Geste für Seltenes, nichts hängt davon ab.
- Das Menü als Raum, in dem der Tisch steht (Regal, Wand), wenn der Tisch einmal voll wird.
- Post-its als Form der Zettel. Gelb ist der Textmarker für Matter.
- Andere Flächen wurden überlegt: Tafel, Whiteboard, Flipchart (große Fläche und Blättern zugleich), Zeichentisch. Der Tisch gefiel am besten.
- Spiele mit einem Tisch als Oberfläche, zum Nachsehen: Papers, Please; Strange Horticulture; Potion Craft; Inscryption (Tisch im Raum); Cultist Simulator (frei verschiebbar, wird unübersichtlich); Return of the Obra Dinn und Pentiment (ein Buch).

## Offen

- Welche Gegenstände es gibt und was auf dem aufgeräumten Tisch liegt. Die Zeichenfläche „Desk“ zeigt einen Stand davon, der aufgebaute Tisch ist nicht gezeichnet.
- Wohin sich der Zettel eines Feldes öffnet: neben das Heft auf den Tisch, als Klebezettel auf die Karte neben das Feld (verdeckt Nachbarn), halb über den Rand des Hefts.
- Ob die Karte in einem Heft liegt oder ein einzelnes Blatt ist. Ohne Heft geht „eine Seite pro Zug“ verloren.
- Wie der Tisch auf dem Handy aussieht, wo nur ein Gegenstand auf einmal passt.
- Wie das Papier zu Material wird (Korn, Schatten, Seitenkanten), ohne dass es auf dem Handy stört.

## Danach

Der Bau folgt in eigenen Items, die erst der Entwurf schneidet. Erwartet werden: die Gegenstände als Bausteine, der Tisch in seinen zwei Zuständen, die Animationen zuletzt. [[ui-watch]] wartet auf den gebauten Tisch und hängt bis dahin an diesem Item.

## Nicht Teil

Der Bau, die Animationen, der Inhalt der Zettel und der Karte ([[ui-watch]], [[ui-first-game]]), der Raum, weitere Menüpunkte.
