---
id: ui-table
title: Den Tisch als Oberfläche des Spiels entwerfen
status: todo
created: 2026-12-20
updated: 2027-01-01
parent: ui
depends_on:
- ui-style-base
---
## Idee

Gespielt wird an einem Tisch, auf dem Zettel liegen. Es gibt keine Zonen einer App (Kopfleiste, Seitenleiste, Panel, Fußleiste), nur Gegenstände. Derselbe Tisch ist Menü und Spiel: aufgeräumt liegen die Hefte da, für ein Spiel wird er aufgebaut.

Dieses Item entwirft den Tisch, es baut ihn nicht. Am Ende steht er auf der Zeichenfläche, und was entschieden ist, steht in [[ui-concept]]. So entstand auch die Legende.

## Was heute ist

[[ui-style-base]] hatte den Spielbildschirm mit vier Zonen gebaut, wie ihn die Zeichenfläche „App“ zeigt (Leiste oben, Laschen links, Zettel rechts, Seiten unten), und ein leeres Heft auf dem Tisch. Am Bildschirm wirkte der Spielbildschirm wie das Gerüst einer gewöhnlichen App, auf Papier gemalt, und nicht wie ein Heft; die Flächen waren flach, Seiten sah man nicht. Beides ist wieder entfernt. Die App zeigt den Tisch als leere Fläche mit dem Titel.

Ein erster Anlauf am Material vom 2026-12-20 ist verworfen und nicht aufgehoben: Korn und Schatten für Papier, ein Karton-Deckel für das Heft, ein Stapel von Seitenkanten unter der Spielseite. Korn und Deckel wirkten. Der Stapel war falsch gezeichnet: Unten liefen die Kanten erst gerade und dann schräg, die Ecke unten rechts stimmte nicht.

## Entschieden

- Ein Tisch mit Zetteln. Die Doppelseite (links Notizen, rechts Karte) ist verworfen: Die Karte ist immer die größte Fläche.
- Alles hat einen festen Platz, nichts wird frei verschoben.
- Was auf dem Tisch liegt, zeigt geschlossen schon das Wichtigste; die Karte ist immer zu sehen. Öffnen fügt Tiefe hinzu und deckt nichts Grundlegendes erst auf.
- Der Zettel zu einem Feld ist nicht von sich aus offen.
- Auf dem Handy gibt es weniger Effekte, dort fehlt der Platz.

Zum Aussehen des Tischs (2026-12-20):

- Der Bildschirm ist die Tischplatte, von oben gesehen. Der Tisch ist kein Gegenstand mit Kanten in einem Raum. Ob er einen Rand bekommt, zeigt sich am Bild; ein Rand kostet Platz.
- Der Tisch ist aus schlichtem Holz, nicht mehr ein flacher Ton. Es ist ein Foto von echtem Holz, eines pro Schema: helle Eichenbohlen, im Dark Mode dunkel lackierte Kirsche (geändert am 2026-12-21 mit [[ui-table-material]]; vorher sollte das Holz dunkel oder entsättigt sein, mit schwacher Maserung und ohne Fugen). Die feinen Fugen der Bohlen stören unter einem Blatt nicht. Ob die Eiche neben dem Orangebraun des zweiten Stifts besteht, zeigt sich mit der ersten Karte auf dem Tisch.
- Tisch und Papier sind Material, gezeichnet ist nur, was auf dem Papier steht.
- Im Dark Mode ist der Tisch dunkleres Holz, darauf liegen schwarze Blätter mit weißer Schrift. Die Tafel an der Wand entfällt als Bild: Der Tisch ist in beiden Schemata ein Tisch, die Gesten sind dieselben. Das Blatt muss sich vom Holz abheben, etwa durch eine feine helle Kante.
- Alles liegt gerade.
- Papier wirft einen Schatten. Ein Licht für alles, der Schatten fällt überall in dieselbe Richtung. Zwei Höhen: ein knapper Schatten für das, was liegt, ein größerer für das, was angehoben oder gegriffen ist.
- Ein Ortswechsel (Hauptmenü, Spiel, Replay, Statistik) räumt den Tisch ab und deckt ihn neu: Was liegt, wird heruntergewischt, das Neue fällt aus der Höhe auf seinen Platz. Es gleitet nicht über eine Kante herein: Es erscheint angehoben mit dem größeren Schatten und setzt auf. Das geht schnell, der Wechsel kommt oft vor.
- Im Spiel ist eine Bewegung höchstens 0,2 Sekunden lang oder fehlt ganz. Drei Ausnahmen: Das gewählte Feld ist angehoben und bewegt sich leicht, solange es gewählt ist ([[ui-table-field-slip]], 2026-12-23), das Hochheben eines Dings dauert 0,22 Sekunden ([[ui-table-closeup]], 2026-12-23), und eine Bestellung wird in etwa einer halben Sekunde gezeichnet, ohne dass etwas darauf wartet ([[ui-orders-drawn]], 2026-12-29).

