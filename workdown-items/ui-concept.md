---
id: ui-concept
title: UI-Konzept erarbeiten
status: done
created: 2026-10-14
updated: 2027-01-01
completed: 2026-12-15
parent: ui
---
## Ziel

Grundsätzliche Planung der neuen UI, bevor Umsetzungs-Items angelegt werden. Der alte Blazor-Ansatz aus `archive/add-web-ui` wird nicht fortgeführt.

Stand 2026-12-15, abgeschlossen. Das Item bleibt das Nachschlagewerk für die Umsetzung. Es ist nach Themen geordnet: was feststeht, was offen ist, dann Ideen, die noch nicht entschieden sind.

## Mock-ups

Alle Zeichenflächen liegen in einem Artifact: https://claude.ai/artifact/LHurpz2qqqrUmS2J49BsDr

Seit dem 2026-12-29 ist es in drei Seiten geordnet: „Open“ (was noch zu bauen ist), „Built“ und „Overtaken“. Wird etwas gebaut, wandert seine Fläche auf „Built“.

- „Legend: one property, one meaning“: das Regelwerk für alles, was auf der Karte gezeichnet wird. An ihr messen sich die anderen.
- „Map: one source per channel“: die Ansichten auf einer kleinen Karte, jeweils mit der Belegung der Kanäle.
- „Detail panel and bar“: die Detailansicht mit Ausbilden, Bauen und Forschen, die Leiste, ein Feld des Gegners, eine neutrale Wache.
- „Orders: moving units“: Bewegen mit der Maus und auf dem Handy. Überholt durch „Moving: an arrow per army“, bis auf das Handy.
- „Turn: a page on the timeline“: eine neue Seite mit Report, ein geöffneter Kampf, Planen und Abgeben.
- „App: the whole screen, cover, states“: der ganze Spielbildschirm auf Desktop und Handy, der Umschlag mit „New game“ und der Liste der Spiele, die Zustände Warten, Fehler und Spielende. Der Abschnitt „The cover“ ist durch „Desk“ überholt.
- „Desk: a game is a notebook“ (2026-12-20): der Tisch als Startbildschirm auf Desktop und Handy, der Baum der Wege, das leere Heft als Formular.
- „Block: how a pad shows its sheets“ (2026-12-21): drei Arten, dem Block die Blätter darunter anzusehen, in voller Größe, im Dark Mode und auf dem Handy ([[ui-table-block]]).
- „Matter: how much is left“ (2026-12-28): drei Arten, in der Ansicht Matter neben dem, was übrig ist, auch die volle Länge zu zeigen, im Vergleich mit dem Strich von vorher, im Dark Mode und auf dem Handy. Gewählt ist A, der Kasten um die Zahl ([[ui-map-views]]).
- „Orders on the slip“ (2026-12-28): Ausbilden und Bauen mit einer Leiste aus Zeichen auf dem Zettel eines Feldes, auf dem Tisch, im Dark Mode und auf dem Handy, dazu die Tasten und was auf der Karte erscheint. Zum Vergleich die Zeilen mit − / +. Gewählt ist A, die Leiste ([[ui-orders]]). Sie überholt den Teil „Ausbilden und Bauen“ von „Detail panel and bar“.
- „Shift is the rubber“ (2026-12-29): was auf dem Zettel geschieht, solange Shift gehalten wird. Bestelltes wird rot, alles andere tritt zurück. So gebaut ([[ui-orders]]).
- „Moving: an arrow per army“ (2026-12-29): Bewegen mit Tasten und mit der Maus, das Teilen auf dem Zettel, ein ganzer Zug, im Dark Mode und auf dem Handy. Gewählt sind die Spitzen am Feld und dazu das Ziehen (A und B), auf dem Zettel eine Spalte pro Pfeil (A) ([[ui-movement]]).
- „Moving: what the arrow looks like“ (2026-12-29): der erste gebaute Pfeil neben drei Alternativen. Gewählt ist B, der breite Pfeil mit der Zahl darin; so gebaut ([[ui-movement]]).
- „Clock“ (2026-12-29): die Schachuhr, analog und digital, auf dem Tisch, gedrückt, hochgehoben, beim Warten, im Dark Mode und auf dem Handy. Gewählt ist der Knopf aus hellem Holz (A) ([[ui-table-chess-clock]]).
- „Sight: how much you see of a field“ (2026-12-30): vier Stufen der Sicht und drei Arten, nie Gesehenes zu zeigen, an einem echten Spiel in Zug 0, 19 und 30, in der Ansicht Matter, im Dark Mode und auf dem Handy. Gewählt ist A, die Schraffur in beide Richtungen; so gebaut ([[ui-map-unseen]]).
- „Log: what happened, turn by turn“ (2026-12-31): das Logbuch auf dem Tisch, nach einem Klick auf eine Zeile, fünf Zustände, hochgehoben, im Dark Mode und auf dem Handy, an einem echten Spiel. Aussehen und Plätze sind so gebaut, der Inhalt nicht: Das Logbuch hat jetzt eine Zeile pro Zug und nicht pro Ereignis ([[ui-table-logbook]]).

Die Zeichenflächen vom 2026-12-15 sind geschrieben, aber noch an keinem Bildschirm geprüft.

## Feststehend

### Rahmen

