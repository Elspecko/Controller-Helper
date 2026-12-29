using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;

sealed class Patch
{
    public Rectangle Area { get; set; }
    public byte[] Gray { get; set; }
    public static Patch Learn(Bitmap b, Rectangle r)
    {
        using var part = b.Clone(r, PixelFormat.Format32bppArgb);
        var g = Pixels(part);
        if (g.Max() - g.Min() < 45) throw new Exception("Bitte einen Bereich mit gut lesbarer Schrift markieren.");
        return new() { Area = r, Gray = g };
    }
    static byte[] Pixels(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(Point.Empty, b.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            byte[] raw = new byte[d.Stride * b.Height], g = new byte[b.Width * b.Height];
            Marshal.Copy(d.Scan0, raw, 0, raw.Length);
            for (int i = 0; i < g.Length; i++) g[i] = raw[i * 4 + 1];
            return g;
        }
        finally { b.UnlockBits(d); }
    }
    public static Bitmap Grab(Rectangle r)
    {
        var b = new Bitmap(r.Width, r.Height);
        try { using var g = Graphics.FromImage(b); g.CopyFromScreen(r.Location, Point.Empty, r.Size); return b; }
        catch { b.Dispose(); throw; }
    }
    // Older profiles sometimes contain a picture of the mutable item slots.
    // Find the stable heading relative to the calibrated grid instead.
    public static bool HasHeading(byte[] image, int width)
    {
        if (Header == null) return false;
        const int w = 96, h = 18;

        var candidate = new byte[w * h];
        for (int y = 0; y <= image.Length / width - h; y++)
            for (int x = 0; x <= width - w; x++)
            {
                int pos = y * width + x;
                int hits = 0;
                foreach (int i in Bright)
                    if (image[pos + i / w * width + i % w] > 100) hits++;
                if (hits < 12) continue;
                for (int j = 0; j < h; j++) Array.Copy(image, pos + j * width, candidate, j * w, w);
                if (Header.Compare(candidate) > .72) return true;
            }
        return false;
    }
    static readonly Patch Header = Profile.DefaultInventory();
    static readonly int[] Bright = Header == null ? [] : Enumerable.Range(0, 96 * 18).OrderByDescending(i => Header.Gray[i]).Take(20).ToArray();
    public static bool InventoryVisible(Profile p, Rectangle client)
    {
        var bounds = new Rectangle(Point.Empty, client.Size);
        if (p.Inventory == null || !bounds.Contains(p.Grid) || !bounds.Contains(p.Tabs)) return false;
        if (!p.Inventory.Area.IntersectsWith(p.Grid) && client.Size == p.InvSize && p.Inventory.Score(client) > .72) return true;
        if (Header == null) return false;
        var search = new Rectangle(p.Grid.X - 24, p.Grid.Y - 312, 148, 66);
        if (!bounds.Contains(search)) return false;
        search.Offset(client.Location);
        using var sample = Grab(search);
        return HasHeading(Pixels(sample), sample.Width);
    }
    public double Score(Rectangle client, bool button = false)
    {
        var r = Area; r.Offset(client.Location);
        using var b = Grab(r);
        return Compare(Pixels(b), button);
    }
    public double Compare(byte[] curr, bool button = false)
    {
        int width = Area.Width;
        int skip = button && width >= 96 ? 36 : 0;
        double a = 0, b = 0, c = 0, d = 0, e = 0;
        for (int i = 0; i < Gray.Length; i++)
        {
            if (skip > 0 && i % width >= width - skip) continue;
            double x = Gray[i], y = curr[i]; a += x; b += y; c += x * x; d += y * y; e += x * y;
        }
        double n = Gray.Length - skip * Area.Height;
        return (e - a * b / n) / Math.Sqrt(Math.Max(1, (c - a * a / n) * (d - b * b / n)));
    }
}
sealed class Profile
{
    public Dictionary<string, string> KeysMap { get; set; } = new() { { "X", "Leertaste" }, { "Stick ↑", "W" }, { "Stick →", "D" }, { "Stick ↓", "S" }, { "Stick ←", "A" } };
    public bool? CameraMode { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool CameraEnabled => CameraMode ?? !Pad.Names.Skip(23).Any(n => !string.IsNullOrWhiteSpace(KeysMap.GetValueOrDefault(n)));
    public int CameraZone { get; set; } = 28;
    public string[] CameraKeys { get; set; } = ["Q", "E", "G", "T"];
    public int CameraSpeed { get; set; } = 650;
    public bool FlipX { get; set; }
    public bool FlipY { get; set; }
    public int Device { get; set; }
    public int Zone { get; set; } = 52;
    public int Action { get; set; } = 1;
    public int Prev { get; set; } = 4;
    public int Next { get; set; } = 5;
    public bool Drag { get; set; }
    public int Pages { get; set; } = 10;
    public int Delay { get; set; } = 260;
    public Size InvSize { get; set; } = new(1920, 1009);
    public Size RitualSize { get; set; }
    public Patch Inventory { get; set; } = DefaultInventory();
    public Patch Title { get; set; }
    public Patch Button { get; set; }
    public Rectangle Grid { get; set; } = new(1691, 549, 179, 321);
    public Rectangle Tabs { get; set; } = new(1876, 549, 27, 320);
    public static Patch DefaultInventory()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Inventar.bin");
        if (!File.Exists(path) || new FileInfo(path).Length != 96 * 18) return null;
        byte[] g = File.ReadAllBytes(path);
        return new() { Area = new(1689, 261, 96, 18), Gray = g };
    }
    public Point Slot(int i) => Center(Grid, i % 5, i / 5, 5, 9);
    public Point Tab(int i) => Center(Tabs, 0, i, 1, Pages);
    public static Point Center(Rectangle r, int x = 0, int y = 0, int cols = 1, int rows = 1) => new(r.X + (2 * x + 1) * r.Width / (2 * cols), r.Y + (2 * y + 1) * r.Height / (2 * rows));
    public static string FileName => Path.Combine(AppContext.BaseDirectory, "Profil.json");
    public void Save()
    {
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(FileName + ".tmp", FileName, true);
    }
    public static Profile Load() => File.Exists(FileName) ? JsonSerializer.Deserialize<Profile>(File.ReadAllText(FileName)) ?? new() : new();
}
record struct Scene(bool Inventory, bool Ritual, int Page)
{
    public static Scene Scan(Profile p, Rectangle r)
    {
        bool inv = Patch.InventoryVisible(p, r);
        bool ritual = p.RitualSize == r.Size && p.Title != null && p.Button != null && p.Title.Score(r) > .72 && p.Button.Score(r, true) > .69;
        int page = -1;
        if (inv)
        {
            Rectangle t = p.Tabs; t.Offset(r.Location);
            using var b = Patch.Grab(t);
            int best = 0;
            for (int i = 0; i < p.Pages; i++)
            {
                int score = 0;
                for (int y = i * t.Height / p.Pages; y < (i + 1) * t.Height / p.Pages; y++)
                    for (int x = 0; x < t.Width; x += 2)
                    {
                        var c = b.GetPixel(x, y); if (c.R > 60 && c.R > c.G * 1.65) score++;
                    }
                if (score > best) { best = score; page = i; }
            }
        }
        return new(inv, ritual, page);
    }
}
