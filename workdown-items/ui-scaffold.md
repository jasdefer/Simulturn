---
id: ui-scaffold
title: Gerüst der Web-App mit Aspire und WebAssembly
status: done
created: 2026-12-15
updated: 2026-12-15
completed: 2026-12-15
parent: ui
---
## Ziel

Die Projekte der UI stehen und laufen zusammen, bevor etwas vom Spiel gebaut wird. Das Item zeigt früh, ob .NET 11, Aspire, Blazor WebAssembly und `Directory.Build.props` zusammenpassen, und klärt, ob der Browser schnell genug rechnet. Das Konzept steht in [[ui-concept]], Abschnitte „Technik“ und „Projekte und Muster“.

## Umfang

- Die nicht eingecheckten Reste der alten UI unter `Source/` löschen (`Simulturn.AI`, `.AppHost`, `.Runner`, `.Web`, nur `bin`/`obj`).
- Neue Projekte mit ihren Verweisen: `Simulturn.Games` (leere Bibliothek, reines .NET), `Simulturn.Web` (ASP.NET-Server, liefert die App aus), `Simulturn.Web.Client` (Blazor WebAssembly, ohne Prerendering), `Simulturn.AppHost` und `Simulturn.ServiceDefaults` von Aspire. Abhängigkeiten: `Core` ← `Bots` ← `Games` ← `Web` und `Web.Client`.
- Eine Seite, die Core-Code im Browser ausführt: eine Karte aus `MapGenerator`, gezeichnet als schlichte Hexagone in SVG.
- Eine Messung im Browser, als Seite oder Knopf: wie lange der Regelbot für einen Zug braucht (früher und später Zug eines Arena-Spiels) und wie lange `Combat.Fight` braucht. Gemessen auf einem Desktop und einem Handy.
- Ein Testprojekt für `Games` mit einem trivialen Test, damit die Kette steht.
- `AGENTS.md` um die Projekte und den Startbefehl ergänzen.

## Akzeptanzkriterien

- `dotnet build Simulturn.sln` und `dotnet test Simulturn.sln` laufen durch, ohne neue Warnungen.
- Aspire startet Server und Client mit einem Befehl, das Dashboard ist erreichbar.
- Der Browser zeigt eine Karte, die im Browser aus `MapGenerator` erzeugt wurde.
- Die Messwerte stehen in diesem Item. Daraus folgt eine Aussage, ob der Regelbot im Browser ohne Web Worker spielbar ist.
- Geklärt ist, ob Aspire `net11.0` unterstützt; wenn nicht, steht hier der Ausweg.

## Nicht Teil

Koordinator und Sitz-Verbindung ([[games-coordinator]]), Stil ([[ui-style-base]]), ein Web Worker, PWA, Login, Datenbank.

## Stand

Stand 2026-12-15. Alle Akzeptanzkriterien sind erfüllt, umgesetzt mit Pull Request #32.

### Was steht

- Die Reste der alten UI sind gelöscht, auch die unter `Test/` (`Simulturn.AI.Test`, `Simulturn.Web.Test`).
- `Simulturn.Web` und `Simulturn.Web.Client` kommen aus dem Template `blazor` (Blazor Web App) mit WebAssembly für die ganze App und ohne Prerendering. Der Server ist ein vollwertiger ASP.NET-Server, auf dem später der Koordinator für PvP läuft; heute liefert er nur die App aus.
- `/map` erzeugt im Browser eine Karte aus `MapGenerator` und zeichnet sie als SVG, `/measurement` misst.
- `dotnet build Simulturn.sln`, `dotnet test Simulturn.sln` (381 Tests) und `dotnet format --verify-no-changes` laufen ohne Warnung durch.
- `dotnet run --project Source/Simulturn.AppHost` startet Server und Dashboard. Geprüft mit Edge ohne Fenster: Die Karte hat 19 Hexagone (`HomeOnly`), das Dashboard antwortet.

### Aspire und .NET 11

Aspire 17.0.1 läuft mit `net11.0`. Die Templates von Aspire zielen noch auf `net10.0`, die Projekte bauen und laufen aber mit dem Ziel aus `Directory.Build.props`. Ein Ausweg war nicht nötig. Aufgefallen ist:

- `AddProject<T>` ist veraltet, der AppHost nennt das Projekt über seinen Pfad (`AddDotnetProject`) und verweist nicht mehr darauf.
- `dotnet run` auf dem AppHost legt `aspire.config.json` neben das Projekt. Die Datei ist eingecheckt, sonst entsteht sie bei jedem Start neu.
- `dotnet sln add` nimmt die verwiesenen Projekte mit und scheitert, wenn sie schon in der Solution stehen. `--include-references false` hilft.
- Ein Build bei laufendem AppHost scheitert an gesperrten Dateien. Danach können auch spätere Builds scheitern, mit einer fehlenden `Simulturn.Web.Client.<hash>.pdb`; `dotnet build-server shutdown` behebt das. Steht in `AGENTS.md`.

### Telemetrie aus dem Browser