- Die erste UI dient dazu, zu testen, wie sich das Spiel anfühlt. Sie ist zugleich der Anfang dessen, was später veröffentlicht wird: ein Spiel gegen den Regelbot mit Fog of War.
- Was beim Testen hilft, fällt dabei ab: Nach dem Spielende ist alles offen (Replay mit vollem Zustand), Bot gegen Bot zum Zuschauen ist der Gott-Modus, der Export des Zustands eine Entwicklerfunktion.
- Kein Netzwerk und kein User Management für den Anfang. Vorbereitet ist das dadurch, dass die UI nur die Sitz-Verbindung kennt.
- Zuerst ein Speicher im Arbeitsspeicher hinter einer Schnittstelle, später eine Datenbank dahinter. [[game-persistence]] ist keine Voraussetzung.
- Die Voraussetzungen im Core sind erledigt: [[upgrade-concept]], [[engine-rules-for-clients]], [[ai-opponents-too-weak]], [[combat-forecast-core]], [[movement-range]], [[turn-report]], [[map-generator-and-default-settings]]. [[search-bot]] ist keine Voraussetzung.
- Die Sprache der UI ist Englisch, ohne Infrastruktur für Übersetzungen.
- Keine Komponentenbibliothek, eigenes CSS. Die Karte ist eigene SVG-Arbeit, Regler sind native `<input type="range">`.
- Desktop zuerst, aber jeder Weg geht auch auf dem Handy: nichts hängt allein an Hover, Rechtsklick oder Ziehen, Knöpfe sind mindestens 44 px groß.
- Die Umsetzungs-Items entstehen am Ende dieses Items. Was die Umsetzung der ersten zeigt, darf die späteren ändern.

### Die App als Ganzes

Zeichenfläche „App: the whole screen, cover, states“.

- Ein Heft ist ein Spiel, eine Seite ein Zug. Die App ist eine Stufe weiter außen: der Tisch, auf dem die Hefte liegen (Zeichenfläche „Desk“). Geändert am 2026-12-20, vorher war die ganze App ein Heft mit dem Umschlag als Startbildschirm. Kein Kopfbereich, kein Menü, kein Fuß. „Close“ führt zurück zum Tisch, sonst verlässt nichts ein Spiel.
- Der Tisch ist der Startbildschirm und die einzige Fläche, die kein Papier ist: Holz, von oben gesehen, auf dem Papier mit Schatten liegt: ein Foto heller Eichenbohlen, im Dark Mode dunkle Kirsche mit schwarzen Blättern (geändert am 2026-12-21 mit [[ui-table-material]], vorher ein flacher Ton und im Dark Mode die Wand um eine Tafel). Auf dem Holz steht kein Text. Auf ihm liegt nur, was ein Weg irgendwohin ist. Nichts ist weiter als zwei Schritte vom Tisch entfernt, Untermenüs gibt es nicht: Was eines wäre, ist ein Feld eines Formulars.

| Auf dem Tisch | Führt zu | Wann |
|---|---|---|
| Leeres Heft | „New game“, ein Formular | erste Version |
| Laufendes Heft | das Spiel | erste Version |
| Fertiges Heft | das Replay | mit gespeicherten Spielen |
| Namensschild | Profil und Einstellungen | später |
| Regelblatt | die Regeln | vielleicht |

- Ein Heft liegt mit dem Deckblatt nach oben. Das Deckblatt sagt, was ein Listeneintrag sagen würde: gegen wen, welche Karte, welche Seite, wer dran ist. Ein fertiges Spiel trägt den Stempel seiner letzten Seite auf dem Deckblatt. Auf dem Handy liegen die Hefte als Stapel, eine Zeile pro Heft.
- Überholt durch [[ui-table]] (2026-12-20): Am Bildschirm wirkten die vier Zonen wie das Gerüst einer gewöhnlichen App. Dieser und der nächste Punkt gelten, bis dort entschieden ist. Der Spielbildschirm hat vier Zonen, die nie wandern: oben die Kopfzeile des Blatts (die Leiste), am linken Rand die Ansichten als Registerlaschen mit ihren Tasten, rechts die Detailansicht als aufgelegter Zettel, unten die Seitenkanten als Zeitstrahl. Die Karte hat die Mitte. Der Zettel verdeckt die Karte nie und verschwindet, wenn kein Feld gewählt ist.
- Auf dem Handy dieselben Zonen von oben nach unten: Leiste (zwei Zeilen), Karte, Ansichten als Reihe von Laschen (kein Wischen, das verschiebt die Karte), Zeitstrahl als zwei Pfeile und eine Zeile, der Zettel von unten.
- Das leere Heft liegt immer vorn und trägt den einen gefüllten Knopf des Tischs. Es startet ein Spiel mit dem, was sein Formular sagt (Gegner, Karte, Sitz, Seed). Gegen wen gespielt wird (ein Bot, ein Freund per Link, irgendwer) und ob das Spiel gewertet ist, sind später Felder dieses Formulars. Die Liste der Spiele sind die Hefte selbst, „Open“ oder „Read“; sie setzt gespeicherte Spiele voraus, bis dahin liegt nur das leere Heft auf dem Tisch.
- Ein Zustand steht auf der Seite, die er betrifft: Warten in der Leiste (die Seite bleibt, ihre Befehle sind jetzt Tinte), ein Fehler als aufgelegter Zettel in Tinte (nicht rot, die Seite darunter bleibt, die Befehle sind erhalten), das Spielende als Stempel auf der letzten Seite in der Farbe des Siegers. Kein Dialog stellt eine Frage, nichts sperrt die Seite.
- Zwei Schriften: eine Handschrift für Überschriften (Caveat), eine für alles andere (Patrick Hand). Zahlen behalten ihre Breite. Patrick Hand hat keine gleich breiten Ziffern (gemessen am 2026-12-20: 36 bis 50 Einheiten je Ziffer), deshalb stehen Zahlen in einer dritten Schrift, Shantell Sans. Ob das am Bildschirm trägt, ist an der Stil-Seite zu entscheiden.
- Drei Arten von Knöpfen: Umriss in Tinte ist eine normale Aktion, gefüllte Tinte die eine Hauptaktion eines Bildschirms, gestrichelt in der eigenen Stiftfarbe gehört zu einem Befehl, den man noch ändern kann.
- Karopapier unter der Karte und der Liste, glattes Papier für Zettel. Die rote Randlinie trennt den Rand mit den Laschen von der Seite.

