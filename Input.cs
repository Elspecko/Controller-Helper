using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text;
static class Native
{
    const string U = "user32.dll";
    [DllImport(U)] public static extern IntPtr GetForegroundWindow();
    [DllImport(U)] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport(U, CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport(U)] static extern bool GetClientRect(IntPtr h, out Rectangle r);
    [DllImport(U)] static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport(U)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint key);
    [DllImport(U)] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport(U)] static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    [DllImport(U)] static extern uint MapVirtualKey(uint key, uint type);
    [DllImport(U)] static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extra);
    [DllImport(U)] static extern IntPtr WindowFromPoint(Point p);
    [DllImport(U)] static extern IntPtr GetAncestor(IntPtr h, uint flags);
    static IntPtr verified;
    static long checkedAt;
    static Target checkedTarget;
    public static bool Game(out Rectangle r)
    {
        r = default; var h = GetForegroundWindow();
        if (h == 0) return false;
        var s = new StringBuilder(256); GetWindowText(h, s, 256);
        var target = Target.Current;
        if (target == null || s.ToString() != target.Title) return false;
        if (target != checkedTarget || h != verified || Environment.TickCount64 - checkedAt > 500)
        {
            GetWindowThreadProcessId(h, out int pid);
            using var proc = Process.GetProcessById(pid);
            if (!proc.ProcessName.Equals(target.ProcessName, StringComparison.OrdinalIgnoreCase)) return false;
            checkedTarget = target; verified = h; checkedAt = Environment.TickCount64;
        }
        Point p = new();
        if (!GetClientRect(h, out r) || !ClientToScreen(h, ref p) || r.Width < 100) return false;
        r.Location = p; return h == GetForegroundWindow();
    }
    public static void Key(Keys k, bool down)
    {
        if (down && !Game(out _)) return;
        uint ext = k is >= Keys.Prior and <= Keys.Down or Keys.Insert or Keys.Delete or Keys.Divide ? 1u : 0;
        keybd_event((byte)k, (byte)MapVirtualKey((uint)k, 0), ext | (down ? 0u : 2u), 0);
    }
    public static void Up(bool right = false) => mouse_event(right ? 16u : 4u, 0, 0, 0, 0);
    public static void Mouse(Point pt, bool click = false, bool right = false, bool hold = false)
    {
        if (!Game(out var r)) return;
        pt.Offset(r.Location);
        bool Valid() => r.Contains(pt) && GetAncestor(WindowFromPoint(pt), 2) == verified && verified == GetForegroundWindow();
        if (!Valid()) return;
        Cursor.Position = pt;
        if (click && Valid() && Cursor.Position == pt)
        {
            mouse_event(right ? 8u : 2u, 0, 0, 0, 0);
            if (!hold) Up(right);
        }
    }
}
sealed class Chords
{
    public static Keys[] Parse(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return [];
        return s.Split('+').Select(v =>
        {
            string t = v.Trim().ToUpperInvariant();
            if (t.Length == 1 && char.IsDigit(t[0])) t = "D" + t;
            switch (t)
            {
                case "STRG": case "CTRL": case "CONTROL": return Keys.ControlKey;
                case "SHIFT": case "UMSCHALT": return Keys.ShiftKey;
                case "ALT": return Keys.Menu;
                case "LEERTASTE": return Keys.Space;
                case "ENTER": return Keys.Return;
            }
            if (!Enum.TryParse<Keys>(t, true, out var k) || !Enum.IsDefined(k) || (int)k < 8 || (int)k > 254 || t.Contains(','))
                throw new Exception("Unbekannte Taste „" + v + "“");
            return k;
        }).Distinct().OrderBy(k => Mod(k) ? 0 : 1).ToArray();
    }
    static bool Mod(Keys k) => k is Keys.Menu or Keys.ControlKey or Keys.ShiftKey;
    readonly List<Keys> held = new();
    public Action<Keys, bool> Emit = Native.Key;
    public void Apply(IEnumerable<Keys> desired)
    {
        var wanted = desired.Distinct().OrderBy(k => Mod(k) ? 0 : 1).ToList();
        foreach (var k in held.AsEnumerable().Reverse().Except(wanted).ToArray()) { Emit(k, false); held.Remove(k); }
        foreach (var k in wanted.Except(held).ToArray()) { Emit(k, true); held.Add(k); }
    }
}
sealed class Engine
{
    public Profile P;

