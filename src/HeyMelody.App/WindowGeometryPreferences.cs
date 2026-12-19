using System.Text.Json;
using System.Text.Json.Nodes;

namespace HeyMelodyWindows.App;

internal sealed record WindowGeometry(double Width, double Height, bool Maximized, int? X, int? Y);

/// <summary>
/// Persists the main window geometry so a close/reopen cycle restores the user's size
/// instead of resetting to the XAML defaults. Stored separately from preferences.json
/// so settings saves never race with window geometry writes.
/// </summary>
internal static class WindowGeometryPreferences
{
    internal static string? SettingsPathOverride { get; set; }
    private static string SettingsPath => SettingsPathOverride ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HeyMelody", "window-geometry.json");

    internal static WindowGeometry? Load()
    {
        try
        {
            if (JsonNode.Parse(File.ReadAllText(SettingsPath)) is not JsonObject node) return null;
            var width = ReadNumber(node["width"]);
            var height = ReadNumber(node["height"]);
            if (width is null or <= 0 || height is null or <= 0) return null;
            int? x = ReadNumber(node["x"]) is { } xv ? (int)Math.Round(xv) : null;
            int? y = ReadNumber(node["y"]) is { } yv ? (int)Math.Round(yv) : null;
            return new WindowGeometry(width.Value, height.Value,
                node["maximized"]?.GetValueKind() == JsonValueKind.True, x, y);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        { return null; }
    }

    internal static void Save(WindowGeometry geometry)
    {
        string? temporary = null;
        try
        {
            var node = new JsonObject
            {
                ["width"] = geometry.Width,
                ["height"] = geometry.Height,
                ["maximized"] = geometry.Maximized
            };
            if (geometry.X is int x) node["x"] = x;
            if (geometry.Y is int y) node["y"] = y;
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            temporary = SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temporary, node.ToJsonString());
            File.Move(temporary, SettingsPath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        finally
        {
            if (temporary is not null)
                try { File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        }
    }

    private static double? ReadNumber(JsonNode? node)
    {
        if (node is null) return null;
        try { return node.GetValue<double>(); }
        catch (InvalidOperationException) { return null; }
        catch (FormatException) { return null; }
    }
}
