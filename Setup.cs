class Setup : Form
{
    readonly Bitmap shot;
    readonly PictureBox view = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Cross };
    readonly Label hint = new() { Dock = DockStyle.Top, Height = 54, TextAlign = ContentAlignment.MiddleLeft };
    readonly Button back = new() { Dock = DockStyle.Right, Width = 135, Text = "Zurück" };
    readonly Button next = new() { Dock = DockStyle.Right, Width = 180 };
    readonly Rectangle[] boxes;
    readonly string[] labels;
    int index;
    Point start;
    Rectangle ImageBox
    {
        get
        {
            double f = Math.Min((double)view.Width / shot.Width, (double)view.Height / shot.Height);
            int w = (int)(shot.Width * f), h = (int)(shot.Height * f);
            return new((view.Width - w) / 2, (view.Height - h) / 2, w, h);
        }
    }
    Point ToPixel(Point m)
    {
        var r = ImageBox;
        return new(Math.Clamp((m.X - r.X) * shot.Width / r.Width, 0, shot.Width), Math.Clamp((m.Y - r.Y) * shot.Height / r.Height, 0, shot.Height));
    }
    void UpdateHint()
    {
        hint.Text = $"   {index + 1} / {labels.Length}     {labels[index]}     •     Rahmen mit der Maus ziehen";
        back.Enabled = index > 0; next.Enabled = boxes[index].Width >= 10 && boxes[index].Height >= 7;
        next.Text = index == labels.Length - 1 ? "Übernehmen" : "Weiter →";
        view.Invalidate();
    }
    public Setup(Bitmap b, bool ritual, Profile p)
    {
        shot = b; view.Image = b;
        Text = "Bildbereiche einrichten  ·  " + b.Width + " × " + b.Height;
        Font = new("Segoe UI", 11); WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(20, 30, 46); ForeColor = Color.White;
        labels = ritual ? ["Stabilen Dialogtitel eng markieren", "Gesamten Aktionsbutton mittig markieren"] :
         ["Inventarüberschrift eng markieren", "Gesamtes Fachraster (5 × 9) markieren", "Alle Seitenreiter von oben bis unten markieren"];
        boxes = new Rectangle[labels.Length];
        if (!ritual && p.Inventory != null && p.InvSize == b.Size) boxes = [p.Inventory.Area.IntersectsWith(p.Grid) ? Rectangle.Empty : p.Inventory.Area, p.Grid, p.Tabs];
        if (ritual && p.RitualSize == b.Size && p.Title != null) boxes = [p.Title.Area, p.Button.Area];
        var bar = new Panel { Dock = DockStyle.Bottom, Height = 50 };
        bar.Controls.Add(back); bar.Controls.Add(next);
        Controls.Add(view); Controls.Add(hint); Controls.Add(bar);
        view.MouseDown += (_, e) => start = ToPixel(e.Location);
        view.MouseMove += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            var end = ToPixel(e.Location);
            boxes[index] = new(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(start.X - end.X), Math.Abs(start.Y - end.Y));
            UpdateHint();
        };
        view.Paint += (_, e) =>
        {
            var r = ImageBox;
            e.Graphics.TranslateTransform(r.X, r.Y); e.Graphics.ScaleTransform((float)r.Width / b.Width, (float)r.Height / b.Height);
            using var pen = new Pen(Color.Cyan, 2);
            var a = boxes[index]; e.Graphics.DrawRectangle(pen, a);
            if (!ritual && index > 0)
            {
                int cols = index == 1 ? 5 : 1, rows = index == 1 ? 9 : p.Pages;
                for (int i = 0; i < rows * cols; i++)
                {
                    var q = Profile.Center(a, i % cols, i / cols, cols, rows);
                    e.Graphics.FillEllipse(Brushes.Cyan, q.X - 3, q.Y - 3, 6, 6);
                }
            }
        };
        back.Click += (_, _) => { index--; UpdateHint(); };
        next.Click += (_, _) =>
        {
            try
            {
                if (index == 0 || ritual) Patch.Learn(b, boxes[index]);
                if (!ritual && index == 2 && boxes[0].IntersectsWith(boxes[1])) throw new Exception("Die Überschrift darf das Fachraster nicht überlappen. Bitte mit Zurück korrigieren.");
                if (index < labels.Length - 1) { index++; UpdateHint(); return; }
                if (ritual) { p.Title = Patch.Learn(b, boxes[0]); p.Button = Patch.Learn(b, boxes[1]); p.RitualSize = b.Size; }
                else { p.Inventory = Patch.Learn(b, boxes[0]); p.Grid = boxes[1]; p.Tabs = boxes[2]; p.InvSize = b.Size; }
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        };
        UpdateHint();
    }
}
sealed class Badge : Form
{
    public string Symbol = "X";
    public static Point MarkerPosition(Rectangle button) => button.Width >= 96 && button.Height >= 20
        ? new(button.Right - 33, button.Top + button.Height / 2 - 9)
        : new(button.Left + button.Width / 2 - 9, button.Top - 20);
    public Badge()
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = TransparencyKey = Color.Magenta; ClientSize = new(18, 18); StartPosition = FormStartPosition.Manual;
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x080800A0; return c; } }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(Color.FromArgb(20, 33, 51));
        using var pen = new Pen(Color.FromArgb(123, 202, 255), 1.4f);
        g.FillEllipse(fill, 1, 1, 15.8f, 15.8f);
        g.DrawEllipse(pen, 1, 1, 15.8f, 15.8f);
        if (Symbol == "X")
        {
            g.DrawLine(pen, 5.6f, 5.6f, 12.2f, 12.2f);
            g.DrawLine(pen, 12.2f, 5.6f, 5.6f, 12.2f);
        }
        else
        {
            using var font = new Font("Segoe UI", Symbol.Length > 2 ? 7 : 10, FontStyle.Bold, GraphicsUnit.Pixel);
            TextRenderer.DrawText(g, Symbol, font, ClientRectangle, Color.White, TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }
}