Zum Tisch im laufenden Spiel (2026-12-20):

- In der Mitte liegt ein Malblock, ohne festes Format (geändert am 2026-12-21 mit [[ui-table-block]]; vorher etwa A3). Sein oberstes Blatt ist der aktuelle Zug mit der Karte und den eigenen Befehlen. Es ist kein Heft und kein loses Blatt: Die übrigen Blätter sind der Block darunter.
- Zug, Matter (jetzt, nach den Befehlen, Einkommen) und Platz stehen auf einem Post-it neben dem Block, nicht in einer Kopfzeile: Die Höhe ist knapp, die Seiten sind frei. Das Post-it gehört zum Blatt, bei einem alten Zug zeigt es dessen Zahlen. Es muss nicht gelb sein.
- Abgegeben wird an einer Schachuhr: ein Knopf pro Spieler in dessen Stiftfarbe, gedrückt heißt abgegeben. Sie zeigt so auch das Warten. Der Stempel bleibt das Spielende. Geändert am 2026-12-29: Auf dem Tisch zeigt sie nur den eigenen Knopf und die eigene Zeit, die anderen Spieler erst hochgehoben ([[ui-table-chess-clock]]).
- Die Ansichten sind Klebezettel am rechten Rand des Blocks, wie die Register in einem Gesetzbuch (rechts entschieden am 2026-12-28, [[ui-map-views]]).
- Der Report und die alten Züge sind ein Gegenstand: ein Logbuch. Geändert am 2027-01-01: Es liegt offen da, mit einer Zeile pro Zug, vorher war geschlossen nur die Zeile zum letzten zu sehen ([[ui-table-logbook]]).
- Ein Ding auf dem Tisch sieht man genauer an, indem man es hochhebt: Ein Klick öffnet eine Nahansicht, in der nur dieses Ding zu sehen ist, groß und mit mehr Einzelheiten als auf dem Tisch. Ein Klick daneben oder Esc legt es zurück. Was der Routinezug braucht, steht nie nur in der Nahansicht.
- Ein Feld ist die Ausnahme: Ein Klick auf ein Hexagon legt seinen Zettel neben den Block, die Karte bleibt ganz sichtbar. Den Zettel selbst hebt man hoch wie jedes andere Ding (2026-12-23). Dort wird bestellt, und für Befehle gilt „kein Modus, kein Dialog“.
- Was vor dem Abgeben noch offen ist („To do“, ungenutzte Matter), steht auf einem schmalen Zettel, der unter der Schachuhr klemmt. Er liegt nur da, wenn etwas offen ist, und nennt auf dem Tisch nur die Zahl. Welche Felder es sind, zeigt die Nahansicht; ein Tipper auf ein Feld dort legt den Zettel zurück und wählt das Feld.
- Zu einem alten Zug führen zwei Wege: Am Block blättert man an den Ecken einen Zug vor oder zurück, im Logbuch springt ein Tipper auf eine Zeile zu deren Zug.
- Jeder Spieler hat eine kleine Karte in seiner Stiftfarbe. Die eigene zeigt die Upgrades und die laufende Forschung, die eines Gegners, was man von ihm weiß.
- Ein Spiel verlässt man über den Stapel der anderen Spiele, der an einer Ecke über den Rand des Bildschirms hereinragt. Ein Tipper räumt den Tisch ab. Eine Rückfrage gibt es nicht, das Spiel bleibt mit seinen eingegebenen Befehlen, wie es ist.
- Mehr Dinge kommen im Spiel nicht auf den Tisch: Block mit Klebezetteln, Post-it, Schachuhr mit Zettel, Logbuch, Spielerkarten, Zettel eines Feldes, Stapel in der Ecke.

