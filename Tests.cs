using System.Text.Json;
static class Tests
{
    public static int CameraTests()
    {
        var lines = new List<string>();
        void Verify(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            lines.Add("OK   " + name);
        }
        try
        {
            var p = new Profile();
            var log = new List<string>();
            int mouseCount = 0;
            var e = new Engine { P = p, Mouse = (_, _, _, _) => mouseCount++, Release = () => mouseCount++ };
            e.Output.Emit = (k, b) => log.Add(k.ToString() + b);
            long t = 0;
            void Frame(int x = 0, int y = 0, int left = 0, int mask = 0, bool inv = false, bool ritual = false)
                => e.Tick(new Pad { RX = x, RY = y, X = left, Mask = mask }, new Scene(inv, ritual, 0), t += 16);
            p.CameraMode = true; p.FlipX = p.FlipY = false; p.CameraZone = 28;
            Frame(); Frame(9, -10); Verify(!log.Any(), "Totzone");
            Frame(127, 0, 100); Frame(127, 0, 100);
            Verify(log.SequenceEqual(new[] { "DTrue", "ETrue" }), "Gehen und Drehen ohne Wiederholung");
            Frame(); Verify(log.SequenceEqual(new[] { "DTrue", "ETrue", "EFalse", "DFalse" }), "Freigabe");
            log.Clear(); Frame(-110, -90); Verify(log.SequenceEqual(new[] { "QTrue", "GTrue" }), "Links und hoch");
            Frame(0, 100); Verify(log.Last() == "TTrue" && log.Contains("GFalse") && log.Contains("QFalse"), "Unten und Richtungswechsel");
            Frame(0, 100, ritual: true); Verify(log.Last() == "TTrue", "Ritual hält Kamera aktiv");
            p.Button = new Patch { Area = new(10, 10, 154, 45) };
            log.Clear(); Frame(110, 0, 100, 2, ritual: true); Frame(110, 0, 100, 2, ritual: true);
            Verify(log.Contains("ETrue") && log.Contains("DTrue") && mouseCount == 1, "Beide Sticks und genau ein Ritual-Klick");
            Frame(); mouseCount = 0;
            Frame(100, inv: true); Verify(log.Last() == "ETrue", "Inventar nur sichtbar");
            Verify(mouseCount == 0, "Keine Mausaktion durch Kamera");
            Frame(100, mask: 8192, inv: true); Verify(e.Inventory && log.Last() == "EFalse" && mouseCount == 1, "Inventarmodus löst Kamera und wählt Feld");
            Frame(100, inv: true); Verify(log.Last() == "EFalse", "Im Inventarmodus keine Kamera");
            Frame(); p.FlipX = p.FlipY = true; log.Clear(); Frame(90, -90); Verify(log.SequenceEqual(new[] { "QTrue", "TTrue" }), "Achsen tauschen");
            e.Reset(); Verify(log.Last() == "QFalse" && log.Contains("TFalse"), "Stopp löst beide Achsen");
            Frame(); p.CameraKeys[0] = "F6"; Frame(110);
            Verify(log.Last() == "F6True", "Geänderte Kamera-Taste");
            p.KeysMap["L2"] = "Shift+F1"; Frame(110, mask: 64); Verify(log.Contains("F6False") && log.Last() == "F1True", "Keine zusätzliche Kamerataste bei Shift-Kürzel");
            Frame(); p.CameraMode = false; p.KeysMap["Rechts →"] = "F7"; Frame(110);
            Verify(log.Last() == "F7True", "Normale Belegung bei deaktivierter Kamera");
            var copy = JsonSerializer.Deserialize<Profile>(JsonSerializer.Serialize(p));
            Verify(copy.CameraKeys[0] == "F6" && copy.FlipY && !copy.CameraEnabled, "Profil im Speicher");
            return 0;
        }
        catch (Exception ex) { lines.Add("FEHLER " + ex); return 1; }
        finally { File.WriteAllLines("Kameratest.txt", lines); }
    }
    public static int Run()
    {
        var report = new List<string>();
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            report.Add("OK   " + name);
        }
        try
        {
            foreach (bool f in new[] { false, true }) foreach (bool bt in new[] { false, true })
                {
                    var b = new byte[bt ? 78 : 64]; b[0] = (byte)(bt ? (f ? 49 : 17) : 1);
                    int offset = bt ? (f ? 2 : 3) : 1;
                    b[offset] = 230; int j = (f ? 7 : 4) + offset; b[j] = 0x21; b[j + 1] = 0x12; b[j + 2] = 2;
                    var a = Pad.Decode(b, b.Length, f, bt);
                    Check(a.Has(1) && a.Has(5) && a.Has(8) && a.Has(13) && a.Has(15) && a.Has(16) && a.X == 102, a.Model + " X, Touchpad, R1, Share, diagonales Steuerkreuz, Stick");
                }
            Check(Pad.Decode([1], 1, true, false) == null, "Unvollständiger Bericht");
            Check(KeyCapture.Describe(Keys.F1, Keys.Shift) == "Shift+F1", "Direkte Eingabe Shift+F1");
            Check(KeyCapture.Describe(Keys.F2, Keys.Alt | Keys.Control) == "Strg+Alt+F2", "Direkte Eingabe Strg+Alt+F2");
            Check(KeyCapture.Describe(Keys.None, Keys.Control) == "Strg", "Strg allein");
            var p = new Profile();
            var rectangle = new Rectangle(0, 0, 154, 45);
            var position = Badge.MarkerPosition(rectangle);
            Check(rectangle.Contains(new Rectangle(position, new Size(18, 18))), "Symbol innerhalb des Buttons");
            var probe = Enumerable.Range(0, 154 * 45).Select(i => (byte)(i % 239)).ToArray();
            p.Inventory = new Patch { Area = rectangle, Gray = probe };
            var overlaid = (byte[])probe.Clone();
            for (int y = position.Y; y < position.Y + 18; y++) Array.Fill(overlaid, (byte)255, y * 154 + position.X, 18);
            Check(p.Inventory.Compare(overlaid, true) > .999, "Symbol beeinflusst Erkennung nicht");
            Check(p.Inventory.Compare(new byte[probe.Length], true) < .1, "Leeres Bild abgewiesen");
            p.Button = new Patch { Area = new(1120, 700, 60, 24), Gray = [1, 2] };
            p = JsonSerializer.Deserialize<Profile>(JsonSerializer.Serialize(p));
            Check(p.InvSize.Width == 1920 && p.Button.Area.Width == 60 && p.Inventory.Compare(probe) > .72 && p.KeysMap["X"] == "Leertaste", "Profil serialisiert und gelesen");
            List<string> log = [];
            var e = new Engine { P = p, Mouse = (pos, c, r, h) => log.Add((c ? r ? "R" : h ? "Drag" : "L" : "M") + pos.X), Release = () => log.Add("Up") };
            e.Output.Emit = (k, d) => log.Add((d ? "+" : "-") + k);
            e.Output.Apply(Chords.Parse("F1+Alt")); e.Output.Apply(Chords.Parse("Alt+F2")); e.Output.Apply([]);
            Check(string.Join(" ", log) == "+Menu +F1 -F1 +F2 -F2 -Menu", "Alt geteilt und zuletzt losgelassen");
            Check(Chords.Parse("Shift+F1").Length == 2 && Chords.Parse("Strg+2")[1] == Keys.D2, "Shift und Strg");
            bool invalid = false; try { Chords.Parse("FalscheTaste"); } catch { invalid = true; }
            Check(invalid, "Ungültige Taste abgewiesen");
            log.Clear();
            var s = new Scene(true, false, 3);
            long t = 0;
            void Tick(int mask = 0, int x = 0, int dt = 16) => e.Tick(new Pad { Mask = mask, X = x }, s, t += dt);
            Tick(2); Check(log.Count == 0, "Neutralstellung erforderlich");
            Tick(); Tick(2); Tick(); Check(!e.Inventory && string.Join(" ", log) == "+Space -Space", "Inventar sichtbar, weiter Angriff");
            log.Clear(); s = new(true, true, 3); Tick(2, 90); Tick(2, 90); Tick();
            Check(string.Join(" ", log) == "L1150 +D -D", "Ritual einmalig und Bewegung");
            s = new(true, false, 3); Tick(2); Tick(); Check(log.Last() == "-Space", "Zurück zum Angriff");
            Tick(8192); Tick(); Check(e.Inventory && e.Page == 3, "Touchpad öffnet Modus auf IV");
            log.Clear(); Tick(2); Tick(); Tick(2); Tick(); Check(log.Count == 1 && log[0].StartsWith("R"), "Doppel-X nur Rechtsklick");
            log.Clear(); Tick(2); Tick(0, 90); Tick(); Tick(2); Tick(0, 0, 350);
            Check(e.Slot == 1 && string.Join(" ", log) == "L1708 M1744 L1744", "Aufnehmen, bewegen, ablegen");
            Tick(32); Tick(); Check(e.Page == 4, "Nächste Seite");
            for (int i = 0; i < 5; i++) { Tick(32); Tick(); }
            Check(e.Page == 9, "Seite X"); Tick(32); Tick(); Check(e.Page == 0, "Wechsel X zu I");
            Tick(8192); Tick(); Check(!e.Inventory, "Touchpad verlässt Modus");
            s = default; Tick(8192); Tick(); Check(!e.Inventory, "Ohne Inventar kein Wechsel");
            s = new(true, false, 0); p.Drag = true; Tick(8192); Tick(); Tick(2); Tick(0, 0, 300);
            Check(e.Dragging, "Drag aktiv"); s = default; Tick(); Check(!e.Inventory && log.Last() == "Up", "Schließen löst Drag");
            Tick(2); e.Reset(); Check(log.Last() == "-Space" && !e.Armed, "Stopp löst Angriff");
            p.Drag = false; s = new(true, false, 0); Tick(); Tick(8192); Tick(); Tick(2); log.Clear(); e.Reset(); Tick(0, 0, 500); Tick();
            Check(log.Count == 0, "Stopp verwirft vorgemerkten Klick");
            p.Action = 0; s = new(false, true, -1); Tick(1); Tick(); Check(log.SequenceEqual(new[] { "L1150" }), "Andere Ritualtaste");
            log.Clear(); Tick(2); Tick(); Check(log.SequenceEqual(new[] { "+Space", "-Space" }), "X bleibt bei anderer Ritualtaste frei");
            using var sample = new Bitmap(260, 50);
            using (var g = Graphics.FromImage(sample)) { g.Clear(Color.Black); g.DrawString("Ritual starten", SystemFonts.DefaultFont, Brushes.White, 8, 7); }
            var region = new Rectangle(0, 0, 140, 30);
            var samplePatch = Patch.Learn(sample, region);
            Check(samplePatch.Compare(Patch.Learn(sample, region).Gray) > .99, "Synthetische Ritualschrift eingelernt");
            using var ui = new Dashboard(true) { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new(-30000, -30000) };
            ui.Show(); Application.DoEvents(); ui.Refresh(); using var bmp = new Bitmap(ui.Width, ui.Height);
            ui.DrawToBitmap(bmp, new Rectangle(0, 0, ui.Width, ui.Height)); bmp.Save("TestUI.png");
            for (int i = 1; i < 5; i++) { ui.Navigate(i); Application.DoEvents(); ui.Refresh(); ui.DrawToBitmap(bmp, new Rectangle(Point.Empty, ui.Size)); bmp.Save("TestUI" + i + ".png"); }
            var grid = ui.Navigate(1).Controls.OfType<KeyCapture>().Single();
            var recorded = new List<string>();
            grid.Commit = (_, name) => recorded.Add(name);
            grid.Begin(1);
            grid.HandlePress(Keys.ShiftKey, false, Keys.Shift);
            grid.HandlePress(Keys.F1, false, Keys.Shift);
            grid.HandlePress(Keys.F1, false, Keys.Shift);
            grid.HandlePress(Keys.F1, true, Keys.Shift);
            grid.HandlePress(Keys.ShiftKey, true, Keys.None);
            Check(grid.ReadOnly && recorded.SequenceEqual(new[] { "Shift+F1" }), "Tabellenfeld erkennt gehaltenes Shift+F1 einmal ohne Texteingabe");
            grid.Begin(1); grid.HandlePress(Keys.ControlKey, false, Keys.Control); grid.HandlePress(Keys.ControlKey, true, Keys.None);
            Check(recorded.Last() == "Strg", "Einzelner Modifikator bei Freigabe");
            using var dialog = new Setup(bmp, true, p);
            Check(ui.Controls.Count >= 5, "Hauptfenster und Kalibrierung konstruiert");
            Check(ui.Controls.OfType<Panel>().SelectMany(a => a.Controls.OfType<Label>()).Any(l => l.Text.Contains("Pausiert")), "Start in Pause");
            report.Add("Bestanden: " + report.Count(x => x.StartsWith("OK "))); return 0;
        }
        catch (Exception ex) { report.Add("FEHLER " + ex); return 1; }
        finally { File.WriteAllLines("Testbericht.txt", report); }
    }
}
