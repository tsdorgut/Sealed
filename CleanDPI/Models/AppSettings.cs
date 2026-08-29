using System.Text.Json.Serialization;

namespace CleanDPI.Models;

public class AppSettings
{
    public string SelectedPresetId { get; set; } = "turkey_standard";

    // Null when loading a settings.json saved before the builder existed - callers should
    // fall back to PresetBuilderOptions.CreateForPreset(SelectedPresetId) in that case,
    // otherwise a pre-existing preset choice would silently load mismatched builder state.
    public PresetBuilderOptions? Builder { get; set; }
    public string SelectedDnsProvider { get; set; } = "Yandex DNS";
    public bool AutoSetDnsOnStart { get; set; } = true;
    public bool AutoStart { get; set; } = false;
    public bool AutoRestartOnCrash { get; set; } = true;
    public bool MinimizeToTrayOnClose { get; set; } = true;
    public bool StartMinimized { get; set; } = false;
    public string EnginePath { get; set; } = string.Empty;
    public bool IsServiceInstalled { get; set; } = false;
    public string? Language { get; set; }

    [JsonIgnore]
    public string SettingsFilePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CleanDPI", "settings.json");

    [JsonIgnore]
    public string DefaultEnginePath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CleanDPI", "engine");
}
