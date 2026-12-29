---
id: learned-bot
title: Kein Bot ist stark genug, um die anderen daran zu eichen
status: done
created: 2026-12-29
updated: 2026-12-29
completed: 2026-12-29
depends_on:
- search-bot
---
## Problem

Der stärkste Bot war `search` (siehe [[search-bot]]). Seine Strategien sind von Hand geschrieben, seine Werte auf wenigen Karten eingestellt, und gegen frühe Angriffe ist er schwach. Wie viel Luft über ihm ist, war unbekannt, und ein neuer Bot hatte nach oben keinen Maßstab.

Dazu kam eine Schwäche der Messung selbst: Die drei Kartentypen ergeben zusammen nur 17 verschiedene Karten. Bots ohne Würfel spielten dieselbe Partie also viele Male, und die Quoten sahen sicherer aus, als sie waren.

## Festgelegt

Am 2026-12-29, vor dem Start:

- **Stärke zählt, nicht Rechenzeit.** Eine einstellbare Rechentiefe ist gut, aber kein Muss.
- **Gelernte Werte sind erlaubt**, wenn sich das Lernen wiederholen lässt, etwa nach einer Regeländerung.
- **`Simulturn.Core` behält dieselben Regeln.** Nur schneller hätte es werden dürfen. Der Versuch brachte rund 3 % und ist verworfen.
- **Die vorhandenen Bots bleiben, wie sie sind.** Sie sind der Maßstab.

## Ergebnis

Der Bot `strategist` steht im Katalog. Sein Aufbau ist in `AGENTS.md` beschrieben, hier steht, was er kann und woher es kommt.

Die Schlussmessung (720 Partien je Gegner, alle verschieden, auf Karten, die in der Entwicklung nie vorkamen, beide Plätze gleich oft):

| Gegner | gewonnen | ohne Sieger | verloren | Siegquote (95 %) |
|---|---|---|---|---|
| `search` | 601 | 18 | 101 | 83,5 % (81 bis 86) |
| `rules` | 695 | 19 | 6 | 96,5 % (95 bis 98) |
| `rules-matter` | 697 | 15 | 8 | 96,8 % (95 bis 98) |
| `rules-scout` | 685 | 25 | 10 | 95,1 % (93 bis 97) |
| `random` | 714 | 5 | 1 | 99,2 % (98 bis 100) |
| `idle` | 720 | 0 | 0 | 100 % |

Zum Vergleich: `search` gewinnt auf denselben Karten 80 bis 83 % gegen die drei Regel-Bots.

Gegen `search` nach Kartentyp, je 120 Partien:

| Karten | HomeOnly | Expansions | Guarded |
|---|---|---|---|
| fast die festen | 111 | 104 | 77 |
| wechselnde | 116 | 103 | 90 |

- **Auf den festen Karten selbst** gibt es gegen `search` nur 34 verschiedene Partien. Er gewinnt 28 davon und verliert 4.
- **Frühe Angriffe** waren die Schwäche von `search`. Gegen einen Bot, der auf einem Feld bleibt und früh angreift (nicht im Katalog), kommt `search` auf 60 %, `strategist` auf 85 % (je rund 400 Partien, eine ohne Sieger zählt halb).
- **Rechenzeit:** im Mittel rund 8 ms je Zug auf einem Effizienzkern, der langsamste Zug 0,1 s. `search` braucht dort 11 ms. Wie tief er rechnet, ist einstellbar (`StrategistBotOptions.Horizon`).

### Woher die Stärke kommt

Er ist aus dem Planer des `search`-Bots entstanden. Die Schritte sind einzeln gemessen, jeweils gegen denselben Bot ohne den Schritt:

- **Gelernte Zahlen.** 36 Zahlen des Planers sind nicht mehr von Hand gesetzt, sondern aus Partien gegen sich selbst gelernt, ein Satz je Kartenart. Beide Seiten spielen mit leicht verschobenen Zahlen, und aus tausenden Partien lässt sich für jede Zahl ablesen, in welche Richtung sie öfter gewinnt. Wichtig ist, dass beide Seiten dabei vorausrechnen, wie im richtigen Spiel: Das brachte noch einmal 55 bis 59 % gegen die Zahlen, die ohne Vorausrechnen gelernt waren.
- **Nur durchrechnen, was eine feste Regel schlecht entscheidet.** Das sind drei Dinge: wie viele Felder er will, wohin die Hauptarmee zieht und welchen Typ er trainiert. Ganze Strategien zu vergleichen, wie `search` es tut, half mit gelernten Zahlen nicht mehr.
- **Den Gegner für so gut halten wie sich selbst.** Der Bot führt für jeden Gegner mit, was der sieht, was der glaubt und was der sich ausrechnet. Vorher nahm er an, der Gegner wisse, welche Typen er trainiert, und könne sie immer kontern. Das brachte 60 %, und je besser der gedachte Gegner rechnet, desto mehr (noch einmal 56 und 55 %).
- **Auf jedem Platz gleich spielen.** Sind zwei Felder gleich gut, nahm der Planer das erste in der Reihenfolge der Koordinaten. Auf dem zweiten Platz war das das vordere, auf dem ersten das hintere. Dort gewann er gegen `search` 77 %, auf dem zweiten 92 %. Jetzt sieht jeder Spieler die Karte von seinem Platz aus und nimmt das vordere. Das brachte 56 %, und auf denselben Kartenarten liegen die Plätze jetzt bei 85 und 87 %.
- **Fehler im Planer.** Eine Armee wartete für immer vor einer neutralen Wache, statt um sie herumzugehen. Ohne Dot sparte er auf eine Axis, die niemand mehr bauen konnte. Er trainierte Dots unter einer gegnerischen Armee, die sie jeden Zug tötete.

