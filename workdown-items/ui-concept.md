---
id: ui-concept
title: UI-Konzept erarbeiten
status: todo
created: 2026-10-14
updated: 2026-12-14
parent: ui
---
## Ziel

Grundsätzliche Planung der neuen UI, bevor Umsetzungs-Items angelegt werden. Der alte Blazor-Ansatz aus `archive/add-web-ui` wird nicht fortgeführt.

## Feststehend

Am 2026-11-14 festgelegt:

- Die erste UI dient dazu, zu testen, wie sich das Spiel anfühlt.
- Sie hält alles im Speicher. [[game-persistence]] ist keine Voraussetzung.
- Vor der UI müssen das Spielprinzip und die Grundlagen stehen, auch das, was die UI von der Engine abfragt: [[upgrade-concept]] und [[engine-rules-for-clients]]. Gegner, gegen die sich ein Spiel lohnt, behandelt [[ai-opponents-too-weak]]. Alle drei sind erledigt, ebenso die Engine-Funktionen, die die UI braucht und nicht nachbauen darf ([[combat-forecast-core]], [[movement-range]], [[turn-report]], [[map-generator-and-default-settings]]).

Am 2026-12-14 festgelegt:

- Die erste UI ist der Anfang dessen, was später veröffentlicht wird: ein Spiel gegen den Regelbot mit Fog of War. Was beim Testen hilft, fällt dabei ab: nach dem Spielende ist alles offen (Replay mit vollem Zustand), Bot gegen Bot zum Zuschauen ist der Gott-Modus, der Export des Zustands eine Entwicklerfunktion.
- Kein Netzwerk und kein User Management für den Anfang. Vorbereitet ist das schon dadurch, dass die UI nur die Sitz-Verbindung kennt.
- [[search-bot]] ist keine Voraussetzung, die erste UI spielt gegen den Regelbot.
- Zuerst ein Speicher im Arbeitsspeicher hinter einer Schnittstelle, später eine Datenbank dahinter.
- Die Sprache der UI ist Englisch, ohne Infrastruktur für Übersetzungen.
- Keine Komponentenbibliothek, eigenes CSS. Die Karte ist ohnehin eigene SVG-Arbeit, eine Bibliothek bringt einen fremden Look, mehr Download im WebAssembly-Client und Komponenten mit eigenem Zustand, die sich mit MVU reiben. Regler sind native `<input type="range">`.
- Auf dem Desktop wechselt das Mausrad die Ansichten der Karte, Strg+Rad zoomt (Browser melden ein Pinch auf dem Trackpad genauso). Auf dem Handy zoomen zwei Finger.
- Die Umsetzungs-Items entstehen am Ende dieses Items. Sie sind nicht in Stein gemeißelt: Was die Umsetzung der ersten zeigt, darf die späteren ändern.
- Der Stil ist Bleistift auf Papier, Lesbarkeit geht vor Charme (siehe Ideen, Stil).
- Die Karte wird nach Kanälen, Quellen und Ansichten gezeichnet (siehe Ideen, Karte): Ein Feld hat Kanäle, eine Quelle ist eine Sache des Spiels, eine Ansicht legt pro Kanal eine Quelle fest, wahlweise mit Rückfall.
- Die erste UI hat die Ansichten Overview, Matter, Units und Orders; Buildings, Vision und Threat kommen später. Eigene Kombinationen bauen nur wir beim Entwerfen, nicht die Spieler.
- Was noch kommt (Ausbildung, Bau), hängt als eigener gestrichelter Abschnitt am Ring seiner Familie, so lang wie seine Anzahl.
- Research ist eine Marke, keine eigene Ansicht.
- Die eigenen Bewegungen dieses Zugs sind ein Overlay über jeder Ansicht, keine Quelle; in der Historie zeigen Pfeile die Bewegungen des letzten Zugs in Tinte.
- Ein Klick auf ein Feld öffnet die Detailansicht, gegliedert nach denselben Quellen wie die Karte; Befehle werden dort eingegeben, im Abschnitt dessen, worauf sie wirken (siehe Ideen, Detailansicht).
- Ein Zug hat vier Schritte: 0 sehen, was im letzten Zug geschah, 1 planen, 2 abgeben, 3 warten (siehe Ideen, Ablauf eines Zugs). Schritt 0 zeigt die Kämpfe zuerst.
- Die Abgabe ist endgültig, ohne Rückfrage; die Leiste zeigt vorher, was ungenutzt bleibt.
- Bewegungen werden jeden Zug neu eingegeben, keine stehenden Befehle. Eine Bewegung geht ein Feld weit (`MovementRange` ist für jeden Typ 1).

