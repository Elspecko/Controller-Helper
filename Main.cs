using System.Windows.Forms;
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
#if DEBUG
        if (args.Contains("--camera-test")) return Tests.CameraTests();
        if (args.Contains("--test")) return Tests.Run();
#endif
        using var single = new Mutex(true, @"Local\ControllerHelper.Single", out bool first);
        if (!first) { MessageBox.Show("Controller Helper läuft bereits."); return 1; }
        Application.Run(new Dashboard()); return 0;
    }
}
sealed class Dashboard : Form
{
    Profile p;
    LivePad diagram = new();
    int prior;
    Engine engine = new();
    Badge badge = new();
    System.Windows.Forms.Timer timer = new() { Interval = 12 };
    Label device, live, mode, vision, notice;
    Button run;
    KeyCapture table = new();
    ComboBox action, prev, next;
    NumericUpDown zone, delay, pages;
    CheckBox drag, turn, flipX, flipY;
    NumericUpDown cameraZone;
    bool active, registered;
    Scene scene;
    Rectangle last;
    long scan, display;
    static readonly Color ink = Color.FromArgb(15, 18, 28), surface = Color.FromArgb(27, 32, 47), muted = Color.FromArgb(174, 184, 208), accent = Color.FromArgb(118, 240, 201), field = Color.FromArgb(42, 49, 70);
    readonly List<Panel> pagesUI = new();
    readonly List<Button> nav = new();
    internal Panel Navigate(int index)
    {
        for (int i = 0; i < pagesUI.Count; i++)
        {
            pagesUI[i].Visible = i == index;
            nav[i].ForeColor = i == index ? accent : muted;
            nav[i].BackColor = i == index ? field : ink;
        }
        return pagesUI[index];
    }
    T Place<T>(Control parent, T c, int x, int y, int w, int h, string t = "") where T : Control
    {
        if (t != "") c.Text = t; c.SetBounds(x, y, w, h); parent.Controls.Add(c); return c;
    }
    Label Lab(Control a, string t, int x, int y, int w, int h = 30) => Place(a, new Label { TextAlign = ContentAlignment.MiddleLeft }, x, y, w, h, t);
    Button Btn(Control a, string t, int x, int y, int w, Action f)
    {
        var b = Place(a, new Button { BackColor = accent, ForeColor = ink, Font = new Font("Segoe UI Semibold", 10), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand }, x, y, w, 42, t);
        b.UseMnemonic = false; b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => f(); return b;
    }
    readonly bool preview;
    protected override bool ShowWithoutActivation => preview;
    public Dashboard(bool preview = false)
    {
        this.preview = preview;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); Text = "Controller Helper"; Font = new("Segoe UI", 10); ForeColor = Color.FromArgb(238, 242, 252); BackColor = ink;
        ClientSize = new(1040, 686); StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi; AutoScroll = true;
        try { p = preview ? new() : Profile.Load(); } catch { p = new(); MessageBox.Show("Profil nicht lesbar. Standardwerte geladen."); }
        if (!preview) try { Target.Load(); } catch { MessageBox.Show("Bitte das Spielfenster neu auswählen."); }
        engine.P = p;
        var top = Place(this, new Panel { BackColor = surface }, 20, 18, 1000, 148);
        Lab(top, "Controller Helper", 24, 12, 370, 44).Font = new("Segoe UI Semibold", 21);
        mode = Lab(top, "Pausiert", 26, 58, 390); mode.ForeColor = accent;
        device = Lab(top, "Controller suchen …", 26, 96, 370); device.AutoEllipsis = true;
        Place(top, diagram, 398, 11, 330, 128);
        run = Btn(top, "Aktivieren", 770, 29, 203, () =>
        {
            if (active) Pause();
            else if (Target.Current == null) { Navigate(0); notice.Text = "Bitte zuerst ein Spielfenster auswählen."; }
            else if (Save()) { active = true; run.Text = "Pausieren"; run.BackColor = Color.LightSalmon; }
        });
        var selector = Place(top, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 770, 89, 203, 32);
        selector.Items.AddRange(new[] { "Automatisch", "PS4 · DualShock 4", "PS5 · DualSense" });
        selector.SelectedIndex = Math.Clamp(p.Device, 0, 2);
        if (!preview) Pad.Select(selector.SelectedIndex);
        selector.SelectedIndexChanged += (_, _) => { Pause(); p.Device = selector.SelectedIndex; Pad.Select(p.Device); notice.Text = "Gerät gewechselt. Mit Profil speichern übernehmen."; };
        Lab(this, "LIVE", 27, 174, 66, 42).ForeColor = accent;
        live = Lab(this, "", 94, 174, 918, 42); live.ForeColor = muted;
        Panel Tab(string t)
        {
            int i = nav.Count;
            var b = Btn(this, "   " + t, 20, 232 + i * 54, 179, () => Navigate(i));
            b.TextAlign = ContentAlignment.MiddleLeft; b.FlatAppearance.MouseOverBackColor = field;
            nav.Add(b);
            var page = Place(this, new Panel { AutoScroll = true, BackColor = surface }, 211, 227, 809, 375);
            page.Visible = false; pagesUI.Add(page);
            return page;
        }
        var home = Tab("Übersicht"); var map = Tab("Belegung"); var setup = Tab("Bilderkennung"); var opt = Tab("Inventar & Stick");
        Lab(home, "Spielfenster", 24, 14, 500, 40).Font = new("Segoe UI Semibold", 15);
        var target = Place(home, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 26, 65, 521, 34);
        void RefreshTargets()
        {
            target.Items.Clear();
            if (Target.Current != null) target.Items.Add(Target.Current);
            foreach (var item in Target.Windows()) if (item != Target.Current) target.Items.Add(item);
            if (Target.Current != null) target.SelectedIndex = 0;
        }
        if (Target.Current != null) { target.Items.Add(Target.Current); target.SelectedIndex = 0; }
        target.AccessibleName = "Zielfenster"; target.DropDown += (_, _) => RefreshTargets();
        target.SelectionChangeCommitted += (_, _) =>
        {
            if (target.SelectedItem is Target chosen)
            {
                Pause();
                try { chosen.Select(); notice.Text = "Ziel gespeichert. Bilderkennung bei Spielwechsel neu einrichten."; }
                catch (Exception ex) { notice.Text = ex.Message; }
            }
        };
        Lab(home, "Nur bei Fokus aktiv", 568, 58, 225, 40).ForeColor = accent;
        Lab(home, "Fenster aus der Liste wählen. Bei einem Wechsel prüfe bitte die Bildbereiche.", 25, 99, 755, 35).ForeColor = muted;
        void Guide(int x, string title, string body)
        {
            var box = Place(home, new Panel { BackColor = field }, x, 149, 244, 123);
            var label = Lab(box, title, 14, 9, 218, 30); label.ForeColor = accent; label.Font = new("Segoe UI Semibold", 11);
            Lab(box, body, 14, 38, 220, 77);
        }
        Guide(24, "Bewegung", "Linker Stick zum Laufen\nRechter Stick für die Kamera\nX für den Angriff");
        Guide(282, "Inventar", "Touchpad zum Umschalten\nX zum Aufnehmen und Ablegen\nDoppel-X für Rechtsklick");
        Guide(540, "Ritual", "Aktionsbutton einlernen\nEin Druck löst einen Klick aus\nBeide Sticks bleiben aktiv");
        vision = Lab(home, "", 25, 286, 760, 68); vision.ForeColor = muted;
        Place(map, table, 14, 12, 470, 340);
        table.RowHeadersVisible = false; table.AllowUserToAddRows = table.AllowUserToDeleteRows = false;
        table.BackgroundColor = Color.White; table.BorderStyle = BorderStyle.None; table.RowTemplate.Height = 29;
        table.Columns.Add("pad", "Eingabe"); table.Columns.Add("key", "Taste / Kombination");
        table.Columns[0].ReadOnly = true; table.Columns[0].Width = 194; table.Columns[1].Width = 240;
        foreach (DataGridViewColumn c in table.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
        foreach (var n in Pad.Names) table.Rows.Add(n, p.KeysMap.GetValueOrDefault(n, ""));
        table.Prompt = msg => notice.Text = msg;
        table.Commit = (i, value) =>
        {
            string key = Pad.Names[i];
            string old = p.KeysMap.GetValueOrDefault(key, "");
            try
            {
                Chords.Parse(value);
                p.KeysMap[key] = value;
                p.Save();
                table.Rows[i].Cells[1].Value = value;
                notice.Text = key + "   ·   " + (value == "" ? "Belegung entfernt" : value + " gespeichert");
            }
            catch (Exception ex) { p.KeysMap[key] = old; notice.Text = ex.Message; }
        };
        Deactivate += (_, _) => table.Cancel();
        Lab(map, "Rechtes Feld anklicken, dann die\ngewünschten Tasten drücken.\n\nFür Shift+F1 zuerst Shift halten,\ndann F1 drücken. Für Shift allein\ndie Taste wieder loslassen.\n\nDie Belegung wird sofort gespeichert.\nZum Abbrechen daneben klicken.", 500, 10, 295, 225);
        Btn(map, "Belegung entfernen", 500, 255, 240, () => { if (table.CurrentRow != null) table.Commit(table.CurrentRow.Index, ""); });
        Lab(setup, "Spiel in den Vordergrund holen, während der Countdown läuft. Das gewünschte Fenster\nmuss sichtbar und unverdeckt sein. Anschließend die Schrift mit der Maus einrahmen.", 22, 10, 770, 70);
        Btn(setup, "Ritual aufnehmen · 5 s", 22, 90, 245, () => TakeShot(true));
        Btn(setup, "Inventar aufnehmen · 5 s", 285, 90, 250, () => TakeShot(false));
        Lab(setup, "Ritualtaste", 22, 158, 160);
        ComboBox Choice(Control a, int x, int y, int value)
        {
            var c = Place(a, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, x, y, 210, 35);
            c.Items.AddRange(Pad.Names.Take(19).ToArray()); c.SelectedIndex = value; return c;
        }
        action = Choice(setup, 180, 158, p.Action);
        Lab(setup, "Die Erkennung benötigt dieselbe Spielfläche und Fensterposition innerhalb des Spiels.\nNach einer Änderung von Auflösung oder UI-Skalierung neu aufnehmen.\nGespeichert werden nur die Schriftproben und die Positionen.", 22, 215, 765, 105);
        NumericUpDown Number(string name, int y, int min, int max, int value)
        {
            Lab(opt, name, 24, y, 310); return Place(opt, new NumericUpDown { Minimum = min, Maximum = max, Value = value }, 350, y, 135, 32);
        }
        zone = Number("Stick-Totzone (0–127)", 20, 5, 120, p.Zone);
        delay = Number("Doppel-X · Zeitfenster in ms", 65, 150, 500, p.Delay);
        pages = Number("Anzahl der Seitenreiter", 110, 1, 10, p.Pages);
        Lab(opt, "Vorherige Seite", 24, 155, 300); prev = Choice(opt, 350, 155, p.Prev);
        Lab(opt, "Nächste Seite", 24, 200, 300); next = Choice(opt, 350, 200, p.Next);
        drag = Place(opt, new CheckBox { Checked = p.Drag }, 24, 250, 740, 40, "Drag && Drop · linke Maustaste bis zum Ablegen halten");
        Lab(opt, "Bei anderer Seitenanzahl bitte auch die Reiter neu einrahmen.", 24, 298, 740);
        var cam = Tab("Kamera");
        turn = Place(cam, new CheckBox { Checked = p.CameraEnabled }, 24, 12, 750, 36, "Rechter Stick steuert die Kamera über Tastatur");
        var bindings = Place(cam, new KeyCapture(), 24, 62, 384, 166);
        bindings.RowHeadersVisible = false;
        bindings.AllowUserToAddRows = bindings.AllowUserToDeleteRows = false;
        bindings.BackgroundColor = Color.White; bindings.RowTemplate.Height = 32;
        bindings.Columns.Add("dir", "Kamerarichtung"); bindings.Columns.Add("cmd", "Taste");
        bindings.Columns[0].Width = 205; bindings.Columns[1].Width = 150;
        foreach (DataGridViewColumn c in bindings.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
        string[] names = { "←   Links drehen", "→   Rechts drehen", "↑   Nach oben", "↓   Nach unten" };
        for (int i = 0; i < 4; i++) bindings.Rows.Add(names[i], p.CameraKeys[i]);
        bindings.Prompt = msg => notice.Text = msg;
        bindings.Commit = (i, value) =>
        {
            string old = p.CameraKeys[i];
            try
            {
                Chords.Parse(value);
                p.CameraKeys[i] = value;
                p.Save();
                bindings.Rows[i].Cells[1].Value = value;
                notice.Text = names[i] + "   ·   " + value + " gespeichert";
            }
            catch (Exception ex) { p.CameraKeys[i] = old; notice.Text = ex.Message; }
        };
        Deactivate += (_, _) => bindings.Cancel();
        Lab(cam, "Totzone", 442, 65, 136);
        cameraZone = Place(cam, new NumericUpDown { Minimum = 5, Maximum = 110, Value = p.CameraZone }, 606, 65, 124, 32);
        flipX = Place(cam, new CheckBox { Checked = p.FlipX }, 442, 118, 340, 35, "Links und rechts tauschen");
        flipY = Place(cam, new CheckBox { Checked = p.FlipY }, 442, 165, 340, 35, "Oben und unten tauschen");
        Lab(cam, "Tastenfeld anklicken und die passende Taste drücken. Die Änderung wird sofort gespeichert.\nDie Kamera bleibt beim Ritual aktiv und pausiert im Inventarmodus. Ohne Kamerasteuerung\ngelten die normalen Stickbelegungen.", 24, 241, 755, 98);
        Btn(this, "Profil speichern", 20, 625, 179, () => { Pause(); Save(); });
        notice = Lab(this, "Notstopp   Strg + Alt + F12", 226, 613, 785, 63); notice.ForeColor = muted;
        Navigate(0); Style(this);
        timer.Tick += (_, _) => { try { Tick(); } catch (Exception ex) { Pause(); notice.Text = ex.Message; } };
    }
    static void Style(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            if (c is ComboBox combo)
            {
                combo.FlatStyle = FlatStyle.Flat; combo.BackColor = field; combo.ForeColor = Color.White;
                combo.DrawMode = DrawMode.OwnerDrawFixed; combo.ItemHeight = 25;
                combo.DrawItem += (_, e) =>
                {
                    using var bg = new SolidBrush(e.State.HasFlag(DrawItemState.Selected) ? Color.FromArgb(48, 100, 111) : field);
                    e.Graphics.FillRectangle(bg, e.Bounds);
                    var rect = e.Bounds; rect.X += 6; rect.Width -= 8;
                    var text = e.Index >= 0 && e.Index < combo.Items.Count ? combo.Items[e.Index].ToString() : "Spielfenster auswählen …";
                    TextRenderer.DrawText(e.Graphics, text, combo.Font, rect, Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                };
            }
            if (c is NumericUpDown number) { number.BackColor = field; number.ForeColor = Color.White; number.BorderStyle = BorderStyle.FixedSingle; }
            if (c is DataGridView grid)
            {
                grid.BackgroundColor = surface; grid.GridColor = surface; grid.BorderStyle = BorderStyle.None; grid.EnableHeadersVisualStyles = false;
                grid.ColumnHeadersDefaultCellStyle.BackColor = ink; grid.ColumnHeadersDefaultCellStyle.ForeColor = accent;
                grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; grid.ColumnHeadersHeight = 30;
                grid.DefaultCellStyle.BackColor = field; grid.DefaultCellStyle.ForeColor = Color.White;
                grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(48, 100, 111); grid.DefaultCellStyle.SelectionForeColor = Color.White;
                grid.DefaultCellStyle.Padding = new Padding(5, 0, 0, 0);
            }
            if (c is Panel) Style(c);
        }
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e); if (preview) { Tick(); return; }
        registered = Native.RegisterHotKey(Handle, 7, 0x4003, 0x7b);
        notice.Text = registered ? "Notstopp   Strg + Alt + F12     ·     Aktivieren speichert das Profil." : "Notstopp belegt. Zum Pausieren hier klicken.";
        Task.Run(Pad.Read); timer.Start();
    }
    void Pause()
    {
        active = false; engine.Reset(); badge.Hide(); run.Text = "Aktivieren"; run.BackColor = accent;
    }
    bool Save()
    {
        try
        {
            table.EndEdit();
            var map = new Dictionary<string, string>();
            foreach (DataGridViewRow row in table.Rows)
            {
                string s = row.Cells[1].Value?.ToString() ?? "";
                Chords.Parse(s); map.Add((string)row.Cells[0].Value, s);
            }
            if (prev.SelectedIndex == next.SelectedIndex || new[] { 1, 13 }.Contains(prev.SelectedIndex) || new[] { 1, 13 }.Contains(next.SelectedIndex) || action.SelectedIndex == 13)
                throw new Exception("Separate Seitentasten wählen. X und Touchpad sind im Inventar reserviert. Touchpad ist keine Ritualtaste.");
            p.CameraMode = turn.Checked; p.CameraZone = (int)cameraZone.Value;
            p.FlipX = flipX.Checked; p.FlipY = flipY.Checked;
            p.KeysMap = map; p.Delay = (int)delay.Value; p.Pages = (int)pages.Value; p.Zone = (int)zone.Value; p.Drag = drag.Checked;
            p.Action = action.SelectedIndex; p.Prev = prev.SelectedIndex; p.Next = next.SelectedIndex;
            p.Save(); notice.Text = "Gespeichert     ·     " + (registered ? "Notstopp   Strg + Alt + F12" : "Notstopp nicht verfügbar"); return true;
        }
        catch (Exception e) { MessageBox.Show(e.Message, "Profil prüfen"); return false; }
    }
    async void TakeShot(bool ritual)
    {
        Pause(); if (!Save()) return;
        Enabled = false;
        try
        {
            for (int i = 5; i > 0; i--) { notice.Text = $"Spiel jetzt fokussieren … Aufnahme in {i} s"; await Task.Delay(1000); }
            if (!Native.Game(out var r)) throw new Exception("Das gewählte Spielfenster hat keinen Fokus. Bitte erneut versuchen.");
            using var b = Patch.Grab(r);
            Enabled = true; Activate();
            using var dlg = new Setup(b, ritual, p);
            if (dlg.ShowDialog(this) == DialogResult.OK) { p.Save(); notice.Text = "Bildbereiche gespeichert."; } else notice.Text = "Aufnahme verworfen.";
        }
        catch (Exception ex) { notice.Text = ex.Message; }
        finally { Enabled = true; }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam == 7) Pause();
        base.WndProc(ref m);
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        timer.Stop(); Pad.Stop = true; Pause(); Native.UnregisterHotKey(Handle, 7); badge.Dispose(); base.OnFormClosing(e);
    }
    void Tick()
    {
        var pad = Pad.Current; long now = Environment.TickCount64;
        Rectangle r = default; bool game = !preview && Native.Game(out r);
        if (!active || !game || pad == null)
        {
            engine.Reset(); badge.Hide(); scan = 0; scene = default;
        }
        else
        {
            if (last != r) { engine.Reset(); last = r; scan = 0; }
            if (now >= scan || (pad.Mask & ~prior) != 0) { scene = Scene.Scan(p, r); scan = now + 48; }
            prior = pad.Mask;
            engine.Tick(pad, scene, now);
            if (scene.Ritual && !engine.Inventory)
            {
                var a = p.Button.Area; var pos = Badge.MarkerPosition(a); pos.Offset(r.Location); badge.Location = pos;
                badge.Symbol = new[] { "□", "X", "○", "△", "L1", "R1", "L2", "R2", "SH", "OP", "L3", "R3", "PS", "TP", "MIC", "↑", "→", "↓", "←" }[p.Action];
                if (!badge.Visible) { badge.Invalidate(); badge.Show(); }
            }
            else badge.Hide();
        }
        if (now < display) return; display = now + 80;
        diagram.UpdatePad(pad, p.Zone);
        device.Text = pad?.Model ?? Pad.Status;
        live.Text = pad == null ? "USB verbinden oder über Windows Bluetooth koppeln" : $"L  {pad.X,4} / {pad.Y,4}      R  {pad.RX,4} / {pad.RY,4}       " + string.Join("   ", Pad.Names.Where((_, i) => (pad.Directions(p.Zone) & (1 << i)) != 0));
        mode.Text = !active ? "Pausiert   ·   Nur Live-Anzeige" : !game ? "Bereit   ·   Warte auf Spielfokus" : pad == null ? "Warte auf Controller" : !engine.Armed ? "Bitte Stick und Tasten loslassen" : engine.Inventory ? $"Inventar   ·   Seite {engine.Page + 1}   /   Feld {engine.Slot + 1}" : scene.Ritual ? "Spiel   ·   Ritual erkannt" : "Spiel   ·   Aktiv";
        vision.Text = $"Inventar   {(p.Inventory == null ? "Unter Bilderkennung einrichten" : p.InvSize.Width + " × " + p.InvSize.Height)}   {(scene.Inventory ? "sichtbar" : "")}\nRitual   " + (p.Title == null ? "Noch nicht eingerichtet – unter Bilderkennung aufnehmen." : $"{p.RitualSize.Width} × {p.RitualSize.Height}") + (game ? $"    ·    Spielfläche {r.Width} × {r.Height}" : "");
    }
}
