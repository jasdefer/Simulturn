---
id: ui-concept
title: UI-Konzept erarbeiten
status: todo
created: 2026-10-14
updated: 2026-12-12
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

Stand 2026-12-12, aus einem ersten Gespräch. Exploratives Nachdenken, nichts davon ist festgelegt.

### Technik

- Wieder Blazor, diesmal mit Aspire. Die alte UI lief als Blazor im Server-Modus mit MudBlazor und einer Karte aus SVG, ohne Aspire.
- Server-Modus: Engine und Bots laufen als normales .NET im Serverprozess, auf allen Kernen. Im Browser (WebAssembly) wäre .NET deutlich langsamer und hätte nur eingeschränkt mehrere Threads, das passt schlecht zu einem Bot, der mit Rechenpower spielt (siehe [[search-bot]]).
- Die Bots rechnen lokal. Mit Aspire auf dem eigenen Rechner läuft ohnehin alles lokal. Wer bei einer gehosteten Version die Rechenzeit trägt, ist eine Frage für später.
- Ein Bot rechnet im Hintergrund, die UI bleibt bedienbar und zeigt, dass er rechnet. Sein Budget ist einstellbar und damit zugleich seine Stärke.
- Aspire bringt das Dashboard, zum Beispiel die Rechenzeit eines Bots pro Zug, und einen einfachen Weg zu weiteren Diensten (ein eigener Prozess für Bots, eine Datenbank für Spielstände).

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

## Beobachtungen aus der alten UI

Zeitreise durch die Zughistorie, Debug-Export des Zustands und die Anzeige der durch Kämpfe aufgedeckten Gegnerarmeen waren beim Testen nützlich. Der Rest wurde ohne Konzept gebaut und ist keine Grundlage.

## Ergebnis

Ein Konzept-Dokument und daraus abgeleitete Umsetzungs-Items unter [[ui]].