### Was die UI zeigt und was nicht

- Während des Spiels zeigt die UI nur, was aus den eigenen Sichten folgt (`Engine`, `Assessment`). Was den vollen Zustand braucht (`Analysis`), kommt erst nach dem Spielende. Das ist dieselbe Grenze wie im Core.
- Die UI schätzt nichts für den Spieler. Sie zeigt Fakten (was man jetzt sieht), Erinnerungen (was man zuletzt sah, mit dem Zug) und was aus einer Regel und bekannten Fakten folgt (Budget, Einkommen, Platz, Wegdauer). Was der Gegner seitdem gebaut hat, ist die Entscheidung des Spielers.
- Eine Kampfprognose gibt es nur, wo alle Armeen bekannt sind: gegen eine neutrale Wache, deren Startarmee in den Settings steht. Hat die Wache gekämpft und man sieht nur noch eine kleinere Zahl, gibt es keine. Gegen einen Gegner gibt es nie eine.
- Die Ansicht Threat ist gestrichen, sie wäre eine Schätzung aus erinnerten Positionen. Wo Gegner stehen oder zuletzt standen, zeigt die Overview.
- Keine Analysen, Zugbewertungen oder Metadaten, die mehr verraten als die eigene Sicht (etwa der Seed des Bots).

### Stil und Zeichen

- Der Stil ist Bleistift auf Papier, Lesbarkeit geht vor Charme. Dark Mode als weiße Schrift auf schwarzem Papier; er folgt der Einstellung des Systems, einen Schalter gibt es erst mit dem Profil.
- Jede Eigenschaft eines Zeichens bedeutet genau eine Sache (Zeichenfläche „Legend“):

| Eigenschaft | Bedeutet | Werte |
|---|---|---|
| Form | Typ | Eine Einheit ist flach und gefüllt (hohl, solange sie in Ausbildung ist), ein Gebäude ein Körper im Umriss |
| Farbe | Besitzer | Ein Stift pro Spieler, bis zu vier, Neutral Graphit-Violett |
| Strich | Stand | Durchgezogen = da, gestrichelt = unterwegs (Ausbildung, Bau), Bleistift = Befehl des Zugs, den man ansieht |
| Schraffur | Sicht | Je weniger man von einem Feld sieht, desto dichter der Bleistift: klar = ganz in Sicht, wenige Striche = nur Matter und Gebäude, dichte Striche = früher gesehen, in beide Richtungen = nie gesehen (geändert am 2026-12-30, [[ui-map-unseen]]) |
| Platz im Feld | Kanal | Mitte, Fußnote, Ring, Fläche, Rand, Ecken |
| Zwischen zwei Feldern | Befehl oder Ereignis | breiter Pfeil mit der Zahl darin: ein Befehl dieses Zugs; dünne Linie: was letzten Zug ging; nie ein Zustand |
| Tinte ohne Spielerfarbe | Bedienung | Auswahl, mögliche Ziele, Gegriffenes |
| Textmarker | Skala einer Ansicht | Gelb für Matter; in der Bedienung nur am Klebezettel der eigenen Ansicht |

- Die Einheiten sind Triangle, Circle, Square und Dot, die Gebäude Pyramid, Dome, Cube, Plane (ein Parallelogramm mit Gitterlinien) und Axis (ein Koordinatenkreuz). Jedes Gebäude ist schon am Umriss erkennbar, die Linien im Inneren sind Zugabe: Im Ring ist ein Zeichen etwa 10 px groß.
- Blass ist nur, wer in diesem Zug abzieht ([[ui-movement]]), sonst trägt Helligkeit keine Bedeutung. Erinnertes verblasst nicht, das sagt die Schraffur; der Bleistift ist nur heller, weil er Bleistift ist (in der Farbe des Spielers, mit doppeltem, versetztem Strich).
- Jede Art von Marke hat ihre Ecke und wandert nie: Forschung oben rechts, Kampf oben links, Abgebrochenes unten links, Fertiges unten rechts.
- Ein Feld zeigt höchstens eine Zahl, eine Fußnote, einen Ring, eine Fläche, einen Rand und eine Marke pro Ecke. Was nicht passt, steht in der Detailansicht.
- Rot ist der Rotstift für alles, was wegkommt: Verluste, Abgebrochenes und was man mit Shift zurücknimmt (erweitert am 2026-12-29 mit [[ui-orders]]). Sonst kommt es nicht vor.
- Nichts hängt allein an der Farbe.
- Nie Gesehenes ist kreuzweise schraffiert, von Zug 0 an; was die Karte dort zeigt, ist ihr Start (geändert am 2026-12-30, [[ui-map-unseen]]). Nur die Einheiten eines Gegners zeigt sie nach Zug 0 erst, wenn man sie einmal gesehen hat (2026-12-31). Wann ein Feld zuletzt gesehen wurde, sagt nur sein Zettel.

### Karte: Kanäle, Quellen, Ansichten

Pro Hexagon gibt es viel anzuzeigen, aber ein Hexagon fasst nur eine Zahl oder ein Zeichen. Deshalb legt eine Ansicht pro Kanal fest, welche Quelle ihn füllt. So gibt es keine Konflikte und keine Mischfarben.

**Kanäle eines Feldes:** Mitte (eine Zahl oder ein Wort, angestrichen mit einem Textmarker, wo eine Ansicht eine Skala zeigt), Balken (ein Kasten um die Zahl der Mitte, so lang wie der volle Vorrat, mit dem Textmarker gefüllt, soweit noch etwas da ist), Fußnote (eine zweite, kleine Zahl darunter), Ring (eine Aufteilung), Fläche (die Füllung in Besitzerfarbe), Rand (der eingerückte Umriss), Marke (ein Zeichen in einer Ecke). Dazu Pfeile zwischen den Feldern. Über der Fläche und unter allem anderen liegt die Schraffur. Sie ist kein Kanal, den eine Ansicht füllt: Sie zeigt in jeder dasselbe, wie viel man von dem Feld sieht ([[ui-map-unseen]]). Das Raster ist eine dünne gemeinsame Linie, jedes Feld zeichnet seinen Rand nach innen versetzt.