## Offen

- Ein Spiel anlegen: Karte, Bot, Sitz, Seed.
- Historie und Replay: wie man durch die Züge navigiert.
- Die Detailansicht im Einzelnen (siehe Ideen): ob immer nur ein Abschnitt offen ist, ob die Steuerung der Befehle in den Abschnitten steht oder in einem eigenen Modus, ob die Prognose eines Kampfes ein Balken bleibt oder die Verteilung zeigt, wo das Panel auf dem Desktop steht.
- Umgang mit Engine-Fehlern: Eine Exception aus `Game.PlayTurn` oder einer Funktion, die die UI fragt, darf die Sitzung nicht beenden und keine eingegebenen Orders verlieren.
- Phasen und Lobby, wahrscheinlich später.
- Wie die Ansichten auf dem Handy gewechselt werden (Leiste mit Icons unten? Wischen beißt sich mit dem Verschieben der Karte) und ob große Karten eine Mini-Navigation brauchen.
- Ob es eine Fußnote als siebten Kanal braucht, damit man etwa auf Matter noch sieht, wo eine Wache steht. Eher ja.
- Ob Threat eine Kurzform bekommt, etwa eine Marke, wo die Bedrohung die eigene Armee übersteigt. Eher später.
- Ob Tinte und Bleistift auf der Karte deutlich genug sind oder nur die Seitenleiste neu und laufend trennt. Erst am echten Bildschirm entscheiden.
- Was mit gespeicherten Spielen geschieht, wenn sich die Regeln ändern.
- Reicht die Rechenleistung im Browser für die Bots? Ein kleiner Versuch, wie lange der Regelbot in WebAssembly pro Zug braucht (Desktop und Handy), würde das klären.

## Nächste Schritte

Stand 2026-12-14, in dieser Reihenfolge:

1. Eine zweite Fassung der Zeichenfläche „Turn“ mit dem Notizblock (Seite mit durchscheinender Vorseite, Randnotizen, Rotstift, doppeltes Unterstreichen) neben die erste stellen, vergleichen und die Tastatur fürs Abgeben festlegen.
2. Historie und Replay (Daumenkino, Eselsohr, siehe Notizblock): durch die Züge blättern, die Karte zeigt den Stand von damals, Pfeile in Tinte; nach dem Spielende alles offen. Schritt 0 eines Zugs ist schon ein Blick in die Historie, das Replay baut darauf auf.
3. Ein Spiel anlegen: Karte, Bot, Sitz, Seed optional.
4. Umgang mit Engine-Fehlern.
5. Die Umsetzungs-Items unter [[ui]] ableiten und dieses Item abschließen.

Unabhängig davon und jederzeit einschiebbar: das Gerüst als erster Commit (siehe Ideen, Technik) auf einem eigenen Branch, dazu die Messung, wie lange der Regelbot in WebAssembly pro Zug braucht.

## Ideen

Stand 2026-12-12 und 2026-12-14, aus mehreren Gesprächen. Exploratives Nachdenken, nichts davon ist festgelegt.

### Wo was läuft

Logisch ist es immer Client und Server. Wo der Server physisch läuft, hängt von der Spielart ab, und damit auch, wer die Rechenleistung bezahlt:

- PvP: Der Koordinator läuft auf dem Server und kennt als Einziger den vollen Zustand. Ein Client bekommt nur die Sicht seines Sitzes (`PlayerGameState`) und gibt Befehle ab. So kann niemand schummeln, und das Spiel ist schwerer zu hacken.
- Gegen einen Bot, Hot-Seat, Replays: Der Koordinator darf beim Spieler laufen. Sein Gerät rechnet, der Server rechnet nichts.
- Ein Bot ist auch hier ein Client: Er bekommt nur die Sicht seines Sitzes. Die logische Trennung bleibt also auch lokal. Dann kann die UI nichts zeigen, was der Spieler nicht weiß, und es gibt eine UI für alle Spielarten.
- Nach dem Spielende darf alles offen sein (Replay mit vollem Zustand), ebenso in Spielen ohne Menschen auf beiden Seiten (Gott-Modus).
- Die Spielarten in dieser Reihenfolge: Mensch gegen Bot, Bot gegen Bot zum Zuschauen, Hot-Seat (braucht einen Bildschirm zum Übergeben, damit der andere nichts sieht), Netzwerk.

