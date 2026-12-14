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
- Vor der UI müssen das Spielprinzip und die Grundlagen stehen, auch das, was die UI von der Engine abfragt: [[upgrade-concept]] und [[engine-rules-for-clients]]. Gegner, gegen die sich ein Spiel lohnt, behandelt [[ai-opponents-too-weak]].

## Zu klären

- Zweck der UI: Testwerkzeug für die Engine, spielbares Spiel, oder beides in Stufen.
- Technologie, Plattform und Projektstruktur.
- Spielmodi: Hot-Seat mit Fog of War, Gott-Modus zum Testen, Spiel gegen die AI-Gegner aus `Simulturn.AI`, später eventuell Netzwerk.
- Welche Engine-Funktionen die UI braucht und daher nicht in der UI nachgebaut werden dürfen. Kandidaten: [[combat-forecast-core]], [[movement-range]], [[turn-report]], [[map-generator-and-default-settings]], [[game-persistence]].
- Umgang mit Engine-Fehlern: Eine Exception aus `NextTurn` oder `Validate` darf die Sitzung nicht beenden und keine eingegebenen Orders verlieren.

## Ideen

Stand 2026-12-12 und 2026-12-14, aus zwei Gesprächen. Exploratives Nachdenken, nichts davon ist festgelegt.

### Wo was läuft

Logisch ist es immer Client und Server. Wo der Server physisch läuft, hängt von der Spielart ab, und damit auch, wer die Rechenleistung bezahlt:

- PvP: Der Koordinator läuft auf dem Server und kennt als Einziger den vollen Zustand. Ein Client bekommt nur die Sicht seines Sitzes (`PlayerGameState`) und gibt Befehle ab. So kann niemand schummeln, und das Spiel ist schwerer zu hacken.
- Gegen einen Bot, Hot-Seat, Replays: Der Koordinator darf beim Spieler laufen. Sein Gerät rechnet, der Server rechnet nichts.
- Ein Bot ist auch hier ein Client: Er bekommt nur die Sicht seines Sitzes. Die logische Trennung bleibt also auch lokal. Dann kann die UI nichts zeigen, was der Spieler nicht weiß, und es gibt eine UI für alle Spielarten.
- Nach dem Spielende darf alles offen sein (Replay mit vollem Zustand), ebenso in Spielen ohne Menschen auf beiden Seiten (Gott-Modus).

### Technik

- Wieder Blazor, diesmal mit Aspire. Die alte UI lief als Blazor im Server-Modus mit MudBlazor und einer Karte aus SVG, ohne Aspire.
- Blazor Server führt allen Code auf dem Server aus, auch jedes Bot-Spiel, und jeder Klick geht über die Leitung. Das passt nicht dazu, dass ein Spiel gegen den Bot beim Spieler laufen soll. Die erste Idee vom 2026-12-12 (Server-Modus, damit Bots auf allen Kernen rechnen) ist damit eher verworfen.
- Eher Blazor WebAssembly als Client: UI, Core, Bots und der Koordinator für Bot-Spiele laufen im Browser, auf Desktop und Handy, als PWA auch installierbar. Ein ASP.NET-Server liefert die App aus und koordiniert PvP, später kommen Login und Datenbank dazu.
- Der Preis: Im Browser rechnet .NET langsamer und praktisch auf einem Kern, auf dem Handy noch langsamer. Für den Regelbot ist das vermutlich egal, für [[search-bot]] nicht. Ein kleiner Versuch, wie lange der Regelbot in WebAssembly pro Zug braucht (Desktop und Handy), würde das klären.
- Später eventuell eine Desktop-App (Blazor Hybrid) mit denselben Komponenten und vollem .NET, für Bots, die viel rechnen.
- Ein Bot rechnet im Hintergrund und ist abbrechbar, die UI bleibt bedienbar und zeigt, dass er rechnet. Sein Budget ist einstellbar und damit zugleich seine Stärke; ein Budget in Zeit passt sich dem Gerät an. Er kann zu Beginn des Zugs losrechnen, parallel zum Menschen.
- Aspire startet lokal Server und Client zusammen und bringt das Dashboard, zum Beispiel die Rechenzeit eines Bots pro Zug. ServiceDefaults (Teil der Aspire-Vorlage) richtet Telemetrie und Health Checks ein.

