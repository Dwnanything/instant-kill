using System.Text.Json;

namespace InstantKill;

internal sealed class AppSettings
{
    public int RefreshIntervalSeconds { get; set; } = 3;
    public bool ConfirmBeforeEnding { get; set; } = true;
    public bool ShowOnlyApps { get; set; }
    public bool StartWithWindows { get; set; }

    private static string SettingsPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InstantKill", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath));
                if (settings is not null)
                {
                    settings.RefreshIntervalSeconds = Math.Clamp(settings.RefreshIntervalSeconds, 1, 60);
                    return settings;
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            MessageBox.Show(
                $"InstantKill could not load its settings. Defaults will be used.\n\n{exception.Message}",
                "Settings unavailable",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        return new AppSettings();
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(SettingsPath)!;
        Directory.CreateDirectory(directory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