    public Chords Output = new();
    public Action<Point, bool, bool, bool> Mouse = Native.Mouse;
    public Action Release = () => Native.Up();
    public bool Inventory, Dragging;
    public int Slot, Page;
    public bool Armed;
    int last, dir;
    long repeat, pending;
    int target;
    long pageLock;
    public void Reset()
    {
        Output.Apply([]); Exit(); Armed = false; last = 0;
    }
    void Exit()
    {
        if (Dragging) Release();
        Inventory = Dragging = false; pending = 0; dir = 0;
    }
    void Tap(int i, bool right = false)
    {
        if (Dragging) { Release(); Dragging = false; return; }
        Dragging = P.Drag && !right;
        Mouse(P.Slot(i), true, right, Dragging);
    }
    public void Tick(Pad pad, Scene scene, long now)
    {
        int state = pad.Directions(P.Zone);
        if (!Armed) { Armed = state == 0 && (!P.CameraEnabled || pad.RX * pad.RX + pad.RY * pad.RY <= P.CameraZone * P.CameraZone); return; }
        int edge = state & ~last; last = state;
        bool Hit(int i) => i >= 0 && (edge & (1 << i)) != 0;
        bool camera = P.CameraEnabled && !Inventory && !(scene.Inventory && Hit(13));

        if (!scene.Inventory) Exit();
        else if (Hit(13))
        {
            if (Inventory) Exit();
            else { Inventory = true; Slot = 0; Page = Math.Max(scene.Page, 0); Mouse(P.Slot(0), false, false, false); }
        }
        int mask = state;
        if (P.CameraEnabled) mask &= ~(15 << 23);
        if (scene.Inventory) mask &= ~(1 << 13);
        if (Inventory)
        {
            mask &= ~((15 << 19) | 2 | (1 << P.Next) | (1 << P.Prev));
            if (now > pageLock && scene.Page >= 0) Page = scene.Page;
            int direction = (state >> 19) & 15;
            int step = Hit(P.Next) ? 1 : Hit(P.Prev) ? -1 : 0;
            bool move = direction != 0 && (direction != dir || now >= repeat);
            if (pending != 0 && (now >= pending || move || step != 0)) { Tap(target); pending = 0; }
            if (step != 0 && !Dragging)
            {
                Page = (Page + step + P.Pages) % P.Pages; pageLock = now + 400;
                Mouse(P.Tab(Page), true, false, false);
            }
            if (move)
            {
                int x = Math.Clamp(Slot % 5 + ((direction & 2) != 0 ? 1 : (direction & 8) != 0 ? -1 : 0), 0, 4);
                int y = Math.Clamp(Slot / 5 + ((direction & 4) != 0 ? 1 : (direction & 1) != 0 ? -1 : 0), 0, 8);
                Slot = y * 5 + x; Mouse(P.Slot(Slot), false, false, false);
                repeat = now + (dir == direction ? 115 : 330);
            }
            dir = direction;
            if (Hit(1))
            {
                if (Dragging) Tap(Slot);
                else if (pending != 0) { pending = 0; Tap(Slot, true); }
                else { pending = now + P.Delay; target = Slot; }
            }
        }
        else if (scene.Ritual)
        {
            mask &= ~(1 << P.Action);
            if (Hit(P.Action)) Mouse(Profile.Center(P.Button.Area), true, false, false);
        }
        var keys = new List<Keys>();
        for (int i = 0; i < Pad.Names.Length; i++)
            if ((mask & (1 << i)) != 0 && P.KeysMap.TryGetValue(Pad.Names[i], out string s)) keys.AddRange(Chords.Parse(s));
        if (camera) Camera.AddKeys(P, pad, keys);
        Output.Apply(keys);
    }
}