## Ideen

Aus dem Gespräch, nichts davon ist entschieden.

- Jede Art von Gegenstand bedeutet eine Sache, wie in der Legende: ein Heft ist etwas mit Verlauf (Öffnen ist eine Ebene tiefer), ein Zettel eine Sache, die man gerade ansieht (ein Feld, ein Kampf, ein Fehler), ein Werkzeug eine Art hinzusehen.
- Für jede Art von Gegenstand ein Baustein, der Aussehen, Platz und Öffnen regelt und den Inhalt gereicht bekommt. Ein Heft im Spiel und ein Heft im Replay sind vielleicht derselbe Gegenstand mit anderem Inhalt, vielleicht zwei.
- Was zum Zug gehört, steht auf der Seite und bleibt beim Zurückblättern (Karte, Kopfzeile mit Zug und Matter, Report als Randnotiz, die eigenen Befehle). Was man nur gerade ansieht, ist ein loser Zettel.
- Werkzeuge als Ansichten: der gelbe Marker ist Matter, der Bleistift Orders, kein Werkzeug die Übersicht. Die Legende sagt schon „Textmarker = Skala einer Ansicht“. Für Aktionen eher nicht: Wer erst zum Stift greifen muss, tippt bei jedem Befehl einmal mehr.
- Die Ansichten als Registerlaschen, die aus dem Heft ragen, oder als Folien über der Karte.
- Blättern an den Ecken der Seite, ein Lesebändchen springt zum aktuellen Zug, Abgeben schlägt die Seite um.
- Für das Replay ein Lineal unter dem Block als Zeitstrahl (2026-12-22, gefiel): Die Striche sind die Züge, eine Marke zeigt den Zug, der oben liegt, Kämpfe sind kleine Stiftmarken an der Kante. Ein Klick springt, Ziehen fährt durch das Spiel. Im laufenden Spiel liegt es nicht: Dort findet man einen Zug über das Logbuch, und der Tisch ist voll. Die andere Form wäre die Kante des Blocks selbst, in die man greift; sie ist schwer zu treffen. Vor dem Bau als Mock-up zu zeichnen.
- Vorder- und Rückseite eines Zettels für zwei Seiten derselben Sache (ein Kampf: vorn das Ergebnis, hinten die Rechnung). Was hinten steht, findet niemand von allein.
- Animationen: vom Tisch wischen, einzelne Dinge herunternehmen. Häufiges kurz, die große Geste für Seltenes, nichts hängt davon ab.
- Das Menü als Raum, in dem der Tisch steht (Regal, Wand), wenn der Tisch einmal voll wird.
- Post-its als Form der Zettel. Gelb ist der Textmarker für Matter.
- Andere Flächen wurden überlegt: Tafel, Whiteboard, Flipchart (große Fläche und Blättern zugleich), Zeichentisch. Der Tisch gefiel am besten.
- Spiele mit einem Tisch als Oberfläche, zum Nachsehen: Papers, Please; Strange Horticulture; Potion Craft; Inscryption (Tisch im Raum); Cultist Simulator (frei verschiebbar, wird unübersichtlich); Return of the Obra Dinn und Pentiment (ein Buch).

## Offen

