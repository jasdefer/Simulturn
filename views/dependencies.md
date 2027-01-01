# Graph: depends_on

Directed graph of items connected through `depends_on`, nested by `parent`. An arrow from A to B means B is in A's `depends_on`.

```mermaid
flowchart TD
    ai-opponents-too-weak["AI-Gegner spielen zu schwach"]
    bot-game-diagnosis["Man sieht nicht, warum ein Bot verliert"]
    bot-strength-measurement["Die Stärke eines Bots lässt sich nicht verlässlich messen"]
    client-possible-orders["Ein Client kann nicht fragen, was möglich ist"]
    combat-forecast-core["Kampfausgang vorab berechnen können"]
    dotnet-upgrade-and-union-types["Auf die nächste .NET-Version wechseln und neue Sprachfeatures nutzen"]
    engine-rules-for-clients["Ein Client muss Regeln der Engine nachbauen"]
    fight-knowledge-is-lost["Was ein Kampf über ein Feld verrät, geht verloren"]
    fight-rule["Die Kampfregel kippt an einzelnen Einheiten"]
    flat-pending-queues["Warteschlangen für Trainings und Konstruktionen ohne verschachtelte Dictionaries"]
    logging["Geht etwas schief, erfährt es niemand"]
    map-generator-and-default-settings["Karten erzeugen und Settings nicht sechsfach pflegen"]
    movement-range["Bewegungsreichweite pro Einheitentyp"]
    occupancy-rules-in-one-place["Belegungsregeln stehen mehrfach im Code"]
    pending-only-queues["Warteschlangen enthalten nur offene Aufträge"]
    player-knowledge-in-state["Wissen der Spieler liegt im Regelzustand"]
    pr-checks["Ein Pull Request lässt sich mergen, ohne dass die Tests gelaufen sind"]
    reconnaissance["Die Zusammensetzung einer gegnerischen Armee erfährt man nur im Kampf"]
    research-cost-and-duration["Forschung kostet nichts und nutzt die falsche Stufe"]
    research-level-validation["Forschung kann über die Upgrade-Tabelle hinaus gestartet werden"]
    rule-bot-structure["Wissen, Regeln und Vermutungen des Regelbots liegen durcheinander"]
    search-bot["Jede Strategie eines Bots ist von Hand geschrieben"]
    split-game-state["GameState vereint Zustand, Zugauflösung und Validierung in einer Datei"]
    state-evaluation["Niemand kann sagen, wer in einem Zustand vorne liegt"]
    training-cancellation-after-completion["Zerstörte Gebäude brechen bereits fertige Trainings ab"]
    turn-report["Nachvollziehbarkeit der Zugauflösung"]
    turn-result["NextTurn liefert Zustand und Ereignisse getrennt"]
    subgraph ui ["Neue UI"]
        game-persistence["Spielstände speichern und wiederherstellen"]
        games-coordinator["Ein Spieler kann seine Befehle nicht allein abgeben"]
        ui-bot-worker["Die Seite steht still, während ein Bot rechnet"]
        ui-concept["UI-Konzept erarbeiten"]
        ui-field-harvest["Man sieht nicht, wie viele Dots auf einem Feld ernten können"]
        ui-first-game["Ein ganzes Spiel gegen den Regelbot"]
        ui-hotkeys["Vieles auf dem Tisch hat keine Taste, und keine lässt sich ändern"]
        ui-map-fight-mark["Der Karte sieht man nicht an, wo gerade gekämpft wurde"]
        ui-map-overview["Die Karte zeigt keinen Spielzustand"]
        ui-map-unseen["Ein leeres Feld sieht erkundet und unerkundet gleich aus"]
        ui-map-views["Die Karte hat nur eine Ansicht"]
        ui-movement["Einheiten lassen sich nicht bewegen"]
        ui-orders["Auf dem Zettel eines Feldes lässt sich nichts bestellen"]
        ui-orders-drawn["Eine Bestellung ist einfach da, man sieht und hört nicht, was sie ändert"]
        ui-orders-overview["Vor dem Abgeben sieht man nicht, was bestellt und was offen ist"]
        ui-scaffold["Gerüst der Web-App mit Aspire und WebAssembly"]
        ui-seat-view["Der Tisch zeigt immer den vollen Zustand"]
        ui-style-base["Stil-Grundlage und Rahmen der App"]
        ui-table["Den Tisch als Oberfläche des Spiels entwerfen"]
        ui-table-block["Auf dem Tisch liegt kein Block für die Karte"]
        ui-table-chess-clock["Man kann nicht abgeben und sieht nicht, wer es schon hat"]
        ui-table-closeup["Ein Ding auf dem Tisch lässt sich nicht genauer ansehen"]
        ui-table-field-slip["Was auf einem Feld steht, zeigt sein Zettel"]
        ui-table-logbook["Was in den Zügen geschah, steht im Logbuch"]
        ui-table-material["Tisch und Papier sehen wie Material aus"]
        ui-table-player-cards["Von einem Spieler sieht man nur seine Stiftfarbe"]
        ui-table-rule-sheet["Die Regeln eines Spiels stehen nirgends in der App"]
        ui-table-sample-game["Der Block zeigt nur den Start einer Karte"]
        ui-table-turn-note["Zug und Matter stehen neben dem Block"]
        ui-waiting["Beim Warten auf den Gegner ist nicht klar, dass man fertig ist"]
        ui-watch["Einem Spiel zwischen zwei Bots zuschauen"]
    end
    upgrade-concept["Upgrade-Konzept erarbeiten"]
    upgrade-draft["Spieler starten alle mit denselben Voraussetzungen"]
    upgrade-variety["Es gibt nur drei gleichartige Upgrades"]
    upkeep["Upkeep steht im Konzept, aber nicht in der Engine"]
    validate-regression-tests["Regressionstests für Validate mit Warteschlangen auf anderen Hexagons"]
    ai-opponents-too-weak --> bot-game-diagnosis
    ai-opponents-too-weak --> bot-strength-measurement
    ai-opponents-too-weak --> client-possible-orders
    ai-opponents-too-weak --> engine-rules-for-clients
    ai-opponents-too-weak --> fight-rule
    ai-opponents-too-weak --> upgrade-concept
    bot-game-diagnosis --> bot-strength-measurement
    game-persistence --> games-coordinator
    games-coordinator --> ui-scaffold
    pending-only-queues --> training-cancellation-after-completion
    research-cost-and-duration --> research-level-validation
    rule-bot-structure --> ai-opponents-too-weak
    state-evaluation --> bot-game-diagnosis
    turn-report --> turn-result
    ui --> engine-rules-for-clients
    ui --> upgrade-concept
    ui-bot-worker --> ui-table-chess-clock
    ui-field-harvest --> ui-orders
    ui-field-harvest --> ui-table-field-slip
    ui-first-game --> ui-movement
    ui-first-game --> ui-orders
    ui-first-game --> ui-seat-view
    ui-first-game --> ui-table-chess-clock
    ui-first-game --> ui-table-turn-note
    ui-hotkeys --> ui-orders
    ui-map-fight-mark --> ui-table-logbook
    ui-map-overview --> ui-style-base
    ui-map-unseen --> ui-seat-view
    ui-map-views --> ui-table-sample-game
    ui-movement --> ui-orders
    ui-orders --> ui-seat-view
    ui-orders --> ui-table-field-slip
    ui-orders --> ui-table-turn-note
    ui-orders-drawn --> ui-orders
    ui-orders-overview --> ui-map-views
    ui-orders-overview --> ui-movement
    ui-orders-overview --> ui-orders
    ui-orders-overview --> ui-table-chess-clock
    ui-orders-overview --> ui-table-closeup
    ui-seat-view --> ui-table-field-slip
    ui-seat-view --> ui-table-sample-game
    ui-style-base --> ui-scaffold
    ui-table --> ui-style-base
    ui-table-block --> ui-map-overview
    ui-table-block --> ui-table
    ui-table-block --> ui-table-material
    ui-table-chess-clock --> ui-movement
    ui-table-chess-clock --> ui-orders
    ui-table-chess-clock --> ui-table-block
    ui-table-chess-clock --> ui-table-sample-game
    ui-table-closeup --> ui-table-block
    ui-table-field-slip --> ui-table-sample-game
    ui-table-logbook --> ui-seat-view
    ui-table-logbook --> ui-table-closeup
    ui-table-logbook --> ui-table-sample-game
    ui-table-material --> ui-table
    ui-table-player-cards --> ui-seat-view
    ui-table-player-cards --> ui-table-sample-game
    ui-table-rule-sheet --> ui-table-closeup
    ui-table-sample-game --> ui-map-overview
    ui-table-sample-game --> ui-table-block
    ui-table-turn-note --> ui-table-sample-game
    ui-waiting --> ui-table-chess-clock
    ui-watch --> games-coordinator
    ui-watch --> ui-map-overview
    ui-watch --> ui-style-base
    ui-watch --> ui-table
    ui-watch --> ui-table-block
    ui-watch --> ui-table-material
    ui-watch --> ui-table-sample-game
```