**Quellen** sind die Sachen des Spiels:

| Quelle | Mitte | Ring | Fläche | Rand | Marke |
|---|---|---|---|---|---|
| Units | Anzahl, in Besitzerfarbe | Mix nach Typ | Besitzerfarbe | – | – |
| Trainings | `+n` in Ausbildung | Mix, gestrichelt | – | – | – |
| Buildings | Anzahl | Mix nach Typ | – | Besitzerfarbe, durchgezogen | – |
| Constructions | `+n` im Bau | Mix, gestrichelt | – | gestrichelt | – |
| Matter | Restvorrat, mit Textmarker; in der Ansicht Matter im Balken, gefüllt mit dem Anteil vom Start | – | – | – | – |
| Research | – | – | – | – | Form mit ↑ |

**Ansichten.** Die erste UI hat Overview, Matter und Orders; Buildings kommt später. Die Ansicht Vision ist am 2026-12-31 gestrichen: Die Schraffur zeigt die Sicht in jeder Ansicht ([[ui-map-unseen]]). Die Ansicht Units ist am 2026-12-28 gestrichen: Ihr Ring liegt auf der Overview ([[ui-map-views]]). Eigene Kombinationen bauen nur wir beim Entwerfen, nicht die Spieler.

| Kanal | Overview | Matter | Buildings | Orders |
|---|---|---|---|---|
| Mitte | Units, sonst Matter mit Textmarker | Matter im Balken | Buildings | Trainings, sonst Constructions |
| Fußnote | Matter unter eigenen Einheiten | – | Constructions (`+n`) | – |
| Ring | Units + Trainings | – | Buildings + Constructions | Trainings, Constructions |
| Fläche | Units | – | – | – |
| Rand | Buildings, sonst Constructions | Buildings, sonst Constructions | – | Constructions |
| Marke | Research | – | – | Research |

- Die Overview ist die Ansicht Matter, über der die Einheiten liegen: Was die Einheiten nicht verdecken, ist die Matter wie dort, nur ohne den Balken, die Gebäude liegen als Rand obenauf. Der Textmarker gehört zur Zahl der Mitte: ein Strich hinter ihr, wie ein angestrichenes Wort, der nur sagt, was sie zählt, oder die Füllung ihres Balkens. Er ist nie eine Fläche, denn eine gefüllte Fläche gehört einem Spieler. Die Matter steht leiser als die Einheiten. In der Overview hat der Marker vorerst nur eine Stärke und sagt nur, dass ein Feld noch Matter hat (2026-12-21, [[ui-map-overview]]).
- Der Ring erklärt die Zahl in der Mitte und folgt deshalb ihrer Quelle. Was noch kommt, hängt als gestrichelter Abschnitt am Ring seiner Familie, das Zeichen einer Einheit ist dort hohl, wie auf dem Zettel. Die Zeichen sitzen auf dem Ring, innerhalb des Rands. Steht niemand auf einem Feld, das ausbildet, liegt der Ring um die Matter.
- Bei Gegnern zeigt die Sicht nur die Gesamtzahl. Einen Ring gibt es, wo ein Kampf die Zusammensetzung gezeigt hat, als Erinnerung.
- Research ist eine Marke, keine eigene Ansicht. Upgrades und der Vorrat an Matter gehören einem Spieler, nicht einem Feld: Sie stehen in der Leiste.
- Die eigenen Bewegungen dieses Zugs liegen als Pfeile über jeder Ansicht.
- Die Felder bleiben in jeder Ansicht an ihrem Platz, das ausgewählte Feld bleibt markiert. Bewegen geht in jeder Ansicht, mit den Spitzen am gewählten Feld und durch Ziehen ([[ui-movement]]); den Einheiten-Ring braucht es dafür nicht mehr.
- Die Ansichten wechselt man an den Klebezetteln am rechten Rand des Blocks oder mit den Tasten 1, 2 und später 3. Das Mausrad (mit einer Schwelle, Strg+Rad zoomt) ist zurückgestellt. Auf dem Handy zoomen zwei Finger.

### Befehle eingeben

Leitlinien, nach Wichtigkeit:

1. Der Routinezug ist das Maß: überall ausbilden, ein paar Einheiten ziehen. Ein Entwurf wird an einem echten Zug aus einem Replay geprüft, mit gezählten Klicks.
2. Das Häufigste geht direkt auf der Karte: Bewegen braucht kein Panel.
3. Der Vorschlag ist die übliche Menge, weniger stellt man danach ein.
4. Ein Befehl steht an einer Stelle. Die Zahl im Regler ist der Befehl; wer sie ändert, ändert den Befehl.
5. Sofort wirksam, sofort sichtbar, ein Klick zurück. Kein Modus, kein Dialog, kein OK.
6. Nichts springt. Was gerade nicht geht, ist grau mit dem Grund daneben, nicht ausgeblendet.
7. Die UI führt zum nächsten Unerledigten.
8. Jeder Weg geht mit Tastatur und mit einem Finger.

Daraus:

