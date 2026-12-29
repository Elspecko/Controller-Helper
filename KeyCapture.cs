sealed class KeyCapture : DataGridView, IMessageFilter
{
    int row = -1;
    readonly HashSet<Keys> down = new();
    public Action<int, string> Commit;
    public Action<string> Prompt;
    public KeyCapture()
    {
        ReadOnly = true;
        MultiSelect = false;
        CellClick += (_, e) =>
        {
            Cancel();
            if (e.ColumnIndex != 1 || e.RowIndex < 0) return;
            Focus();
            Begin(e.RowIndex);
        };
        CellFormatting += FormatTarget;
        Leave += (_, _) => Cancel();
    }
    internal void Begin(int target)
    {
        row = target;
        Rows[row].Cells[1].Style.SelectionBackColor = Color.DarkCyan;
        Prompt(Rows[row].Cells[0].Value.ToString() + "   •   Jetzt Taste oder Kombination drücken …");
        InvalidateRow(row);
    }
    void FormatTarget(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (row >= 0 && e.RowIndex == row && e.ColumnIndex == 1)
        {
            e.Value = "Jetzt drücken …";
            e.FormattingApplied = true;
        }
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e); Application.AddMessageFilter(this);
    }
    protected override void OnHandleDestroyed(EventArgs e)
    {
        Application.RemoveMessageFilter(this); base.OnHandleDestroyed(e);
    }
    public void Cancel()
    {
        if (row >= 0)
        {
            int old = row; row = -1;
            Rows[old].Cells[1].Style.SelectionBackColor = Color.Empty;
            InvalidateRow(old);
            Prompt("Aufnahme beendet.");
        }
        down.Clear();
    }
    public static string Describe(Keys key, Keys mods)
    {
        var names = new List<string>();
        if ((mods & Keys.Control) != 0) names.Add("Strg");
        if ((mods & Keys.Shift) != 0) names.Add("Shift");
        if ((mods & Keys.Alt) != 0) names.Add("Alt");
        if (key != Keys.None) names.Add(key switch
        {
            Keys.Space => "Leertaste",
            Keys.Return => "Enter",
            >= Keys.D0 and <= Keys.D9 => ((int)key - (int)Keys.D0).ToString(),
            _ => key.ToString()
        });
        return string.Join("+", names);
    }
    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg is not (0x100 or 0x101 or 0x104 or 0x105) || !ContainsFocus) return false;
        var k = (Keys)(int)m.WParam;
        bool up = m.Msg is 0x101 or 0x105;
        return HandlePress(k, up, ModifierKeys);
    }
    internal bool HandlePress(Keys k, bool up, Keys mods)
    {
        if (row < 0)
        {
            if (!down.Contains(k)) return false;
            if (up) down.Remove(k);
            return true;
        }
        bool modifier = k is Keys.ShiftKey or Keys.ControlKey or Keys.Menu;
        if (up && !down.Contains(k)) return true;
        if (!up) down.Add(k);
        if (modifier && !up) return true;

        if (down.Contains(Keys.ControlKey)) mods |= Keys.Control;
        if (down.Contains(Keys.ShiftKey)) mods |= Keys.Shift;
        if (down.Contains(Keys.Menu)) mods |= Keys.Alt;
        if (up) down.Remove(k);
        string value = Describe(modifier ? Keys.None : k, mods);
        int target = row; row = -1;
        Rows[target].Cells[1].Style.SelectionBackColor = Color.Empty;
        InvalidateRow(target);
        Commit(target, value);
        return true;
    }
}
