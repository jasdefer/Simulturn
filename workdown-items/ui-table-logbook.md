---
id: ui-table-logbook
title: Was in den Zügen geschah, steht im Logbuch
status: done
completed: 2027-01-01
created: 2026-12-20
updated: 2027-01-01
parent: ui
depends_on:
- ui-table-sample-game
- ui-table-closeup
- ui-seat-view
---
## Problem

Am Block blättert man nur einen Zug vor oder zurück, und was in einem Zug geschah, sieht man allein an der Karte. Wer wissen will, wann gekämpft wurde, musste jeden Zug durchblättern. [[ui-table]] sah dafür ein Logbuch vor, mit einem Eintrag pro Zug.

## Entschieden und gebaut (2027-01-01)

**Das Logbuch erzählt, was in jedem Zug geschah.** Jeder Zug hat genau eine Zeile:

- was abgebaut wurde und wie viel Materie man danach hatte,
- was fertig wurde: Einheiten, Gebäude, Forschung,
- jedes Feld, auf dem etwas verloren ging: Kämpfe, zerstörte Gebäude, abgebrochene Befehle. Zwei Kämpfe in einem Zug stehen in derselben Zeile untereinander,
- wer besiegt wurde.

Züge hintereinander, in denen nichts geschah, teilen sich eine Zeile („nothing, 71–251“). Draußen bleiben neue Befehle und Bewegungen: Ein Befehl taucht auf, sobald er fertig ist. Vom Gegner stehen nur Kämpfe und Zerstörungen da, mehr weiß man nicht.

**Zuerst stand hier nur, was man an der Karte nicht mehr sieht**, eine Zeile pro Ereignis (2026-12-31). Gebaut war das eine Kampfübersicht und kein Logbuch: Es sprang von Zug 36 zu 38, und Zug 38 stand zweimal da. Die Sorge, die Kämpfe gingen zwischen leeren Zeilen unter, war falsch: Bis ein Spieler fast geschlagen ist, geschieht in fast jedem Zug etwas.

**Eine Zeile:** In den Spalten der Kämpfe steht links du, rechts alle anderen, jeder in seinem Stift. `12→9` sind die Einheiten vor und nach dem Kampf. Zerstörtes ist rot durchgestrichen, Abgebrochenes dazu gestrichelt. Darüber steht, was die Spalten bedeuten. Der neueste Zug liegt oben.

**Auf dem Tisch** liegt es offen unter dem Post-it. Dort ist wenig Platz: Was neu ist, steht in einer Spalte, und die Materie fehlt, sie steht auf dem Post-it.

- Ein Klick auf eine Zeile blättert den Block zu ihrem Zug und wählt das Feld, auf dem etwas verloren ging, bei mehreren eines mit einem Kampf. Der Zettel des Feldes sagt dann ganz oben, was in diesem Zug dort geschah. Vorher stand das nur auf dem hochgehobenen. Hochgehoben steht darunter, was auf dem Feld vorher geschah: wie im Logbuch auch Zerstörungen und Abbrüche, nicht nur die Kämpfe.
- Der Zug, der oben auf dem Block liegt, ist eingekreist und immer in Sicht.
- Das Logbuch zeigt immer das ganze Spiel, auch zurückgeblättert. Sonst zeigt kein Ding auf dem Tisch etwas aus einem späteren Zug als dem, der oben liegt. Das Logbuch ist aber gerade der Weg zurück zu den späteren.

**Hochgehoben** ist es links eine Tabelle mit allen Spalten: Turn, Income, Matter, Units, Buildings, You, Others. Rechts steht ein Zug ausführlich: was fertig wurde in Worten und jeder Kampf gezeichnet, mit einer kleinen Karte, wo das war und wem welches Feld gehörte. Ein Klick auf eine Zeile tauscht nur, was rechts steht. Ein Knopf legt das Logbuch zurück und blättert zu dem Zug.

„Income“ ist überall, was schon hereinkam: in der Zeile auf dem Weg zu dem Zug, im Verlauf auf dem Post-it. Was der Zug noch bringt, heißt auf dem Post-it „Next income“. Es ist dieselbe Größe, einmal nachher und einmal vorher.

**In einem gezeichneten Kampf stehst du immer links**, überall. Vorher stand der Sieger links, neben der Liste verwirrte das.

**Nichts auf dem Tisch hat einen Scrollbalken.** Ist das Logbuch länger als sein Platz, wird es am Ende blasser und lässt sich trotzdem scrollen. Ein langer Zettel läuft unter die Uhr.

**Kleinere Bildschirme:** Auf dem Handy liegt es mit drei Zeilen zwischen Post-it und Zettel, hochgehoben steht der Zug unter der Liste, und die Liste hat die schmalen Spalten vom Tisch. Unter 1100 Pixel Breite teilt es sich die Spalte mit Zettel und Uhr. Ist das Fenster dort niedriger als 1000 Pixel, liegt es geschlossen neben „Desk“, damit die Höhe dem Zettel bleibt.

Alles kommt aus dem Report auf den Blättern des Spielers (`PlayerTurnReport`). Gezeichnet ist es als „Log: what happened, turn by turn“ ([[ui-concept]]).

## Verworfen

- Eine Zeile pro Ereignis, nur Kämpfe und Verluste: siehe oben.
- Neu entdeckte Gebäude: Man sieht sie auf der Karte.

## Offen

- Eine Taste zum Hochheben ([[ui-hotkeys]]).
- Warum ein Kampf so ausging (Konter, Stärke, Upgrades): Das Kampf-Panel findet seinen Platz neben dem gezeichneten Kampf ([[ui]]).

## Nicht Teil

Das Zeichen für einen Kampf auf der Karte ([[ui-map-fight-mark]]).
