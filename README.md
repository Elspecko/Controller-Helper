# Controller Helper

Windows-Anwendung für DualShock 4 und DualSense. Sie übersetzt Eingaben eines einzelnen Controllers in Tastatur- und Mausbefehle für ein ausgewähltes Spielfenster. Die App startet pausiert. Das Projekt ist unabhängig von einem bestimmten Server.

![Übersicht mit Live-Anzeige und Auswahl des Spielfensters](docs/overview.png)

## Vor dem Einsatz

Vor dem Einsatz die Regeln des jeweiligen Spiels prüfen und eine Freigabe einholen. Die [technische Beschreibung zur Prüfung](docs/Pruefung.md) erklärt Eingaben, Bildschirmaufnahme, Administratorrechte und Grenzen. Eine Genehmigung ist nicht Teil dieses Projekts.

## Start

1. Unter Windows x64 den gesamten Release-Ordner in ein beschreibbares Verzeichnis entpacken und ControllerHelper.exe öffnen. Die Release-Version fordert über die Windows-Benutzerkontensteuerung Administratorrechte an. Die Laufzeit ist enthalten.
2. Controller per USB-Datenkabel verbinden oder über Windows Bluetooth koppeln. Die Live-Anzeige funktioniert schon in Pause.
3. Das Spiel starten. Unter **Übersicht** das Spielfenster auswählen. Die Auswahl wird lokal gespeichert. Bei geändertem Titel erneut auswählen.
4. Unter **Belegung** ein rechtes Feld anklicken und die gewünschte Taste drücken. Für Shift+F1 zuerst Shift halten und dann F1 drücken. Für eine einzelne Umschalttaste diese drücken und loslassen. Die Änderung wird sofort gespeichert.
5. **Aktivieren** speichert die übrigen Einstellungen. Im Spiel alle Tasten und Sticks kurz loslassen. Bei Fokusverlust werden gehaltene Eingaben gelöst.
6. **Strg + Alt + F12** pausiert die Ausgabe. Sollte der Hotkey belegt sein, meldet die App dies. Zur App wechseln und **Pausieren** funktioniert auch dann.

## Steuerung

| Eingabe | Standard |
| --- | --- |
| Linker Stick | Bewegung über W A S D |
| Rechter Stick | Kamera über Q und E sowie G und T |
| X | Leertaste oder bei erkannter Aktion ein Linksklick |
| Touchpad-Klick | Bei sichtbarem Inventar den Inventarmodus ein- oder ausschalten |
| Linker Stick im Inventar | Feld wählen, zum Wiederholen halten |
| X im Inventar | Aufnehmen oder ablegen |
| Doppel-X im Inventar | Ein Rechtsklick |
| L1 und R1 im Inventar | Zur vorigen oder nächsten Seite wechseln |

Unter **Kamera** lassen sich die vier Tasten, die Totzone und die Achsen ändern. Der rechte Stick bewegt den Mauszeiger nicht. Die Drehgeschwindigkeit bestimmt das Spiel. Beim Ritual bleiben beide Sticks aktiv. Im Inventarmodus und bei gleichzeitigen Belegungen mit Strg, Alt oder Shift pausieren die Kameratasten. Eine ausgeschaltete Kamera gibt die vier Richtungen für normale Tastenbelegungen frei.

## Bildbereiche einrichten

Das öffentliche Paket enthält keine Spielbilder. Ohne Einrichtung funktionieren die normalen Tastenbelegungen. Die zusätzlichen Aktionen benötigen ein passendes Layout. Beim Wechsel des Spiels, der Auflösung oder der UI-Skalierung neu einrichten.

- **Ritual** bezeichnet einen frei wählbaren Dialog mit einem Aktionsbutton. Den Dialog öffnen, unter Bilderkennung die Aufnahme starten und innerhalb von fünf Sekunden das Spiel fokussieren. Den Titel eng und dann den gesamten Button einrahmen. Der Klick trifft die Rahmenmitte. Das kleine Symbol erscheint bei ausreichendem Platz am rechten Innenrand, sonst oberhalb. Ein erkannter Dialog löst allein keinen Klick aus.
- **Inventar** benötigt ein Raster mit 5 Spalten und 9 Zeilen sowie 1 bis 10 senkrechten Seitenreitern. Erst die Anzahl einstellen. Im Standbild die unveränderliche Überschrift, das vollständige Raster und die Reiter getrennt markieren. Punkte zeigen die Feldmitten. Die Seitenerkennung nutzt eine rote Hervorhebung. Ohne Treffer beginnt die Zählung auf Seite 1.
- Ein Einzelklick wartet standardmäßig 260 ms auf ein zweites X oder bis zum nächsten Bewegungsschritt. Optional hält Drag & Drop die linke Maustaste bis zum Ablegen. Schließen des Inventars beendet den Modus.

Bildvergleich und Overlay benötigen sichtbare, unverdeckte Bereiche. Exklusives Vollbild und andere Oberflächen können die Erkennung stören. Das Spiel kann synthetische Eingaben ablehnen oder eigene Controller-Eingaben parallel verarbeiten.

## Entwicklung

Windows x64, .NET 8 SDK und NuGet-Zugang für HidSharp 2.1.0 werden zum Bauen benötigt. In PowerShell im Projektordner ausführen.

~~~powershell
./build.ps1
~~~

Das Skript baut Debug, führt die isolierten Funktionstests aus und erstellt anschließend die portable Release-Version unter publish. Tests verwenden synthetische Controllerberichte und Bilddaten. Eine Veröffentlichung oder ein Start der erhöhten App erfolgt dabei nicht.

Abhängigkeiten und Hinweise stehen in [licenses](licenses). HidSharp 2.1.0, Copyright 2010–2019 James Bellinger, Apache License 2.0. Die beigefügten Lizenzen gelten für die jeweiligen Komponenten. Für den eigenen Projektcode ist noch keine Lizenz festgelegt.