- Ungültiges lässt sich nicht eingeben: Die UI bietet nur an, was `Orders.Possible` erlaubt, nimmt einen Befehl, fragt neu und zeigt die neuen Grenzen. Sie prüft keine Regel selbst. Die Abgabe hat keinen Prüfschritt und scheitert nur an einem Fehler der Engine.
- Bewegungen werden jeden Zug neu eingegeben, keine stehenden Befehle. Eine Bewegung geht ein Feld weit (`MovementRange` ist für jeden Typ 1).
- Die Ansichten sind zum Lesen, das Panel zum Bestellen. Ausbilden und Bauen gehen von jeder Ansicht aus; die Ansicht bestimmt nur, welcher Abschnitt der Detailansicht offen ist.

**Bewegen** (Zeichenfläche „Moving: an arrow per army“). Neu entschieden am 2026-12-29, die Einzelheiten stehen in [[ui-movement]]:

- Ein Pfeil pro Armee. Sechs Tasten (U I / H K / N M), ein Klick auf eine Spitze am gewählten Feld oder Ziehen vom Start zum Ziel schicken alle Kämpfer los, die Dots bleiben. Von einem Feld nur mit Dots geht einer.
- Eine andere Richtung dreht den Pfeil, Shift nimmt ihn zurück. Geteilt wird auf dem Zettel, mit einer Spalte pro Pfeil.

Vorher vorgesehen und damit überholt, bis auf das Handy, das noch offen ist:

- Der Ring ist der Griff. Ziehen aus der Mitte eines Feldes nimmt alle beweglichen Kämpfer, die Dots bleiben. Ziehen an einem Ringabschnitt nimmt nur diesen Typ.
- Beim Ziehen sind die möglichen Ziele markiert (`Movement.Destinations`). Über einer neutralen Wache steht das exakte Ergebnis, bevor man loslässt.
- Am Pfeil hängt ein Etikett mit der Zusammensetzung, etwa „5▲ 4● 1■“. Das Etikett ist der Befehl. Ein Klick klappt es auf: Die Form schaltet einen Typ ein oder aus, − / + stellen eine Zahl.
- Was wegzieht, wird im Ring zu Bleistift. Der Pfeil ist so dick wie seine Armee.
- Ein zweites Ziehen vom selben Feld nimmt den Rest. So teilt man eine Armee.
- Stehen auf dem Feld nur Dots, bewegt Ziehen einen Dot, den Pionier.
- Das Etikett zurück aufs Feld ziehen oder Entf nimmt die Bewegung zurück.
- Handy: Tippen wählt ein Feld und zeigt seine Details, auch bei einem Nachbarn. Ein zweites Tippen auf das gewählte eigene Feld (oder ein Knopf) greift die Armee, dann erst setzt Tippen auf ein Ziel sie ab. Gezogen wird nicht, Ziehen verschiebt die Karte. Statt der Ringabschnitte gibt es Knöpfe pro Typ im Panel.

**Ausbilden und Bauen** (Zeichenfläche „Orders on the slip“). Neu entschieden am 2026-12-28, die Einzelheiten stehen in [[ui-orders]]:

- Eine Leiste mit einem Zeichen pro Typ und seinem Preis. Ein Klick oder eine Taste bestellt eins, ein Klick auf das Bestellte nimmt es zurück.
- Die Tasten liegen wie die Zeichen: Q W E R bilden aus, A S D F G bauen, Shift nimmt zurück, die Leertaste springt zum nächsten Feld.

Vorher vorgesehen und damit überholt:

- Eine Zeile pro Typ mit − / +, der Zahl und „max n“, dazu Preis und Dauer. Eine bestellte Zahl ist Bleistift.
- Ein Tipper bestellt die übliche Menge: „Same as last turn“ oder „All to max“, jeweils begrenzt durch `Orders.Possible`.
- Bauen sieht aus wie Ausbilden: dieselben Zeilen am selben Platz.

**Forschen:** Ein Upgrade gehört dem Spieler und beginnt deshalb in der Leiste: Upgrade wählen, die Karte markiert die Felder, die es halten können (ein Dot auf dem Feld), eines antippen. Derselbe Befehl geht auch vom Abschnitt Research eines Feldes aus.

### Detailansicht und Leiste

- Ein Klick oder Tippen auf ein Feld öffnet alles dazu in einem Panel, auf dem Handy von unten. Es ist nach denselben Quellen gegliedert wie die Karte: Units, Trainings, Buildings, Constructions, Matter, Research. Leere fehlen. Der Abschnitt der aktiven Ansicht ist offen, mit seiner Familie; die anderen zeigen eine Zeile.
- Kopfzeile: wessen Feld, Sichtbarkeit, Alter des Wissens. Auf dem Handy ist das die Zeile, die das halb offene Panel zeigt.
- Was nur die Detailansicht zeigt: bei Matter Abbau und Reichweite in Zügen (die Auslastung steht schon auf dem kleinen Zettel, [[ui-field-harvest]]); bei Buildings freie Plätze (`Occupancy`); den letzten Kampf auf dem Feld aus dem `FightReport`.
- Auf einem Feld eines Gegners gibt es nichts zu bestellen, nur Wissen mit seinem Alter und die Wegdauer der eigenen Armee (`Movement.Turns`). Auf einer neutralen Wache steht das Ergebnis der Bewegung dieses Zugs (`Combat.Fight`).
- Die Leiste zeigt die Wirkung der Befehle dieses Zugs, nicht nur den Stand: Matter jetzt, nach den Befehlen und das Einkommen, etwa `760 → 160 (+38)` (`Costs.Budget`, `Harvest.Forecast`); den Platz (`Costs.Budget`, für einen späteren Zug `Outlook.At`); die laufende Forschung; den Zug und das Abgeben.
- „To do“ in der Leiste zählt die Felder, auf denen noch etwas offen ist (freier Ausbildungsplatz, unbewegte Armee, freier Dot). Eine Taste springt zum nächsten: die Leertaste ([[ui-orders]]).

### Ablauf eines Zugs