### Technik

- Wieder Blazor, diesmal mit Aspire. Die alte UI lief als Blazor im Server-Modus mit MudBlazor und einer Karte aus SVG, ohne Aspire.
- Blazor Server führt allen Code auf dem Server aus, auch jedes Bot-Spiel, und jeder Klick geht über die Leitung. Das passt nicht dazu, dass ein Spiel gegen den Bot beim Spieler laufen soll. Die erste Idee vom 2026-12-12 (Server-Modus, damit Bots auf allen Kernen rechnen) ist damit eher verworfen.
- Eher Blazor WebAssembly als Client: UI, Core, Bots und der Koordinator für Bot-Spiele laufen im Browser, auf Desktop und Handy, als PWA auch installierbar. Ein ASP.NET-Server liefert die App aus und koordiniert PvP, später kommen Login und Datenbank dazu. Ohne Prerendering, weil das Spiel im Browser lebt.
- Der Preis: Im Browser rechnet .NET langsamer und praktisch auf einem Kern, auf dem Handy noch langsamer. Für den Regelbot ist das vermutlich egal, für [[search-bot]] nicht. Ein Bot, der zu schwer für den Browser ist, rechnet über die Sitz-Verbindung auf dem Server.
- Später eventuell eine Desktop-App (Blazor Hybrid) mit denselben Komponenten und vollem .NET, für Bots, die viel rechnen.
- Ein Bot rechnet im Hintergrund und ist abbrechbar, die UI bleibt bedienbar und zeigt, dass er rechnet. Er kann zu Beginn des Zugs losrechnen: Die Züge sind gleichzeitig, er rechnet, während der Mensch nachdenkt.
- Die Stärke eines Bots wird in Rechenschritten festgelegt (Iterationen, Simulationen), nicht in Zeit, mit einer Zeitgrenze als Notbremse. Ein Budget in Zeit machte ihn auf dem Handy schwächer als auf dem Desktop.
- Aspire startet lokal Server und Client zusammen und bringt das Dashboard, zum Beispiel die Rechenzeit eines Bots pro Zug. ServiceDefaults (Teil der Aspire-Vorlage) richtet Telemetrie und Health Checks ein.
- Ein erster Commit als Gerüst: die Projekte unten mit ihren Verweisen, ein Hello World, das Core-Code im Browser ausführt (etwa eine Karte aus `MapGenerator` erzeugen), ein trivialer Test. Er zeigt früh, ob .NET 11, Aspire, WebAssembly und `Directory.Build.props` zusammenpassen. Ob Aspire `net11.0` schon unterstützt, ist zu prüfen.

### Spiel, Sitze, Ablage

