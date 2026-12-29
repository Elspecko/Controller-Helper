using System.Diagnostics;
using System.Text.Json;

sealed record Target(string ProcessName, string Title)
{
    static string PathName => Path.Combine(AppContext.BaseDirectory, "Ziel.json");
    public static Target Current { get; private set; }
    public static void Load()
    {
        Current = null;
        if (File.Exists(PathName)) Current = JsonSerializer.Deserialize<Target>(File.ReadAllText(PathName));
    }
    public void Select()
    {
        File.WriteAllText(PathName + ".tmp", JsonSerializer.Serialize(this));
        File.Move(PathName + ".tmp", PathName, true);
        Current = this;
    }
    public override string ToString() => Title;
    public static IEnumerable<Target> Windows()
    {
        var available = new List<Target>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    if (process.Id == Environment.ProcessId || process.MainWindowHandle == 0) continue;
                    var title = process.MainWindowTitle;
                    if (!string.IsNullOrWhiteSpace(title)) available.Add(new(process.ProcessName, title));
                }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            }
        }
        return available.Distinct().OrderBy(x => x.Title);
    }
}