- Was im Hauptmenü, im Replay und in der Statistik über die eigenen Spiele auf dem Tisch liegt. Die Zeichenfläche „Desk“ zeigt einen Stand des Hauptmenüs. Mit dem Malblock im Spiel sind die Spiele dort wohl Blöcke mit Deckblatt und keine Hefte.
- Auf welcher Seite des Blocks was liegt. Die Zeichenfläche „Table“ zeigt den Vorschlag (2026-12-20): links, was man tut (oben die Spielerkarten, darunter das Post-it, unten die Schachuhr mit ihrem Zettel), rechts, was man ansieht (oben der Platz für den Zettel eines Feldes, unten das Logbuch), die Klebezettel am rechten Rand des Blocks, der Stapel der anderen Spiele in der Ecke oben links. Als Richtung passt das, es ist nur ein Mock-up und nicht am echten Bildschirm geprüft. Am Bild fiel auf:
  - Der Block ist nicht A3. Bei voller Höhe eines Bildschirms von 1376 × 774 wäre A3 990 breit und ließe 170 und 216 für die Seiten; der Zettel eines Feldes braucht für seine Zeilen mit − / + etwa 276. Gezeichnet ist der Block mit 800 × 700.
  - Die linke Spalte ist mit 190 Breite voll. Eine dritte Spielerkarte nähme die letzte Lücke.
  - Bestellt wird rechts, abgegeben unten links: der längste Weg auf dem Tisch für das häufigste Paar von Schritten. Auf dem Desktop deckt Enter das ab, auf einem Tablet nicht. Entschieden am 2026-12-29: Die Schachuhr tauscht mit dem Logbuch die Seite und liegt unten rechts, unter dem Zettel des Feldes ([[ui-table-chess-clock]]).
  - Die Klebezettel liegen direkt neben dem Zettel eines Feldes. Entschieden am 2026-12-28: Sie bleiben rechts, dort kosten sie die Karte bei dieser Größe nichts, oben und unten schon.
  - Ohne gewähltes Feld ist ein Drittel des Tischs leer. Seit dem 2026-12-23 liegt dort ein leerer Zettel ([[ui-table-field-slip]]).
  - Das Post-it ist im Bild grün, weil Gelb der Textmarker für Matter ist. Auf dem Holz steht kein Text.
- Wie der Tisch auf dem Handy aussieht, wo nur ein Gegenstand auf einmal passt. Eine Idee: Die Dinge liegen untereinander, der Block oben, und ein Tipper öffnet wie auf dem Desktop die Nahansicht. Offen ist der Zettel eines Feldes, der neben der Karte keinen Platz hat.
- In welche Richtung gewischt wird und wie lang ein Ortswechsel im Ganzen dauern darf.
- Welche Bewegung es im Spiel gibt (Seite abgeben) und was ohne bleibt. Entschieden am 2026-12-23: Ein anderes Feld wischt den alten Zettel weg ([[ui-table-field-slip]]).

## Danach

Der Bau folgt in eigenen Items, Stück für Stück und jedes für sich zu sehen (geschnitten am 2026-12-20):

1. [[ui-table-material]]: Holz, Papier und Schatten, noch ohne Spiel.
2. [[ui-map-overview]]: die Karte eines Zustands, für sich.
3. [[ui-table-block]]: der Block mit der Karte eines festen Zustands.
4. [[ui-watch]]: ein Spiel zwischen zwei Bots auf dem Block. Am 2026-12-21 in diese drei geteilt, damit jedes Teil einzeln fertig wird.

Ab hier geändert am 2026-12-22. Vorher folgten Post-it, Schachuhr, Nahansicht, Logbuch und der Zettel eines Feldes auf [[ui-watch]], und [[ui-first-game]] brachte Bestellen und Abgeben. Jetzt entstehen alle Gegenstände an einem fertig gespielten Spiel als Platzhalter, und ein laufendes Spiel kommt danach. Die Kette und ihr Grund stehen in [[ui]], Abschnitt „Erst die Gegenstände, dann das Spiel“. Sie beginnt mit [[ui-table-sample-game]].

Mit Item, seit dem 2026-12-22: die Spielerkarten ([[ui-table-player-cards]]), die Klebezettel für die Ansichten ([[ui-map-views]]), der Zettel unter der Schachuhr ([[ui-orders-overview]]). Noch ohne Item: der Stapel in der Ecke. Zuletzt die Animationen und der Ortswechsel. Was oben offen ist (Hauptmenü, Replay, Statistik, Handy), braucht vor dem Bau noch seinen Entwurf.

## Nicht Teil

Der Bau, die Animationen, der Inhalt der Zettel und der Karte ([[ui-watch]], [[ui-first-game]]), der Raum, weitere Menüpunkte.
