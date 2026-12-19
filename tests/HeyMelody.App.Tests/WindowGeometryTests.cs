using HeyMelodyWindows.App;

/// <summary>Window geometry round-trips so closing and reopening restores the user's size.</summary>
internal static class WindowGeometryTests
{
    public static int Run(string output)
    {
        var passed = 0;
        var oldPath = WindowGeometryPreferences.SettingsPathOverride;
        var path = Path.Combine(output, "window-geometry-" + Guid.NewGuid().ToString("N"), "window-geometry.json");
        WindowGeometryPreferences.SettingsPathOverride = path;
        try
        {
            Check(WindowGeometryPreferences.Load() is null, "missing geometry file loads as null");

            var normal = new WindowGeometry(1024, 720, false, 120, 80);
            WindowGeometryPreferences.Save(normal);
            var loaded = WindowGeometryPreferences.Load();
            Check(loaded is { Width: 1024, Height: 720, Maximized: false, X: 120, Y: 80 },
                "normal geometry round-trips including position");

            var maximized = new WindowGeometry(1024, 720, true, null, null);
            WindowGeometryPreferences.Save(maximized);
            loaded = WindowGeometryPreferences.Load();
            Check(loaded is { Width: 1024, Height: 720, Maximized: true, X: null, Y: null },
                "maximized geometry keeps normal size and drops stale position");

            File.WriteAllText(path, "{not json");
            Check(WindowGeometryPreferences.Load() is null, "corrupt geometry file loads as null");

            File.WriteAllText(path, "{\"width\":\"oops\",\"height\":640}");
            Check(WindowGeometryPreferences.Load() is null, "malformed numbers load as null");

            Console.WriteLine("PASS window geometry persists size across close/reopen");
            passed++;
        }
        finally { WindowGeometryPreferences.SettingsPathOverride = oldPath; }
        return passed;

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("ASSERT FAILED: " + message);
        }
    }
}
