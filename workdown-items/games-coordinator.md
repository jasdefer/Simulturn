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

## Entschieden

- Es gibt eine Stelle: Die Abgabe ist der Zug in `Game`. `Game.PlayTurn` entfÃ¤llt; wer alle Befehle schon hat, gibt sie nacheinander ab.
- Die Regel ist ein Wert und reine Funktionen im Core. VerÃ¤nderlich ist nur, wer ein Spiel hÃ¤lt: bei `Match.Play` eine lokale Variable, sonst der Koordinator in `Games`. Wer auf einem Sitz spielt, bekommt vom Koordinator die Sicht und die Antwort auf die Abgabe, nie den vollen Zustand.
- Eine Abgabe ist endgÃ¼ltig. Abgelehnte Befehle zÃ¤hlen nicht als Abgabe und lassen sich korrigieren.
- Ein besiegter Spieler wird nicht erwartet und immer abgelehnt, auch ohne Befehle.
- Eine Abgabe nach dem Spielende ist eine Antwort, kein Fehler.
- Eine Abgabe nennt den Zug ihrer Sicht; fÃ¼r einen anderen Zug wird sie nicht genommen.
- Der offene Zug hÃ¤lt nur den letzten aufgelÃ¶sten Zug und die Abgaben bisher. Die Befehle aller ZÃ¼ge gehÃ¶ren zum Speicher ([[game-persistence]]).

## Offen

- Die Sitz-Verbindung aus [[ui-concept]] (Benachrichtigung bei neuem Zug, Abgaben Ã¼bers Netz) entsteht mit ihrem ersten Nutzer in [[ui-first-game]].
- Die Hilfsfunktion `PlayTurn` der Tests prÃ¼ft die Befehle und ruft `TurnResolution.Resolve`. Sie testet die Regeln eines Zugs, nicht den Ablauf, trÃ¤gt aber noch den alten Namen.

## Nicht Teil

Wer ein Spiel in der UI hält ([[ui-first-game]]), der Beobachter mit vollem Zustand ([[ui-watch]]), der Speicher ([[game-persistence]]), Abgaben übers Netz.