- Ein Spiel wird als Settings plus Befehle aller Züge gespeichert, jeder Zustand wird nachgerechnet. Die Settings werden komplett mitgespeichert, dazu die Engine-Version, denn die Regeln ändern sich noch. Replay, Zeitreise, Export und später [[game-persistence]] folgen daraus. Ein Replay braucht die Bots nicht, die Befehle aller Sitze sind gespeichert.
- Das ist klein, deshalb wird jedes Spiel gespeichert, auch gegen Bots, wie bei Lichess. Zuerst im Arbeitsspeicher, bald im Browser, damit ein Reload kein Spiel beendet (Spiel-ID in der URL); eine Datenbank auf dem Server erst mit Accounts und PvP. Dazu das Ergebnis, damit die Liste ein Spiel auch dann zeigt, wenn es zu einer neueren Engine nicht mehr passt.
- Der Speicher im Arbeitsspeicher legt die serialisierte Form ab, nicht die Objekte, und baut beim Laden neu. So verhält er sich wie später die Datenbank: Niemand kann sich darauf verlassen, dieselbe Instanz zurückzubekommen, sie nach dem Speichern zu ändern oder Instanzen zu vergleichen. Die Abbildung auf die DTOs ist damit vom ersten Tag an getestet. Achtung: Records vergleichen ein `ImmutableDictionary` über die Referenz, zwei neu gebaute, inhaltlich gleiche Zustände sind also nicht `==`.
- Ein Spiel hat eine ID, verglichen wird über ID und Zugnummer. Gespeichert wird nur angehängt, pro Zug die Befehle aller Sitze. Das laufende Spiel hält der Koordinator als lebendes Objekt, der Speicher ist nur Ablage. Eine gemeinsame Testsuite läuft gegen jede Implementierung des Speichers.
- Der Core kennt keine Benutzer. Ein Spiel hat Sitze: Spieler-ID → Bot (Name, Seed), lokaler Spieler oder später ein Benutzer. Ein User Management kommt erst mit PvP.
- Ein Spiel hat Phasen: Lobby (Sitze besetzen), später ein Draft der Start-Upgrades ([[upgrade-draft]], Ergebnis in `GameSettings.StartUpgrades`), dann die Züge. Die Regeln des Drafts wären Spielregeln und gehörten in den Core.
- Ein Koordinator pro Spiel sammelt die Abgaben, löst über `Game.PlayTurn` auf, benachrichtigt die Sitze und verarbeitet die Abgaben eines Spiels nacheinander.
- `Match.Play` baut auf dem Koordinator auf, damit es nur eine Spielschleife gibt. Weil `Games` auf `Bots` aufbaut, zieht `Match` dann nach `Games`, und das Lab verweist auf `Games`. Erst wenn es den Koordinator gibt, nicht schon im Gerüst.
- Die UI und die Bots kennen nur eine Sitz-Verbindung (Sicht holen, Befehle abgeben, Benachrichtigung bei neuem Zug), nie den Koordinator. Sie gibt es im Prozess und übers Netz.
- Gespeichert und übertragen wird über eigene DTOs, nicht über die Core-Typen.

### Projekte und Muster

- Projekte: `Core` ← `Bots` ← `Games` (neu: Spiel, Sitze, Phasen, Koordinator, Sitz-Verbindung, Ablage, DTOs) ← `Web` (Server) und `Web.Client` (WebAssembly), dazu `AppHost` und `ServiceDefaults` von Aspire. Jedes Projekt ist eine Grenze für Abhängigkeiten. Die nicht eingecheckten Reste der alten UI unter `Source/` (`Simulturn.AI`, `.AppHost`, `.Runner`, `.Web`, nur `bin`/`obj`) werden vorher gelöscht.
- `Games` bleibt reines .NET ohne ASP.NET, Dateisystem oder Annahmen über Threads, damit es auf dem Server und im Browser läuft.
- Feature-Folders in der UI (etwa NewGame, Board mit den Ansichten, Orders, Turn, Report, History). Kein MediatR, kein Clean Architecture: die Schichten gibt es mit Core und Bots schon.
- Für den Zustand der UI eher MVU ohne Bibliothek: ein `record` als UI-Zustand, ein `union` als Nachrichten, eine reine Funktion `Update`. Das passt zum Stil des Cores. Komponenten zeigen nur an und schicken Nachrichten. MVVM wäre die vertrautere Alternative, Fluxor bringt zu viel Zeremonie.
- Quellen und Ansichten als reine Funktionen von Sicht und Wissen auf die Kanäle eines Feldes. Was Regel oder Wissen ist, gehört nach `Engine` oder `Assessment`, was Vermutung ist (etwa die Bedrohung durch ungesehene Einheiten), bleibt im Client.
- Tests: der Hauptteil in einem `Games.Test` (Koordinator, Sitze, Phasen, Sichtgrenzen, Replay, Speicher), dazu Tests der UI-Logik (`Update`, Ansichten, Hex-Geometrie), wenige Komponententests mit bUnit, kein End-to-End. Die Teststrategie bekäme eine Schicht dafür.

### Geräte

- Desktop zuerst, das Handy aber nicht verbauen: Bedienung per Touch und ein responsives Layout von Anfang an mitdenken. Kein Hover für wichtige Information, Zoom per Pinch, die Seitenleiste auf dem Handy als Panel von unten, Befehle über Schaltflächen und Regler.
- Die Karten sind heute klein (Standard `Radius = 3`, 7 Hexagone Durchmesser) und passen auch hochkant aufs Handy. Sie können wachsen; dann hilft ein semantischer Zoom: weit weg zeigt ein Feld nur die Farbe, nah die Zahl, ganz nah die Formen.
- Im Browser wird ein Tab im Hintergrund angehalten. Ein Bot-Spiel muss das überstehen.

### Stil: Bleistift auf Papier

