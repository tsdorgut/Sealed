using System.IO;
using System.Text.Json;
using CleanDPI.Models;

namespace CleanDPI.Services;

public class SettingsManager
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public AppSettings Load()
    {
        var settings = new AppSettings();
        var path = settings.SettingsFilePath;

        if (!File.Exists(path))
            return settings;

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? settings;
        }
        catch
        {
            return settings;
        }
    }

    public void Save(AppSettings settings)
    {
        var dir = Path.GetDirectoryName(settings.SettingsFilePath)!;
        Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(settings.SettingsFilePath, json);
    }
}
