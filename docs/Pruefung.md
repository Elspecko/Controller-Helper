# Technische Beschreibung zur Genehmigung

**Prüfstatus**
Die Freigabe steht aus. Bitte die Nutzung der folgenden Funktionen einzeln bewerten und gegebenenfalls Einschränkungen festlegen.

| Funktion | Verhalten | Quellcode |
| --- | --- | --- |
| Controller | Liest Sony-HID-Berichte über USB oder Bluetooth, fragt bei Bedarf einen erweiterten Bericht an und sucht nach Neuverbindung. | Pad.cs |
| Ziel und Fokus | Listet sichtbare Hauptfenster auf. Vergleicht beim Ausgeben Vordergrundfenster, Prozessname und exakten Fenstertitel. Bei identischen Namen und Titeln sind mehrere Instanzen nicht unterscheidbar. | Target.cs, Input.cs |
| Tastatur | Hält zugeordnete Tasten, einschließlich Kombinationen. Beendet die Ausgabe bei Fokusverlust, Pause und erkannter Trennung. | Input.cs, Camera.cs |
| Bilderkennung | Nimmt beim Einrichten die sichtbare Spielfläche auf und vergleicht während des Spiels ausgewählte Bildausschnitte. Erkennt Dialog, Button, Inventar und markierten Reiter. | Setup.cs, Vision.cs |
| Anzeige | Ein eigenes transparentes, klickdurchlässiges Fenster markiert den erkannten Button. | Setup.cs |
| Mausaktionen | Ein neuer Tastendruck kann auf die eingelernte Buttonmitte klicken. Im Inventar werden Zeiger und Seitenwahl über Rasterkoordinaten gesteuert. Doppel-X klickt rechts. Optional wird die linke Taste beim Verschieben gehalten. | Input.cs |
| Abbruch | Globale Tastenkombination Strg + Alt + F12 oder Pause im Hauptfenster. Freigabe gehaltener Eingaben auch nach Fokusverlust. | Main.cs |

## Rechte und Daten

Der Windows-Release fordert bei jedem Start Administratorrechte an, um Eingaben auch an erhöht gestartete Ziele senden zu können. Die Anforderung ist in app.manifest einsehbar. Das Programm bestätigt keinen UAC-Dialog. Die Testversion verwendet normale Benutzerrechte.

Die App nutzt Windows-Eingabefunktionen, Bildschirmkopien und Fensterinformationen. Sie liest keinen Spielspeicher, verändert keine Spieldateien, injiziert keinen Code und installiert keinen Treiber. Sie enthält keine Funktion zum Umgehen von Schutzmaßnahmen. Es gibt keine automatische Spielschleife und keinen Klick allein durch einen Bildtreffer. Ein gehaltener Stick kann die Feldauswahl wiederholen.

Profil.json enthält Tasten, Optionen und Graustufenproben der markierten Bereiche. Ziel.json enthält den gewählten Fenstertitel und Prozessnamen. Eine optionale lokale Datei Inventar.bin unterstützt ältere Kalibrierungen. Alle drei Dateien bleiben außerhalb des Repositorys. Bildschirmbilder können verdeckende Fenster enthalten. Bei der Einrichtung nur benötigte Bereiche markieren. Die Anwendung enthält keine Telemetrie und überträgt diese Daten nicht.

## Prüfvorschlag

In einer freigegebenen Testumgebung Start in Pause, Fokuswechsel, Notstopp und Trennung prüfen. Danach Tastenkombinationen und Kamera testen. Bei sichtbarem Dialog Bewegung und Kamera gleichzeitig halten und die Aktion einmal drücken. Genau ein Klick sollte erfolgen. Das Inventar muss bis zum Touchpad-Druck im Spielmodus bleiben. Beim Verlassen des Inventars muss ein aktiver Drag enden.

Die mitgelieferten Tests prüfen die Übersetzung der Eingaben in protokollierte Ereignisse. Eine reale Spielprüfung, die Auswertung durch Schutzsoftware und die Entscheidung des Betreibers bleiben separat erforderlich.