Das Spiel kommt von einem Spiel, das im Unterricht auf einem Block gespielt wurde, nur ohne Felder. Ein Stil wie mit Bleistift auf Papier gezeichnet gibt der UI eine eigene Identität, und die Formen der Einheiten sind genau das, was man auf Papier zeichnet.

- Hintergrund Karo- oder Blockpapier, das Hex-Raster dünn mit Bleistift. Dark Mode als Kreide auf der Tafel.
- Die Spieler als zwei Stifte, auch für Farbenblinde unterscheidbar (etwa blauer Kuli und orangefarbener Buntstift), neutral Graphit-Violett.
- Tinte ist Tatsache (der Zustand, was man gesehen hat, laufende Aufträge), Bleistift ist noch keine Tatsache (die eigenen Befehle dieses Zugs, solange sie änderbar sind, und Schätzungen). Unabhängig davon ist durchgezogen fertig und gestrichelt unterwegs: Ein laufender Bau ist Tinte, gestrichelt. Der Bleistift bleibt in der Farbe des Spielers, heller und mit doppeltem, versetztem Strich.
- Unsicherheit als Schraffur, altes Wissen verblasst, nie Gesehenes leeres Papier, Schätzungen mit `~` oder `≤`.
- Die Ansichten als Folien, wie auf dem Overheadprojektor: Das Blatt mit der Karte bleibt liegen, eine Ansicht ist eine Folie darüber, mit Textmarker beschriftet. Der Textmarker ist die Farbskala einer Fläche. Der Übergang beim Wechsel muss sich gut anfühlen und kommt später.
- Lesbarkeit geht vor: Zahlen in einer Handschrift mit klaren Ziffern (Tabellenziffern, damit sie beim Wechsel nicht springen), im Zweifel sauberer als die Linien. Das Raster bleibt dezent, die Information kräftig.
- Die Wackligkeit der Linien wird einmal pro Feld mit festem Seed erzeugt, sonst zittern sie bei jedem Neuzeichnen. Kein SVG-Filter pro Element, das wird auf dem Handy langsam.
- Bei den Formen bleiben: Die Farbe gehört den Spielern, für die Einheitentypen bleibt die Form. Formen sind auch klein erkennbar, sprachfrei und für Farbenblinde lesbar, und sie entsprechen den Namen in der Engine. Einheit als gefüllte Form, ihr Gebäude als dieselbe Form im Umriss (Dome, Pyramid, Cube). Andere Themen mit Schere-Stein-Papier (Militär, Elemente, Sci-Fi) bräuchten Grafiken oder kollidierten mit den Spielerfarben.
- Die Formen erklären den Konter nicht von selbst (Square schlägt Triangle, Circle schlägt Square, Triangle schlägt Circle); die Leiste zeigt ihn als kleines Dreieck.

### Karte: Kanäle, Quellen, Ansichten

Pro Hexagon gibt es sehr viel anzuzeigen, aber ein Hexagon fasst nur eine Zahl oder ein Zeichen. Gleichzeitig braucht es eine große Übersicht. Vorbilder sind die Kartenmodi in Europa Universalis und die Linsen in Civilization 6. Der Weg dahin (eine Grundkarte mit Linsen, dann Folien, die sich als Schnipsel verdecken) steckt im Ansatz unten: Er legt pro Kanal fest, was er zeigt, nicht pro Ebene, welche Kanäle sie belegt. So gibt es keine Konflikte und keine Mischfarben.

**Kanäle eines Feldes:** Mitte (eine Zahl oder ein Wort), Ring (eine Aufteilung), Fläche (Füllung oder Textmarker), Rand (der eingerückte Umriss), Marke (ein Symbol in der Ecke). Dazu Pfeile zwischen den Feldern.

- Zwei Nachbarn teilen sich eine Kante. Deshalb ist das Raster eine dünne gemeinsame Linie, und jedes Feld zeichnet seinen Rand nach innen versetzt; zwei Ränder fallen nie auf dieselbe Kante.

**Quellen** sind die Sachen des Spiels. Die Matrix sagt, wie eine Quelle in einem Kanal aussieht:

| Quelle | Mitte | Ring | Fläche | Rand | Marke |
|---|---|---|---|---|---|
| Units | Anzahl, in Besitzerfarbe | Mix nach Typ | Besitzerfarbe | – | – |
| Trainings | `+n` in Ausbildung | Mix, gestrichelt | – | – | Ausbildung läuft |
| Buildings | Anzahl | Mix nach Typ | – | Besitzerfarbe, durchgezogen | – |
| Constructions | `+n` im Bau | Mix, gestrichelt | – | gestrichelt | Bau läuft |
| Matter | Restvorrat, darunter der Anteil vom Start | – | Textmarker nach Reichtum | – | bald leer |
| Research | Züge bis fertig | – | – | – | Form mit ↑ |
| Vision | full, partial, `t−6`, undiscovered | – | Textmarker | – | – |
| Threat | `≤ n` | – | Textmarker | – | `!` |

**Eine Ansicht** ist eine Zeile pro Kanal: welche Quelle ihn füllt, wahlweise als Liste mit Rückfall (das Erste, was auf dem Feld etwas hat, gewinnt).

- Der Ring erklärt die Zahl in der Mitte und folgt deshalb ihrer Quelle. Fällt die Mitte auf einem Feld auf den Rückfall, entfällt der Ring dort.
- Was noch kommt, hängt als eigener gestrichelter Abschnitt am Ring seiner Familie (Trainings an Units, Constructions an Buildings), unter der Zahl klein `+n`. Ein Typ, der zum ersten Mal ausgebildet wird, bekommt so auch einen Abschnitt.
- Bei Gegnern zeigt die Sicht nur die Gesamtzahl; einen Ring gibt es, wo ein Kampf die Zusammensetzung gezeigt hat (verblassend mit dem Alter), oder später durch ein Upgrade mit mehr Sicht.

Die Voreinstellungen, je eine Taste, das Mausrad blättert durch sie:

| Kanal | Overview | Matter | Units | Buildings | Orders | Vision |
|---|---|---|---|---|---|---|
| Mitte | Units, sonst Matter | Matter | Units | Buildings | Trainings, sonst Constructions | Vision |
| Ring | – | – | Units + Trainings | Buildings + Constructions | Trainings, Constructions | – |
| Fläche | Units | Matter | Units | – | – | Vision |
| Rand | Buildings, sonst Constructions | Buildings | – | – | Constructions | – |
| Marke | Research | – | – | – | Research | – |

- Overview ist das Schnipsel-Bild: Einheiten verdecken Matter, Gebäude sind der Rand. Eine farbige Zahl mit Füllung ist immer Einheiten, eine graue Zahl ohne Füllung immer Matter.
- Threat wäre eine weitere Voreinstellung (Mitte und Fläche Threat).

Über jeder Ansicht liegt, was keine Quelle ist:

- Die Sicherheit: Fog und Alter des Wissens, nie ausblendbar. Unsicherheit in vier Arten: jetzt gesehen (kräftig), erinnert (blass oder schraffiert, das Alter klein daneben, etwa `t−3`), nicht erkennbar (`?`, etwa Einheiten auf einem nur teilweise sichtbaren Feld), geschätzt (`≤ n` oder `~`; eine Vermutung des Clients darf nie wie Wissen aussehen). Nie Gesehenes bleibt leer; was die Karte von Anfang an zeigt, gilt als gewusst seit Zug 0.
- Die eigenen Eingaben dieses Zugs: die Pfeile der Bewegungen, in Bleistift, mit einer Taste ausblendbar. Die übrigen Befehle zeigt die Ansicht Orders.
- Die Auswahl und der Kontext: Ist eine Armee ausgewählt, zeigt die Karte die Ziele (`Movement.Destinations`) und pro Ziel die Prognose des Kampfes.

Sonst:

- Die Felder bleiben in jeder Ansicht an ihrem Platz, das ausgewählte Feld bleibt markiert. Wechsel per Mausrad (mit einer Schwelle, ein Trackpad scrollt mit Schwung), per Taste und über eine Leiste am Rand.
- Upgrades und der Vorrat an Matter gehören einem Spieler, nicht einem Feld: Sie stehen in der Leiste.
- Alle Ansichten einmal als SVG zeichnen und nur per CSS wechseln: Der Wechsel bleibt flüssig und braucht keine Runde über den Server.
- Mock-ups als Artifact: https://claude.ai/artifact/LHurpz2qqqrUmS2J49BsDr. Die Zeichenfläche „Map: one source per channel“ zeigt die Voreinstellungen und zwei eigene Kombinationen auf einer kleinen Karte, jeweils mit der Belegung der Kanäle; „Detail panel“ die Detailansicht, „Turn“ den Ablauf eines Zugs.