- Ein Zug ist eine Seite auf einem Zeitstrahl, keine Folge von Schritten. Jede Seite zeigt den Stand zu Beginn des Zugs, was im Zug davor geschah, und die eigenen Befehle des Zugs. Nur die letzte Seite ist änderbar; nach dem Abgeben wartet sie als „abgegeben“ auf den Gegner, dann kommt die nächste.
- Vorbild ist das Kriegsspiel des 19. Jahrhunderts: Die Spieler schreiben ihre Befehle gleichzeitig auf, ein Schiedsrichter wertet aus, jeder bekommt nur den Bericht über das, was er sehen kann.
- Eine neue Seite öffnet sich mit dem Report aus dem Ausschnitt des Spielers (`PlayerTurnReport`): Kämpfe zuerst, dann Abgebrochenes und Verlorenes, Fertiges, Einkommen und was neu gesehen oder nicht mehr gesehen wird. Das Letzte folgt aus dem Unterschied zweier `Knowledge`. Der Report und jeder Kampf bleiben erreichbar, auch in alten Zügen.
- Auf der Karte liegen die Spuren des letzten Zugs in Tinte: die eigenen Pfeile, dazu die Marken für Kampf, Fertiges und Abgebrochenes. Eine Bewegung des Gegners ist kein Ereignis: Man sieht nur, wo seine Einheiten jetzt stehen.
- Ein Kampf öffnet ein eigenes Panel: die Armeen vorher und nachher, dann das Warum in den Phasen von `Combat.Duel` (Konter, dann Stärke) und die gezeigten Upgrades. Gegen eine Wache steht die Prognose neben dem Ergebnis.
- Die Abgabe ist endgültig, ohne Rückfrage. Die Leiste zeigt vorher, was ungenutzt bleibt. Vorschlag vom 2026-12-29: Solange noch jemand fehlt, lässt sie sich zurücknehmen ([[ui-waiting]]).
- Der Bot rechnet ab Zugbeginn und ist meist fertig; sonst darf man solange zurückblättern.

### Replay-Viewer

- Ein eigener Bildschirm aus den Komponenten des Spiels (Karte, Ansichten, Detailansicht, Kampf-Panel, Report), ohne Eingabe, mit dem Zeitstrahl und der Wahl der Perspektive: voller Zustand oder die Sicht eines Sitzes.
- Während des Spiels ist er der Rückblick: festgelegt auf den eigenen Sitz, nur die Seiten bis zur aktuellen. Der Spielbildschirm ist dieser Viewer plus Planen.
- Im Spiel hebt der Client seine Sichten auf, oder die Sitz-Verbindung liefert die Sicht eines alten Zugs. Nachrechnen kann er sie nicht: Die Befehle des Gegners sind geheim, und die UI kennt nur die Sitz-Verbindung. Erst nach dem Spielende wird aus Settings und Befehlen aller Sitze nachgerechnet (`FogOfWar`, `Knowledge.After`).
- Nach dem Spielende ist alles offen: voller Zustand, alle Sitze, die Befehle des Gegners, Metadaten (Bots, Seeds, Karte, Ergebnis), später Analysen wie die Bilanz der Matter (`Ledger`) und Zugbewertungen ([[state-evaluation]]).
- Bot gegen Bot zum Zuschauen ist derselbe Viewer, live.

## Offen

Blockiert den ersten spielbaren Durchstich:

- Ein Spiel anlegen: Karte, Bot, Sitz, Seed. Für den Anfang reichen Vorgaben und ein Knopf.
- Umgang mit Engine-Fehlern: Eine Exception aus `Game.PlayTurn` oder einer Funktion, die die UI fragt, darf die Sitzung nicht beenden und keine eingegebenen Befehle verlieren. Überholt durch [[games-coordinator]]: `Game.PlayTurn` gibt es nicht mehr, gemeint ist `Game.Submit`.
- Reicht die Rechenleistung im Browser? Ein Versuch, wie lange der Regelbot und die Kampfprognose in WebAssembly brauchen (Desktop und Handy). Dazu gehört das Fortsetzen nach einem Reload: Ein Bot hält sein Wissen selbst und muss dafür durch alle Züge neu gespielt werden.

Blockiert ihn nicht:

- Die Form des Zeitstrahls: Gezeichnet ist ein Streifen mit einem Kästchen pro Zug und Marken. Das Daumenkino und ein Partieformular wie im Schach bleiben Alternativen; wie man zur letzten Seite zurückspringt.
- Ob „Submit“ und „Next“ auf dem Handy nach unten unter den Daumen gehören.
- Die Tastatur fürs Abgeben. Entschieden am 2026-12-29: Enter, einmal gedrückt, mit einer kurzen Sperre nach dem Abgeben ([[ui-table-chess-clock]]).
- Ob der Report nur offen ist, wenn etwas geschah (Kampf, Verlust, Abbruch), und sonst eine Zeile bleibt.
- Ob die Spuren des letzten Zugs beim Planen blass liegen bleiben oder nur zu sehen sind, solange der Report offen ist. Alte und neue eigene Pfeile liegen oft auf derselben Kante.
- Was die übliche Menge beim Bauen ist. Bei der Ausbildung ist es das Maximum oder dasselbe wie im letzten Zug.
- Der Replay-Viewer nach dem Spielende im Einzelnen: welche Metadaten, welche Analysen, wie die Perspektive gewechselt wird.
- Wie der Replay-Viewer die Wahl der Perspektive zeigt.
- Ob große Karten eine Mini-Navigation brauchen.
- Ob die Stifte bei vier Spielern am Bildschirm sicher zu unterscheiden sind.
- Phasen und Lobby, wahrscheinlich später.
- Was mit gespeicherten Spielen geschieht, wenn sich die Regeln ändern.

## Nächste Schritte

Das Konzept ist abgeschlossen. Die Umsetzung und ihre Reihenfolge stehen in [[ui]], Abschnitt „Umsetzung“. Die offenen Punkte oben werden an den Umsetzungs-Items entschieden, die sie betreffen.

