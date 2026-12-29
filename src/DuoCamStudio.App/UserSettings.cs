using System.IO;
using System.Text.Json;

namespace DuoCamStudio.App;

public sealed class UserSettings
{
    public int? Camera1Index { get; set; }
    public int? Camera2Index { get; set; }
    public string Layout { get; set; } = "Picture in Picture";
    public string PipPosition { get; set; } = "Top right";

    private static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DuoCamStudio", "settings.json");

    public static UserSettings Load()
    {
        try { return File.Exists(FilePath) ? JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(FilePath)) ?? new() : new(); }
        catch { return new UserSettings(); }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