### Spiel, Sitze, Ablage

- Ein Spiel wird als Settings plus Befehle aller Züge gespeichert, jeder Zustand wird nachgerechnet. Die Settings werden komplett mitgespeichert, dazu die Engine-Version, denn die Regeln ändern sich noch. Replay, Zeitreise, Export und später [[game-persistence]] folgen daraus.
- Der Core kennt keine Benutzer. Ein Spiel hat Sitze: Spieler-ID → Bot (Name, Seed), lokaler Spieler oder später ein Benutzer. Ein User Management kommt erst mit PvP.
- Ein Spiel hat Phasen: Lobby (Sitze besetzen), später ein Draft der Start-Upgrades ([[upgrade-draft]], Ergebnis in `GameSettings.StartUpgrades`), dann die Züge. Die Regeln des Drafts wären Spielregeln und gehörten in den Core.
- Ein Koordinator pro Spiel sammelt die Abgaben, löst über `Game.PlayTurn` auf, benachrichtigt die Sitze und verarbeitet die Abgaben eines Spiels nacheinander.
- Die UI und die Bots kennen nur eine Sitz-Verbindung (Sicht holen, Befehle abgeben, Benachrichtigung bei neuem Zug), nie den Koordinator. Sie gibt es im Prozess und übers Netz.
- Die Ablage ist austauschbar: zuerst im Speicher, später Datenbank, Browser-Speicher oder Dateien. Ein Reload darf ein Spiel nicht beenden (Spiel-ID in der URL).
- Gespeichert und übertragen wird über eigene DTOs, nicht über die Core-Typen.

### Projekte und Muster

- Projekte: `Core` ← `Bots` ← `Games` (neu: Spiel, Sitze, Phasen, Koordinator, Sitz-Verbindung, Ablage, DTOs) ← Web (Server und WebAssembly-Client), dazu AppHost und ServiceDefaults von Aspire. Jedes Projekt ist eine Grenze für Abhängigkeiten.
- `Games` bleibt reines .NET ohne ASP.NET, Dateisystem oder Annahmen über Threads, damit es auf dem Server und im Browser läuft.
- Feature-Folders in der UI (etwa NewGame, Board mit den Ebenen, Orders, Turn, Report, History). Kein MediatR, kein Clean Architecture: die Schichten gibt es mit Core und Bots schon.
- Für den Zustand der UI eher MVU ohne Bibliothek: ein `record` als UI-Zustand, ein `union` als Nachrichten, eine reine Funktion `Update`. Das passt zum Stil des Cores. Komponenten zeigen nur an und schicken Nachrichten. MVVM wäre die vertrautere Alternative, Fluxor bringt zu viel Zeremonie.
- Die Ebenen der Karte als reine Funktionen von Sicht und Wissen auf die Zellen einer Ebene. Was Regel oder Wissen ist, gehört nach `Engine` oder `Assessment`, was Vermutung ist (etwa die Bedrohung durch ungesehene Einheiten), bleibt im Client.
- Tests: der Hauptteil in einem `Games.Test` (Koordinator, Sitze, Phasen, Sichtgrenzen, Replay), dazu Tests der UI-Logik (`Update`, Ebenen, Hex-Geometrie), wenige Komponententests mit bUnit, kein End-to-End. Die Teststrategie bekäme eine Schicht dafür.

### Geräte

- Desktop zuerst, das Handy aber nicht verbauen: Bedienung per Touch und ein responsives Layout von Anfang an mitdenken. Kein Hover für wichtige Information, Ebenen per Wischen oder Leiste, Zoom per Pinch, die Seitenleiste auf dem Handy als Panel von unten, Befehle über Schaltflächen und Regler.
- Im Browser wird ein Tab im Hintergrund angehalten. Ein Bot-Spiel muss das überstehen.

