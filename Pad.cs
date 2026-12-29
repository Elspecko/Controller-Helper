using HidSharp;

sealed class Pad
{
    public static readonly string[] Names = { "Quadrat", "X", "Kreis", "Dreieck", "L1", "R1", "L2", "R2", "Share / Create", "Options", "L3", "R3", "PS", "Touchpad", "Mikrofon", "↑", "→", "↓", "←", "Stick ↑", "Stick →", "Stick ↓", "Stick ←", "Rechts ↑", "Rechts →", "Rechts ↓", "Rechts ←" };
    public int Mask, X, Y, RX, RY;
    public string Model;
    public bool Has(int i) => i >= 0 && (Mask & (1 << i)) != 0;
    public int Directions(int zone)
    {
        int A(int x, int y) => (y < -zone ? 1 : 0) | (x > zone ? 2 : 0) | (y > zone ? 4 : 0) | (x < -zone ? 8 : 0);
        return Mask | A(X, Y) << 19 | A(RX, RY) << 23;
    }
    public static Pad Decode(byte[] b, int n, bool five, bool bt)
    {
        if (n < 10) return null;
        bool full = b[0] == (five ? 0x31 : 0x11);
        if (!full && b[0] != 1) return null;
        int p = full ? (five ? 2 : 3) : 1;
        bool basic = five && !full && (bt || n < 64);
        int k = p + (five && !basic ? 7 : 4);
        if (n <= k + 2) return null;
        int hat = b[k] & 15;
        int m = (b[k] >> 4) | (b[k + 1] << 4) | ((b[k + 2] & (five && !basic ? 7 : 3)) << 12);
        if (hat < 8) m |= new[] { 1, 3, 2, 6, 4, 12, 8, 9 }[hat] << 15;
        return new Pad
        {
            Mask = m,
            X = b[p] - 128,
            Y = b[p + 1] - 128,
            RX = b[p + 2] - 128,
            RY = b[p + 3] - 128,
            Model = (five ? "DualSense" : "DualShock 4") + (full || bt ? " · Bluetooth" : " · USB") + (bt && !full ? " · Basisbericht" : "")
        };
    }
    public static volatile Pad Current;
    public static volatile string Status = "Suche nach Sony-Controller …";
    public static volatile bool Stop;
    public static volatile int Choice;
    public static void Select(int choice)
    {
        Choice = choice; Current = null;
    }
    public static void Read()
    {
        while (!Stop)
        {
            try
            {
                Status = "Kein Controller verbunden";
                foreach (var d in DeviceList.Local.GetHidDevices(0x054c))
                {
                    int selected = Choice;
                    bool five = d.ProductID is 0x0ce6 or 0x0df2;
                    if (selected != 0 && selected != (five ? 2 : 1)) continue;
                    if (!five && d.ProductID is not (0x05c4 or 0x09cc or 0x0ba0)) continue;
                    try
                    {
                        int len = d.GetMaxInputReportLength();
                        if (len < 10) continue;
                        bool bt = len > 64 || d.DevicePath.Contains("bth", StringComparison.OrdinalIgnoreCase);
                        using var stream = d.Open();
                        stream.ReadTimeout = 1100;
                        bool featureRead = false;
                        void RequestExtended()
                        {
                            try
                            {
                                byte[] feature = new byte[Math.Max(41, d.GetMaxFeatureReportLength())];
                                feature[0] = (byte)(five ? 5 : 2); stream.GetFeature(feature);
                            }
                            catch { }
                        }
                        byte[] buf = new byte[len];
                        while (!Stop && selected == Choice)
                        {
                            int n = stream.Read(buf); if (n == 0) break;
                            var pad = Decode(buf, n, five, bt);
                            if (bt && buf[0] == 1 && !featureRead) { featureRead = true; RequestExtended(); }
                            if (pad != null && selected == Choice) Current = pad;
                        }
                    }
                    catch (Exception e) { Status = "HID · " + e.Message; }
                    finally { Current = null; }
                }
            }
            catch (Exception e) { Status = e.Message; }
            Thread.Sleep(650);
        }
    }
}