### Detailansicht

Ein Klick auf ein Feld öffnet alles dazu in einem Panel, auf dem Handy als Panel von unten. Es ist nach denselben Quellen gegliedert wie die Karte, so lernt man die Ordnung einmal.

- Kopfzeile: wessen Feld, Sichtbarkeit, Alter des Wissens, etwa „Opponent · partial sight · units seen 3 turns ago“. Auf dem Handy die Zeile, die das halb offene Panel zeigt.
- Ein Abschnitt pro Quelle in fester Reihenfolge: Units, Trainings, Buildings, Constructions, Matter, Research, Threat. Leere fehlen. Der Abschnitt der aktiven Ansicht ist offen, mit seiner Familie; die anderen zeigen eine Zeile, Einheiten und Gebäude mit ihren Formen.
- Jeder Abschnitt hat drei Ebenen: die Tatsache in Tinte; die Befehle dieses Zugs in Bleistift, jeder mit Zurücknehmen; was noch geht, mit den Grenzen aus `Orders.Possible` (− / + und „max n“). Befehle stehen dort, wo das steht, worauf sie wirken; Tabs für Info und Befehle braucht es nicht.
- Was nur die Detailansicht zeigt: bei Matter Abbau, Reichweite in Zügen und Auslastung (`Harvest.Of`, `Harvest.Capacity`); bei Buildings freie Plätze und Platz (`Occupancy`); woher eine Bedrohung kommt; den letzten Kampf auf dem Feld aus dem `FightReport`, der den Report dieses Zugs öffnet.
- Auf einem Feld eines Gegners gibt es nichts zu bestellen, nur Wissen, jedes mit seinem Alter, und oben die Prognose eines Angriffs: wann die eigene Armee dort ist (`Movement.Turns`) und wie der Kampf ausgehen kann (`UncertainFight`).
- Hover darf auf dem Desktop eine Vorschau zeigen, aber nur, was ein Klick auch zeigt. Rohdaten gehören in den Debug-Export.
- Knöpfe sind mindestens 44 px groß.

### Leiste

Eine schmale Leiste oben (auf dem Handy zwei Zeilen) zeigt die Wirkung der Befehle dieses Zugs, nicht nur den Stand:

- Matter: jetzt, nach den Befehlen, Einkommen dieses Zugs, etwa `120 → 35 (+18)` (`Costs.Budget`, `Harvest.Forecast`).
- Platz: belegt von bereitgestellt (`Occupancy.FreeSpace`).
- Einheiten je Typ, Gebäude und Forschung kurz, Details in der Seitenleiste.
- Zug und Abgeben.
- Ein Klick auf einen Wert öffnet die passende Ansicht.

### Befehle und Ansichten

Jede Ansicht ist auch ein Werkzeug: Sie zeigt, was man dort bestellen kann.

- Overview: bewegen. Matter: Plane bauen, einen Dot als Pionier schicken. Buildings: bauen. Units: ausbilden. Orders: ändern und zurücknehmen.
- Ein Klick auf ein Feld öffnet die Detailansicht mit dem Abschnitt der aktiven Ansicht. Bestellen ist ein Weg aus drei Schritten: Ansicht, Feld, Menge.
- Menge über +1, die Hälfte und das Maximum (die Grenze aus `Orders.Possible`) und einen Regler. Nach jedem Befehl wird neu gefragt, die Leiste rechnet sofort mit.
- Bewegen durch Ziehen von der Armee zum Ziel, auf dem Handy erst die Armee antippen, dann das Ziel. Vorbelegt ist die ganze bewegliche Armee.
- Die Pfeile der eigenen Bewegungen liegen über allen Ansichten, damit sie beim Wechsel nicht verschwinden; Bau, Ausbildung und Forschung zeigt die Ansicht Orders, nach Art getrennt.
- Tastatur: Ziffern wählen die Ansicht, Enter gibt den Zug ab, Entf nimmt den Befehl auf dem ausgewählten Feld zurück.

### Ablauf eines Zugs

Stand 2026-12-14, Mock-up auf der Zeichenfläche „Turn“.

