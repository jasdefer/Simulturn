---
id: ui-scaffold
title: Gerüst der Web-App mit Aspire und WebAssembly
status: todo
created: 2026-12-15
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