## Ideen

Exploratives Nachdenken aus mehreren Gesprächen, nichts davon ist festgelegt.

### Wo was läuft

Logisch ist es immer Client und Server. Wo der Server physisch läuft, hängt von der Spielart ab, und damit auch, wer die Rechenleistung bezahlt:

- PvP: Der Koordinator läuft auf dem Server und kennt als Einziger den vollen Zustand. Ein Client bekommt nur die Sicht seines Sitzes (`PlayerGameState`) und gibt Befehle ab. So kann niemand schummeln.
- Gegen einen Bot, Hot-Seat, Replays: Der Koordinator darf beim Spieler laufen. Sein Gerät rechnet, der Server rechnet nichts.
- Ein Bot ist auch hier ein Client: Er bekommt nur die Sicht seines Sitzes. Die logische Trennung bleibt also auch lokal. Dann kann die UI nichts zeigen, was der Spieler nicht weiß, und es gibt eine UI für alle Spielarten.
- Die Spielarten in dieser Reihenfolge: Mensch gegen Bot, Bot gegen Bot zum Zuschauen, Hot-Seat (braucht einen Bildschirm zum Übergeben), Netzwerk.

### Technik

- Wieder Blazor, diesmal mit Aspire. Blazor Server führt allen Code auf dem Server aus, auch jedes Bot-Spiel, und jeder Klick geht über die Leitung. Das passt nicht dazu, dass ein Spiel gegen den Bot beim Spieler laufen soll.
- Eher Blazor WebAssembly als Client: UI, Core, Bots und der Koordinator für Bot-Spiele laufen im Browser, auf Desktop und Handy, als PWA auch installierbar. Ein ASP.NET-Server liefert die App aus und koordiniert PvP, später kommen Login und Datenbank dazu. Ohne Prerendering.
- Der Preis: Im Browser rechnet .NET langsamer und auf einem Thread. Blazor WebAssembly unterstützt auch in .NET 11 keine Threads (`WasmEnableThreads` ist ein Schalter der Runtime, nicht von Blazor; nachgesehen am 2026-12-15, ohne ausdrückliche Aussage in den Release Notes). „Im Hintergrund rechnen“ heißt deshalb: in einem Web Worker mit einer zweiten .NET-Runtime, die per Nachrichten mit der UI spricht (Template `blazorwebworker`). Das passt zur Sitz-Verbindung, die Nachrichten sind die DTOs. Für den Regelbot braucht es das vermutlich nicht, für [[search-bot]] schon. Entschieden am 2026-12-30: Der Tisch wartet auf jeden Bot gleich, und der Worker rechnet dann für alle ([[ui-bot-worker]]). Ein Bot, der zu schwer für den Browser ist, rechnet über die Sitz-Verbindung auf dem Server.
- Später eventuell eine Desktop-App (Blazor Hybrid) mit denselben Komponenten und vollem .NET.
- Ein Bot ist abbrechbar, die UI bleibt bedienbar und zeigt, dass er rechnet. Er kann zu Beginn des Zugs losrechnen: Die Züge sind gleichzeitig.
- Die Stärke eines Bots wird in Rechenschritten festgelegt, nicht in Zeit, mit einer Zeitgrenze als Notbremse. Ein Budget in Zeit machte ihn auf dem Handy schwächer.
- Aspire startet lokal Server und Client zusammen und bringt das Dashboard. Ob Aspire `net11.0` unterstützt, ist zu prüfen.
- Ein erster Commit als Gerüst: die Projekte unten mit ihren Verweisen, ein Hello World, das Core-Code im Browser ausführt (etwa eine Karte aus `MapGenerator` erzeugen), ein trivialer Test. Er zeigt früh, ob .NET 11, Aspire, WebAssembly und `Directory.Build.props` zusammenpassen.
- Alle Ansichten einmal als SVG zeichnen und nur per CSS wechseln. Die Wackligkeit der Linien wird einmal pro Feld mit festem Seed erzeugt. Kein SVG-Filter pro Element.
- Im Browser wird ein Tab im Hintergrund angehalten. Ein Bot-Spiel muss das überstehen.

### Spiel, Sitze, Ablage

- Ein Spiel wird als Settings plus Befehle aller Züge gespeichert, jeder Zustand wird nachgerechnet. Die Settings werden komplett mitgespeichert, dazu die Engine-Version. Replay, Zeitreise, Export und später [[game-persistence]] folgen daraus. Ein Replay braucht die Bots nicht; ein laufendes Spiel fortzusetzen schon.
- Jedes Spiel wird gespeichert, auch gegen Bots. Zuerst im Arbeitsspeicher, bald im Browser, damit ein Reload kein Spiel beendet (Spiel-ID in der URL); eine Datenbank auf dem Server erst mit Accounts und PvP. Dazu das Ergebnis, damit die Liste ein Spiel auch dann zeigt, wenn es zu einer neueren Engine nicht mehr passt.
- Der Speicher im Arbeitsspeicher legt die serialisierte Form ab, nicht die Objekte, und baut beim Laden neu. So verhält er sich wie später die Datenbank. Achtung: Records vergleichen ein `ImmutableDictionary` über die Referenz, zwei neu gebaute, inhaltlich gleiche Zustände sind also nicht `==`.
- Ein Spiel hat eine ID, verglichen wird über ID und Zugnummer. Gespeichert wird nur angehängt. Das laufende Spiel hält der Koordinator, der Speicher ist nur Ablage. Eine gemeinsame Testsuite läuft gegen jede Implementierung des Speichers. Überholt durch [[games-coordinator]]: Das laufende Spiel hält `Game` im Core.
- Der Core kennt keine Benutzer. Ein Spiel hat Sitze: Spieler-ID → Bot (Name, Seed), lokaler Spieler oder später ein Benutzer.
- Ein Spiel hat Phasen: Lobby, später ein Draft der Start-Upgrades ([[upgrade-draft]]), dann die Züge. Die Regeln des Drafts wären Spielregeln und gehörten in den Core.
- Ein Koordinator pro Spiel sammelt die Abgaben, löst über `Game.PlayTurn` auf und benachrichtigt die Sitze. Überholt durch [[games-coordinator]]: Es gibt keinen Koordinator. `Game` im Core sammelt die Abgaben und löst auf; wer das Spiel hält, benachrichtigt die Sitze ([[ui-first-game]]).
- `Match.Play` baut auf dem Koordinator auf, damit es nur eine Spielschleife gibt. Weil `Games` auf `Bots` aufbaut, zieht `Match` dann nach `Games`, und das Lab verweist auf `Games`. Erst wenn es den Koordinator gibt. Überholt durch [[games-coordinator]]: `Match.Play` baut auf `Game` auf und bleibt in `Bots`.
- Die UI und die Bots kennen nur eine Sitz-Verbindung (Sicht holen, Befehle abgeben, Benachrichtigung bei neuem Zug), nie den Koordinator. Sie gibt es im Prozess und übers Netz. Überholt durch [[games-coordinator]]: An die Stelle des Koordinators tritt, wer das `Game` hält.
- Gespeichert und übertragen wird über eigene DTOs, nicht über die Core-Typen.