Der Client schickt seine Telemetrie über den Server ans Dashboard. Das war nicht fertig aus dem Template zu haben:

- Das Template `blazorwasm-servicedefaults --hosted` liefert nur die Seite des Clients. Die Seite des AppHost ist `ProxyBlazorTelemetry` aus `Aspire.Hosting.Blazor`, einem Vorschau-Paket (17.0.1-preview) mit einer experimentellen API (`ASPIREBLAZOR001`).
- Der AppHost gibt dem Server eine Route für YARP (`/_otlp`) und die Einstellungen des Clients (`Client:ConfigResponse`). Beides muss der Server selbst verdrahten: YARP in `Program.cs`, die Einstellungen über `ConfigureBrowser` in `App.razor` (`ClientTelemetry`). Dokumentiert ist das nicht, abgelesen ist es am Gateway-Skript des Pakets.
- Das Dashboard braucht dafür einen HTTP-Endpunkt (`ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL`), den das Template des AppHost nicht setzt. Ohne ihn bleibt die Einstellung des Clients leer, ohne Fehlermeldung.
- Mit der Service Discovery aus dem Template verließ die Anfrage des Exporters den Browser nie, ebenfalls ohne Fehlermeldung. Der Client ruft keinen Dienst über seinen Namen, sie ist entfernt.

Das hängt an einer Vorschau und kann mit dem nächsten Aspire brechen. Dann fliegt es raus: Es sind das Projekt `Simulturn.Web.Client.ServiceDefaults`, `ClientTelemetry`, YARP im Server und eine Zeile im AppHost. Für den Betrieb ist es nicht gedacht, dort bräuchte der Browser eines fremden Spielers einen öffentlichen Endpunkt.

### Messung

`/measurement` spielt im Browser zweimal dasselbe Spiel (`rules` gegen `rules` auf `Guarded`, Karten-Seed 1) über `Match.Play` und stoppt jeden Zug eines Bots, dazu `Combat.Fight` mit zwei Armeen aus rund 50 Einheiten. Das erste Spiel wärmt die Runtime auf, gemessen wird das zweite. Release-Build, Interpreter ohne AOT, ein Thread.

| | Desktop (Edge 159 ohne Fenster, Windows) | Handy (Pixel 10 Pro) |
|---|---|---|
| Spiel | 117 Züge | 126 Züge |
| Ganzes Spiel, erster Lauf | 2335 ms | 1730 ms |
| Ganzes Spiel, zweiter Lauf | 1613 ms | 1178 ms |
| Erster Zug des ersten Laufs | 54,5 ms | 51,3 ms |
| Früher Zug (Median der Züge 1 bis 10) | 2,1 ms | 1,8 ms |
| Später Zug (Median des letzten Viertels) | 5,1 ms | 4,2 ms |
| Median aller Züge | 5,0 ms | 3,6 ms |
| Langsamster Zug | 13,9 ms | 9,8 ms |
| `Combat.Fight` | 27,6 µs | 20,3 µs |

Die beiden Spalten zeigen nicht dasselbe Spiel: Bei der Messung auf dem Handy bekamen die Bots ihre Seeds noch aus `HashCode.Combine`, das in jedem Prozess anders würfelt. Seitdem sind die Seeds fest, und das Spiel ist auf jedem Gerät dasselbe (117 Züge, die Spalte des Desktops). Für die Aussage reicht die Größenordnung; ein zweiter Lauf auf dem Handy im selben Prozess bestätigte sie (Median 3,3 ms, langsamster Zug 10,6 ms).

Der Regelbot ist im Browser ohne Web Worker spielbar, auf dem Desktop und auf dem gemessenen Handy (Pixel 10 Pro, ein aktuelles Spitzengerät): Der langsamste Zug bleibt unter einem Bild bei 60 Hz, nur der allererste Zug nach dem Laden braucht rund 50 ms. Ein ganzes Spiel zum Zuschauen rechnet in gut einer Sekunde. Für eine Kampfvorschau in der UI ist `Combat.Fight` schnell genug, auch für einige hundert Varianten eines ungewissen Kampfs. Gemessen ist ein Handy; ein altes oder schwaches Gerät kann langsamer sein, bis zum Faktor fünf bliebe der langsamste Zug aber unter 70 ms.

Der Download der App ist 15 MB groß, mit Brotli 4,3 MB. AOT ist nicht gemessen: Der Interpreter reicht, AOT bräuchte die Workload `wasm-tools` und machte den Download größer.

Zwei Dinge fielen beim Messen auf dem Handy auf, beide stehen in `AGENTS.md`:

- Der veröffentlichte Server muss aus seinem Ordner gestartet werden. Sonst sucht er `wwwroot` im aktuellen Ordner, und jede Datei der App antwortet mit 404.
- Über `http://` und eine Netzwerkadresse startet die Runtime nicht („This engine doesn't support crypto.subtle“): Der Browser gibt die Funktion nur über HTTPS oder auf `localhost` frei. Mit HTTPS und dem Entwicklerzertifikat geht es, das Handy warnt einmal vor dem Zertifikat.
