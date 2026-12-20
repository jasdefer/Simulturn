---
id: games-coordinator
title: Ein Spieler kann seine Befehle nicht allein abgeben
status: todo
created: 2026-12-15
updated: 2026-12-20
parent: ui
depends_on:
- ui-scaffold
---
## Idee

Ein Spieler gibt seine Befehle für einen Zug ab, unabhängig von den anderen, und erfährt sofort, ob sie gelten. Der Zug wird aufgelöst, sobald alle abgegeben haben. Ob ein Bot, ein Mensch im Browser oder später ein Server die Abgabe macht, ist gleich: Ein Zug wird auf genau eine Art gespielt.

## Was heute ist

- `Game` ist die Stelle für „Wie führe ich ein Spiel Zug für Zug?“ ([[engine-rules-for-clients]]). `Game.PlayTurn` nimmt aber nur die Befehle aller Spieler auf einmal. Wie die Befehle eingesammelt werden, blieb damals offen.
- Wer ein Spiel laufen lässt, sammelt selbst ein, jeder auf seine Weise: `Match.Play`, die Konsole, die Zufallsspiele in den Tests.
- Ungültige Befehle fallen erst auf, wenn alle abgegeben haben.

## Erster Anlauf

Pull Request #35 baute den Ablauf als zweite Stelle neben `Game` und ließ `Game.PlayTurn` stehen. Danach gab es zwei Arten, einen Zug zu spielen. Die Idee dieses Items ist das Gegenteil.

## Offen

- Ist eine Abgabe endgültig oder ersetzbar, solange der Zug offen ist? [[ui-first-game]] sagt „Abgeben ist endgültig“.
- Darf ein besiegter Spieler noch abgeben?
- Wer ein Spiel hält, sieht den vollen Zustand. Braucht es eine Grenze, wie die Sitz-Verbindung aus [[ui-concept]]?
- Wo der Ablauf liegt; [[ui-concept]] sah ein Projekt `Games` mit einem Koordinator vor.

## Nicht Teil

Wer ein Spiel in der UI hält ([[ui-first-game]]), der Beobachter mit vollem Zustand ([[ui-watch]]), der Speicher ([[game-persistence]]), Abgaben übers Netz.