### Projekte und Muster

- Projekte: `Core` ← `Bots` ← `Games` (neu: Spiel, Sitze, Phasen, Koordinator, Sitz-Verbindung, Ablage, DTOs) ← `Web` (Server) und `Web.Client` (WebAssembly), dazu `AppHost` und `ServiceDefaults` von Aspire. Die nicht eingecheckten Reste der alten UI unter `Source/` (`Simulturn.AI`, `.AppHost`, `.Runner`, `.Web`, nur `bin`/`obj`) werden vorher gelöscht.
- `Games` bleibt reines .NET ohne ASP.NET, Dateisystem oder Annahmen über Threads, damit es auf dem Server und im Browser läuft.
- Feature-Folders in der UI. Kein MediatR, kein Clean Architecture.
- Für den Zustand der UI eher MVU ohne Bibliothek: ein `record` als UI-Zustand, ein `union` als Nachrichten, eine reine Funktion `Update`. Komponenten zeigen nur an und schicken Nachrichten. Für die Befehle eines Zugs nicht nötig, sie liegen auf seinem Blatt (seit [[ui-orders]]).
- Quellen und Ansichten als reine Funktionen von Sicht und Wissen auf die Kanäle eines Feldes.
- Tests: der Hauptteil in einem `Games.Test`, dazu Tests der UI-Logik (`Update`, Ansichten, Hex-Geometrie), wenige Komponententests mit bUnit, kein End-to-End.

### Eingabe

- Ein skizzierter Weg: einen längeren Pfad ziehen; bestellt wird nur der erste Schritt, der Rest bleibt als Bleistiftskizze und wird nächsten Zug als Ein-Klick-Vorschlag angeboten. Rein im Client, kein stehender Befehl.
- Ein Rechner für später: Der Spieler trägt seine eigene Annahme ein („was, wenn dort 5 Squares stehen?“), die Engine rechnet. Die Annahme kommt vom Spieler, die Rechnung von der Regel.
- Ein langer Druck auf einen Ringabschnitt nimmt nur eine Einheit.
- Mit menschlichen Gegnern vielleicht eine Schachuhr.

### Der Zug als Seite im Notizblock

Das Spiel kommt von einem Spiel, das im Unterricht auf einem Block gespielt wurde. Jede Idee muss in unter einer Sekunde lesbar sein und darf keinen Klick mehr kosten.

- Abgeben ist Umblättern (kurz, unter `prefers-reduced-motion` aus). Auf der neuen Seite scheint die alte durch.
- Abgeben durch doppeltes Unterstreichen, wie ein Ergebnis in der Schule: Knopf oder Enter halten, dabei zieht sich ein Strich zweimal unter die Zugnummer.
- Der Report als Randnotizen am roten Rand, auf Höhe ihres Feldes; ein Kampf als kleine Notiz wie „5▲ 2● 1■ → 5▲“.
- Daumenkino als eine Form des Zeitstrahls: unten rechts die Kanten der Seiten, Ziehen an der Ecke blättert.
- Eselsohr als Lesezeichen auf dem Zeitstrahl: automatisch bei großen Kämpfen, von Hand für eigene.
- Die Ansichten als Folien wie auf dem Overheadprojektor: Das Blatt mit der Karte bleibt liegen, eine Ansicht ist eine Folie darüber.
- Im Replay passt die Korrektur, die im Spiel nicht passt: Analysen und Bewertungen als Randbemerkungen eines Lehrers, in einer eigenen Farbe.
- Eher später: die Zugnummer im Feld „Datum“ oben rechts, die Matter als schriftliche Rechnung am Rand, Kritzeleien während des Wartens.

### Geräte

- Die Karten sind heute klein (Standard `Radius = 3`, 7 Hexagone Durchmesser) und passen auch hochkant aufs Handy. Wenn sie wachsen, hilft ein semantischer Zoom: weit weg zeigt ein Feld nur die Farbe, nah die Zahl, ganz nah die Formen.

## Beobachtungen aus der alten UI

Zeitreise durch die Zughistorie, Debug-Export des Zustands und die Anzeige der durch Kämpfe aufgedeckten Gegnerarmeen waren beim Testen nützlich. Der Rest wurde ohne Konzept gebaut und ist keine Grundlage.

## Ergebnis

Ein Konzept-Dokument und daraus abgeleitete Umsetzungs-Items unter [[ui]].