### Karte in Ebenen

Pro Hexagon gibt es sehr viel anzuzeigen, aber ein Hexagon ist nur groß genug für eine Information, vielleicht zwei. Gleichzeitig braucht es eine große Übersicht.

- Mehrere Spielbretter übereinander, jedes mit einer Art von Information. Man scrollt vertikal schnell und mit weichen Übergängen durch. Vorbilder: die Kartenmodi in Europa Universalis, die Linsen in Civilization 6.
- Die Hexagone bleiben auf jeder Ebene an ihrem Platz, damit das Auge auf seinem Feld bleibt. Ein kurzer Übergang (etwa 150–200 ms), eher Überblenden mit etwas Tiefe als ein Rutschen der ganzen Karte; die Nachbarebenen oben und unten angedeutet. Das ausgewählte Feld bleibt auf allen Ebenen markiert.
- Das Mausrad zoomt auf Karten meist. Die Karten sind klein, vielleicht braucht es keinen Zoom, dann wechselt das Rad die Ebenen. Dazu Tasten und eine Leiste am Rand mit kleinen Vorschauen aller Ebenen.
- Eine Übersicht als oberste Ebene ohne alle Details: Die Farbe eines Hexagons zeigt, welcher Spieler dort Einheiten hat (geteilt bei zwei Spielern, eine eigene Farbe für neutrale Wachen), der Rand die Gebäude (gestrichelt im Bau).
- Weitere Ebenen, zum Beispiel: Einheiten (Zahl je Spieler, bei den eigenen die Zusammensetzung), Gebäude, Matter (Restvorrat, Abbau), Sicht (was man sieht und wie alt das Wissen ist), Bedrohung (welche gegnerischen Einheiten das Feld im nächsten Zug erreichen können), Aufträge (was im Bau ist und wann es fertig wird).
- Der Fog of War auf jeder Ebene: Je älter eine Sichtung (`Knowledge` kennt den Zug), desto blasser oder schraffierter das Feld, nie Gesehenes grau. Sonst hält man eine alte Erinnerung für die Gegenwart.
- Upgrades und der Vorrat an Matter gehören einem Spieler, nicht einem Feld. Sie passen eher in eine Seitenleiste des Spielers als auf eine Ebene.
- Die eigenen Befehle (Pfeile für Bewegungen, Markierungen für Bestellungen) liegen über allen Ebenen, damit sie beim Wechsel nicht verschwinden.
- Ein Klick auf ein Hexagon zeigt alle Details in einer Seitenleiste; dort werden auch die Befehle eingegeben, mit den Grenzen aus `Orders.Possible`.
- Alle Ebenen einmal als SVG zeichnen und nur per CSS wechseln: Der Wechsel bleibt flüssig und braucht keine Runde über den Server.

### Offen

- Wechselt das Mausrad die Ebenen, oder braucht es Zoom für größere Karten?
- Ist die erste UI eher ein Werkzeug zum Testen (volle Sicht, Zeitreise) oder schon ein Spiel gegen den Bot mit Fog of War? Davon hängt ab, welche Ebenen zuerst kommen.
- Reicht die Rechenleistung im Browser für die Bots, oder rechnen schwere Bots anderswo (Server, Desktop-App)?
- Soll `Match.Play` auf dem Koordinator aufbauen, damit es nur eine Spielschleife gibt?
- Eine Komponentenbibliothek (wieder MudBlazor) oder schlank mit eigenem CSS?
- Die Sprache der UI.

## Beobachtungen aus der alten UI

Zeitreise durch die Zughistorie, Debug-Export des Zustands und die Anzeige der durch Kämpfe aufgedeckten Gegnerarmeen waren beim Testen nützlich. Der Rest wurde ohne Konzept gebaut und ist keine Grundlage.

## Ergebnis

Ein Konzept-Dokument und daraus abgeleitete Umsetzungs-Items unter [[ui]].