### Was nicht geholfen hat

Damit es niemand noch einmal versucht, ohne zu wissen, dass es schon gemessen ist (meist auf rund ± 2 % genau):

- Weiter vorausrechnen. Gegen `search` sind 13 Züge so gut wie 10 (beide 87 %, je 400 Partien). Mit 7 braucht er gut ein Viertel weniger Zeit, gewinnt aber nur 78 %.
- Mehr Drohungen des Gegners, mehrere Vermutungen über seine Armee nebeneinander, ein gedachter Gegner, der so gründlich rechnet wie der Bot selbst.
- Andere Gewichte im Urteil über einen Zustand, ein gelerntes Urteil (siehe [[state-evaluation]]), eines, das erkennt, wenn eine Seite nicht mehr gewinnen kann.
- „Erst warten, dann zuschlagen“ als eigener Plan. Das macht ihn sogar deutlich schwächer (44 bis 46 %).
- Eigene Späher, die nächsten Schritte der Armee einzeln durchrechnen, andere Arten, Materie auszugeben (früher Trainingsgebäude, weniger Dots).

### Die Messung

- Die Arena hat jeden Kartentyp dreimal: so, wie man ihn spielt (`Guarded`), fast so, mit leicht verschobener Materie (`NearGuarded`), und mit wechselnder Größe, Materie, Wachen und Startarmee (`VariedGuarded`). Auf den letzten beiden ist jede Partie eine andere.
- Beide sind nötig. Auf den wechselnden Karten gewann der Bot mit freien Feldern 92 % gegen `search`, auf fast den festen nur 58 %: Er baute das zweite Feld zu selten gleich am Anfang. Deshalb ist eine Zahl von Hand gesetzt: `Fields` auf 2, also zwei Felder von Anfang an. Damit waren es 73 %, mit dem gleichen Spiel auf beiden Plätzen sind es 87 %. Seitdem lernt `learn` je zur Hälfte auf beiden Kartenarten, und 24.000 Partien fanden von dieser Zahl aus nichts Besseres.
- Eine Partie, die genau so verlief wie eine frühere derselben Paarung, zählt nur einmal.
- Die Seeds der Schlussmessung kamen in der Entwicklung nicht vor.
- Die fast festen Karten gehen auf nur 17 zurück, ihre Partien ähneln sich also. Dort ist die wahre Unsicherheit größer, als die Spanne in der Tabelle sagt. Auf den wechselnden Karten allein sind es gegen `search` 86 % (309 von 360), auf den fast festen 81 % (292 von 360).
- Eine Änderung gehört gegen mehrere Gegner gemessen, nicht nur gegen die Fassung davor. Ähnlich starke Fassungen schlagen sich im Kreis: Die mit 7 Zügen Tiefe gewinnt im direkten Duell 62 % gegen die mit 10, ist gegen `search` aber klar schwächer.

## Offen

- **Karten mit Wachen** sind sein schwächster Typ. Auf den fast festen hängt es davon ab, wo das zweite Feld liegt: je nach Lage 42 bis 88 % gegen `search`, bei nur rund 20 Partien je Lage. Eine gemeinsame Ursache ist nicht gefunden.
- **Auf beiden Kartenarten gelernt** sind nur die Zahlen für freie Felder. Die für Karten mit Wachen und für Karten ohne freie Felder stammen von den wechselnden Karten allein. Der Lauf für die Wachen auf beiden Kartenarten ist nach wenigen Minuten abgebrochen, dort kann also noch etwas zu holen sein (`learn --Maps Guarded`, rund anderthalb Stunden).
- **Gelernt wird mit 7 Zügen Tiefe** statt mit 10, um Zeit zu sparen. Ob volle Tiefe bessere Zahlen gäbe, ist nicht gemessen.
- **Partien ohne Sieger.** Gegen die drei Regel-Bots sind es 59 von 2.160, davon 41 auf Karten ohne freie Felder. Beide Seiten tauschen ihre Einheiten ab, bis die Materie der Karte verbraucht ist, und dann fehlen dem Bot ein, zwei Kämpfer für die 30 Panzerung einer Plane. Zehn Züge vorher sieht er das nicht kommen.
- Alle Messungen laufen gegen Bots und zu zweit. Mit drei und sechs Spielern gibt er gültige Befehle, wie gut er dort spielt, ist nicht gemessen.
- Wie er gegen Menschen spielt, ist offen. Er nimmt an, dass sein Gegenüber spielt wie er selbst.
- Die Rechenzeit im Browser ist nicht gemessen.
