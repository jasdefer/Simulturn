---
id: games-coordinator
title: Ein Spieler kann seine Befehle nicht allein abgeben
status: done
created: 2026-12-15
updated: 2026-12-20
completed: 2026-12-20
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

## Entschieden

- Es gibt eine Stelle: Die Abgabe ist der Zug in `Game`. `Game.PlayTurn` entfällt; wer alle Befehle schon hat, gibt sie nacheinander ab.
- Der Ablauf ist keine Regel, sondern Infrastruktur um die Regeln: eine veränderliche Klasse `Game` im Core (`Play`), die die Abgaben sammelt und die Regeln aufruft. Sie ist die einzige Stelle, die ein Spiel hält; `Match.Play`, die Konsole und später die UI benutzen sie. Einen eigenen Koordinator gibt es nicht. Das leere Projekt `Simulturn.Games` ist entfernt; ein Projekt für die Sitze entsteht mit seinem ersten Typ in [[ui-first-game]].
- Eine Abgabe ist endgültig. Abgelehnte Befehle zählen nicht als Abgabe und lassen sich korrigieren.
- Ein besiegter Spieler wird nicht erwartet und immer abgelehnt, auch ohne Befehle.
- Eine Abgabe nach dem Spielende ist eine Antwort, kein Fehler.
- Eine Abgabe nennt den Zug ihrer Sicht; für einen anderen Zug wird sie nicht genommen.
- `Game` hält nur den letzten aufgelösten Zug und die Abgaben des offenen Zugs. Die Befehle aller Züge gehören zum Speicher ([[game-persistence]]).

## Offen

- Die Sitz-Verbindung aus [[ui-concept]] (Benachrichtigung bei neuem Zug, Abgaben übers Netz) entsteht mit ihrem ersten Nutzer in [[ui-first-game]].

## Nicht Teil

Wer ein Spiel in der UI hält ([[ui-first-game]]), der Beobachter mit vollem Zustand ([[ui-watch]]), der Speicher ([[game-persistence]]), Abgaben übers Netz.
