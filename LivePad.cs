using System.Drawing.Drawing2D;
sealed class LivePad : Control
{
    Pad pad;
    int bits;
    public LivePad()
    {
        DoubleBuffered = true;
        BackColor = Color.FromArgb(27, 32, 47);
        AccessibleName = "Controller-Livebild";
    }
    public void UpdatePad(Pad input, int zone)
    {
        int state = input?.Directions(zone) ?? 0;
        if (bits != state || pad?.X != input?.X || pad?.Y != input?.Y || pad?.RX != input?.RX || pad?.RY != input?.RY)
        {
            bits = state; pad = input; Invalidate();
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.ScaleTransform(Width / 230f, Height / 90f);
        using var shell = new SolidBrush(Color.FromArgb(65, 77, 116));
        using var idle = new SolidBrush(Color.FromArgb(32, 39, 62));
        using var on = new SolidBrush(Color.FromArgb(118, 240, 201));
        using var pen = new Pen(Color.White, 1.3f);
        Brush Key(int i) => (bits & (1 << i)) != 0 ? on : idle;
        g.FillEllipse(shell, 16, 14, 73, 71); g.FillEllipse(shell, 141, 14, 73, 71); g.FillRectangle(shell, 48, 14, 134, 52);
        g.FillRectangle(Key(13), 82, 19, 66, 23);
        for (int i = 0; i < 2; i++)
        {
            int x = i == 0 ? 38 : 158;
            g.FillRectangle(Key(6 + i), x, 2, 34, 4); g.FillRectangle(Key(4 + i), x, 8, 34, 5);
            g.FillEllipse(Key(8 + i), i == 0 ? 68 : 154, 23, 8, 10);
            int cx = i == 0 ? 80 : 150;
            g.FillEllipse(Key(10 + i), cx - 15, 47, 30, 30);
            int dx = i == 0 ? pad?.X ?? 0 : pad?.RX ?? 0, dy = i == 0 ? pad?.Y ?? 0 : pad?.RY ?? 0;
            g.FillEllipse(Math.Abs(dx) + Math.Abs(dy) > 40 ? on : shell, cx - 9 + dx / 18, 53 + dy / 18, 18, 18);
        }
        g.FillEllipse(Key(12), 109, 46, 12, 12); g.FillRectangle(Key(14), 110, 60, 10, 3);
        g.FillRectangle(Key(15), 42, 25, 10, 13); g.FillRectangle(Key(16), 53, 39, 13, 10);
        g.FillRectangle(Key(17), 42, 50, 10, 13); g.FillRectangle(Key(18), 28, 39, 13, 10);
        g.FillEllipse(Key(0), 159, 37, 14, 14); g.DrawRectangle(pen, 163, 41, 6, 6);
        g.FillEllipse(Key(1), 175, 53, 14, 14); g.DrawLine(pen, 179, 57, 185, 63); g.DrawLine(pen, 185, 57, 179, 63);
        g.FillEllipse(Key(2), 191, 37, 14, 14); g.DrawEllipse(pen, 195, 41, 6, 6);
        g.FillEllipse(Key(3), 175, 21, 14, 14); g.DrawPolygon(pen, new Point[] { new(182, 24), new(178, 31), new(186, 31) });
    }
}