- Schritt 0, was geschah: Nach der Auflösung öffnet sich das Spiel mit dem neuen Stand und den Spuren des letzten Zugs in Tinte. Die eigenen Pfeile sind jetzt Tinte, Marken zeigen Kampf (gekreuzte Striche), Fertiges (Haken) und Abgebrochenes (Kreuz). Keine Pflicht-Animation; eine kurze, abschaltbare kann später dazukommen.
- Daneben der Report aus dem Ausschnitt des Spielers (`PlayerTurnReport`): Kämpfe zuerst, je mit den Armeen vorher und nachher, dann Abgebrochenes und Verlorenes, Fertiges, Einkommen und was neu gesehen oder nicht mehr gesehen wird. Das Letzte steht nicht im Report, es folgt aus dem Unterschied zweier `Knowledge`. Ein Klick auf einen Eintrag wählt sein Feld.
- Eine Bewegung des Gegners ist kein Ereignis: Man sieht nur, wo seine Einheiten jetzt stehen, die Karte zeigt dafür keinen Pfeil.
- Ein Kampf öffnet ein eigenes Panel: die Armeen vorher und nachher, dann das Warum in den Phasen von `Combat.Duel` (Konter, dann Stärke), die gezeigten Upgrades, und die Prognose, die man hatte, neben dem Ergebnis. Gegen eine Wache ist die Prognose exakt, gegen einen Gegner zeigt der Balken die Streuung aus `UncertainFight` und wo das Ergebnis lag.
- Schritt 0 endet mit „Plan turn n“ oder einem Klick auf die Karte; der Report schrumpft auf eine Zeile und lässt sich wieder öffnen.
- Schritt 1, planen: Die Spuren des letzten Zugs bleiben blass liegen, bis man abgibt, die neuen Befehle sind Bleistift darüber.
- Schritt 2, abgeben: endgültig, ohne Dialog. Die Leiste zeigt vorher leise, was ungenutzt bleibt (Matter, freie Plätze).
- Schritt 3, warten: Der Bot rechnet ab Zugbeginn und ist meist fertig; sonst zeigt die Leiste „waiting for the opponent“. Danach wieder Schritt 0.
- Mit menschlichen Gegnern vielleicht eine Schachuhr.
- Zu klären: Wenn Enter in Schritt 0 zum Planen führt und beim Planen abgibt, gibt zweimal Enter einen leeren Zug ab. Vorschläge: Abgeben mit Strg+Enter, oder Abgeben durch Halten (siehe Notizblock).

### Der Zug als Seite im Notizblock

Stand 2026-12-14, Ideen zu den Schritten eines Zugs, noch nicht gezeichnet. Lesbarkeit vor Charme: Jede Idee ist in unter einer Sekunde lesbar und kostet keinen Klick mehr.

- Jeder Zug ist eine Seite, Abgeben ist Umblättern (kurz, unter `prefers-reduced-motion` aus). Auf der neuen Seite scheint die alte durch: Das sind die blassen Spuren des letzten Zugs.
- Abgeben durch doppeltes Unterstreichen, wie ein Ergebnis in der Schule: Knopf oder Enter halten, dabei zieht sich ein Strich zweimal unter die Zugnummer; vorher loslassen gibt nichts ab. Löst das Problem mit zweimal Enter ohne Dialog.
- Der Report als Randnotizen am roten Rand, auf Höhe ihres Feldes oder mit einem Strich dorthin; ein Kampf als kleine Notiz wie „5▲ 2● 1■ → 5▲“.
- Rotstift für Verluste und Abgebrochenes, wie eine Korrektur. Rot kommt sonst nicht vor; es muss sich deutlich vom Orange des Gegners abheben.
- Daumenkino für Historie und Replay: Unten rechts die Kanten der Seiten, eine pro Zug; Ziehen an der Ecke blättert durch die Züge.
- Eselsohr als Lesezeichen: automatisch bei großen Kämpfen, von Hand für eigene; das Daumenkino springt dorthin.
- Eher später: die Zugnummer im Feld „Datum“ oben rechts wie im Schulheft, die Matter als schriftliche Rechnung am Rand, Kritzeleien am Rand während des Wartens. Der Report als gefalteter Zettel ist charmant, kostet aber jeden Zug einen Klick.

## Beobachtungen aus der alten UI

Zeitreise durch die Zughistorie, Debug-Export des Zustands und die Anzeige der durch Kämpfe aufgedeckten Gegnerarmeen waren beim Testen nützlich. Der Rest wurde ohne Konzept gebaut und ist keine Grundlage.

## Ergebnis

Ein Konzept-Dokument und daraus abgeleitete Umsetzungs-Items unter [[ui]].
