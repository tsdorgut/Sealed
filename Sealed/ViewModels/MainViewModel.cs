using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sealed.Localization;
using Sealed.Models;
using Sealed.Services;
using Application = System.Windows.Application;

namespace Sealed.ViewModels;

public sealed record ModeOption(GoodbyeDpiMode Value, string Label);
public sealed record FragStrategyOption(FragmentationStrategy Value, string Label);
public sealed record LanguageOption(AppLanguage Value, string Label);

public partial class MainViewModel : ObservableObject
{
    private readonly GoodbyeDpiEngine _engine = new();
    private readonly WindowsServiceManager _serviceManager = new();
    private readonly BinaryManager _binaryManager = new();
    private readonly DnsHelper _dnsHelper = new();
    private readonly AutoStartManager _autoStartManager = new();
    private readonly SettingsManager _settingsManager = new();
    private readonly UpdateChecker _updateChecker = new();

    private string? _pendingInstallerUrl;

    private bool _suppressQuickPresetApply;
    private bool _suppressBuilderReactions;

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private string _statusText = "Inactive — Protection disabled";
    [ObservableProperty] private ConfigPreset? _selectedQuickPreset;
    [ObservableProperty] private DnsProvider? _selectedDnsProvider;
    [ObservableProperty] private bool _autoStart;
    [ObservableProperty] private bool _autoSetDnsOnStart = true;
    [ObservableProperty] private bool _autoRestartOnCrash = true;
    [ObservableProperty] private bool _isServiceInstalled;
    [ObservableProperty] private string _currentDnsInfo = "Checking...";
    [ObservableProperty] private bool _isDownloading;
    [ObservableProperty] private int _downloadProgress;
    [ObservableProperty] private string _downloadStatus = string.Empty;
    [ObservableProperty] private string _enginePath = string.Empty;
    [ObservableProperty] private bool _engineReady;
    [ObservableProperty] private string _notificationText = string.Empty;
    [ObservableProperty] private bool _showNotification;

    [ObservableProperty] private bool _isCheckingForUpdate;
    [ObservableProperty] private bool _isDownloadingUpdate;
    [ObservableProperty] private int _updateDownloadProgress;
    [ObservableProperty] private bool _updateAvailable;
    [ObservableProperty] private string _latestVersionTag = string.Empty;
    [ObservableProperty] private string _updateReleaseNotes = string.Empty;
    [ObservableProperty] private string _updateStatusText = string.Empty;

    public string CurrentVersionText => $"v{Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}";

    /// <summary>Raised when a downloaded installer has been launched and Sealed should exit to let it run.</summary>
    public event Action? ExitRequested;

    public ObservableCollection<ConfigPreset> Presets { get; } = new();
    public ObservableCollection<DnsProvider> DnsProviders { get; } = new();
    public ObservableCollection<string> LogLines { get; } = new();
    public ObservableCollection<ModeOption> ModeOptions { get; } = new();
    public ObservableCollection<FragStrategyOption> FragStrategyOptions { get; } = new();

    public ObservableCollection<LanguageOption> LanguageOptions { get; } = new()
    {
        new LanguageOption(AppLanguage.English, "English"),
        new LanguageOption(AppLanguage.Turkish, "Türkçe")
    };

    public PresetBuilderOptions Builder { get; private set; } = new();

    public string GeneratedArguments => Builder.BuildArguments();

    public AppSettings Settings { get; private set; } = new();

    public AppLanguage Language
    {
        get => LocalizationManager.Instance.Language;
        set
        {
            if (LocalizationManager.Instance.Language == value) return;
            LocalizationManager.Instance.Language = value;
            Settings.Language = value.ToString();
            _settingsManager.Save(Settings);
            OnPropertyChanged();
        }
    }

    public MainViewModel()
    {
        foreach (var p in ConfigPreset.GetTurkeyPresets())
            Presets.Add(p);

        foreach (var d in DnsProvider.GetProviders())
            DnsProviders.Add(d);

        LocalizationManager.Instance.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(LocalizationManager.Language) || args.PropertyName == string.Empty)
                RefreshLocalizedOptionLists();
        };

        _engine.OnStatusChanged += running =>
        {
            Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                IsRunning = running;
                StatusText = running ? "Active — Protection enabled" : "Inactive — Protection disabled";
            });
        };

        _engine.OnLogOutput += line =>
        {
            Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                LogLines.Add($"[{DateTime.Now:HH:mm:ss}] {line}");
                while (LogLines.Count > 5000) LogLines.RemoveAt(0);
            });
        };

        RefreshLocalizedOptionLists();
        LoadSettings();
    }

    private void RefreshLocalizedOptionLists()
    {
        var L = LocalizationManager.Instance;

        ModeOptions.Clear();
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Custom, L["Mode_Custom"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Legacy1, L["Mode_Legacy1"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Legacy2, L["Mode_Legacy2"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Legacy3, L["Mode_Legacy3"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Legacy4, L["Mode_Legacy4"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Modern5, L["Mode_Modern5"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Modern6, L["Mode_Modern6"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Modern7, L["Mode_Modern7"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Modern8, L["Mode_Modern8"]));
        ModeOptions.Add(new ModeOption(GoodbyeDpiMode.Modern9, L["Mode_Modern9"]));

        FragStrategyOptions.Clear();
        FragStrategyOptions.Add(new FragStrategyOption(FragmentationStrategy.None, L["Frag_None"]));
        FragStrategyOptions.Add(new FragStrategyOption(FragmentationStrategy.Native, L["Frag_Native"]));
        FragStrategyOptions.Add(new FragStrategyOption(FragmentationStrategy.Reverse, L["Frag_Reverse"]));
    }

    private void LoadSettings()
    {
        Settings = _settingsManager.Load();

        if (string.IsNullOrEmpty(Settings.EnginePath))
            Settings.EnginePath = Settings.DefaultEnginePath;

        EnginePath = Settings.EnginePath;
        AutoStart = _autoStartManager.IsAutoStartEnabled();
        AutoSetDnsOnStart = Settings.AutoSetDnsOnStart;
        AutoRestartOnCrash = Settings.AutoRestartOnCrash;
        IsServiceInstalled = _serviceManager.IsServiceInstalled();

        var language = Settings.Language switch
        {
            nameof(AppLanguage.Turkish) => AppLanguage.Turkish,
            nameof(AppLanguage.English) => AppLanguage.English,
            _ => LocalizationManager.DetectSystemLanguage()
        };
        LocalizationManager.Instance.Language = language;

        _suppressQuickPresetApply = true;
        SelectedQuickPreset = Presets.FirstOrDefault(p => p.Id == Settings.SelectedPresetId) ?? Presets[0];
        _suppressQuickPresetApply = false;

        // Settings.Builder is null when migrating a settings.json saved before the builder
        // existed - reconstruct it from whichever preset id was already persisted so the
        // quick-preset dropdown and the actual generated command agree.
        Builder = Settings.Builder ?? PresetBuilderOptions.CreateForPreset(Settings.SelectedPresetId);
        Settings.Builder = Builder;
        WireBuilderEvents();
        OnPropertyChanged(nameof(Builder));
        OnPropertyChanged(nameof(GeneratedArguments));

        SelectedDnsProvider = DnsProviders.FirstOrDefault(d => d.Name == Settings.SelectedDnsProvider) ?? DnsProviders[0];

        EngineReady = _binaryManager.AreBinariesPresent(EnginePath);
        CurrentDnsInfo = _dnsHelper.GetCurrentDnsInfo();
    }

    private void WireBuilderEvents()
    {
        Builder.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(PresetBuilderOptions.DnsRedirectProviderName))
            {
                var provider = DnsProviders.FirstOrDefault(d => d.Name == Builder.DnsRedirectProviderName);
                if (provider != null)
                {
                    Builder.DnsRedirectIPv4 = provider.PrimaryIPv4;
                    Builder.DnsRedirectIPv6 = provider.PrimaryIPv6;
                }
            }

            if (_suppressBuilderReactions) return;
            OnPropertyChanged(nameof(GeneratedArguments));
            SaveSettings();
        };
    }

    partial void OnSelectedQuickPresetChanged(ConfigPreset? value)
    {
        if (_suppressQuickPresetApply || value == null) return;

        _suppressBuilderReactions = true;
        Builder.CopyFrom(PresetBuilderOptions.CreateForPreset(value.Id));
        _suppressBuilderReactions = false;

        OnPropertyChanged(nameof(GeneratedArguments));
        SaveSettings();
    }

    private void SaveSettings()
    {
        Settings.SelectedPresetId = SelectedQuickPreset?.Id ?? "turkey_standard";
        Settings.Builder = Builder;
        Settings.SelectedDnsProvider = SelectedDnsProvider?.Name ?? "Yandex DNS";
        Settings.AutoSetDnsOnStart = AutoSetDnsOnStart;
        Settings.AutoRestartOnCrash = AutoRestartOnCrash;
        Settings.EnginePath = EnginePath;
        Settings.IsServiceInstalled = IsServiceInstalled;
        Settings.Language = LocalizationManager.Instance.Language.ToString();
        _settingsManager.Save(Settings);
    }

    private string GetCurrentArguments() => Builder.BuildArguments();

    [RelayCommand]
    private async Task ToggleEngineAsync()
    {
        if (IsRunning)
        {
            await _engine.StopAsync();
        }
        else
        {
            if (!EngineReady)
            {
                await DownloadEngineAsync();
                if (!EngineReady) return;
            }

            try
            {
                // Ensure valid DNS (never router DNS) before starting
                if (AutoSetDnsOnStart && SelectedDnsProvider != null)
                {
                    if (_dnsHelper.IsUsingRouterOrLocalDns())
                    {
                        var dnsResult = await _dnsHelper.SetDnsAsync(SelectedDnsProvider);
                        CurrentDnsInfo = _dnsHelper.GetCurrentDnsInfo();
                        if (dnsResult.Success)
                            ShowNotificationMessage($"Auto-applied {SelectedDnsProvider.Name} to prevent ISP poisoning.");
                    }
                }

                _engine.Start(EnginePath, GetCurrentArguments());
                SaveSettings();
            }
            catch (Exception ex)
            {
                ShowNotificationMessage($"Failed to start: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    private async Task DownloadEngineAsync()
    {
        IsDownloading = true;
        var progress = new Progress<(int Percent, string Status)>(p =>
        {
            DownloadProgress = p.Percent;
            DownloadStatus = p.Status;
        });

        var result = await _binaryManager.DownloadAndExtractAsync(EnginePath, progress);
        IsDownloading = false;
        EngineReady = _binaryManager.AreBinariesPresent(EnginePath);

        ShowNotificationMessage(result.Message);
    }

    [RelayCommand]
    private async Task CheckForUpdatesAsync()
    {
        if (IsCheckingForUpdate) return;

        var L = LocalizationManager.Instance;
        IsCheckingForUpdate = true;
        UpdateAvailable = false;
        UpdateStatusText = L["About_CheckingForUpdates"];

        var result = await _updateChecker.CheckForUpdateAsync();
        IsCheckingForUpdate = false;

        if (!result.Success)
        {
            UpdateStatusText = L["About_UpdateCheckFailed"];
            return;
        }

        if (result.IsUpdateAvailable)
        {
            UpdateAvailable = true;
            LatestVersionTag = result.LatestVersion;
            UpdateReleaseNotes = result.ReleaseNotes;
            _pendingInstallerUrl = result.DownloadUrl;
            UpdateStatusText = string.Format(L["About_UpdateAvailable"], result.LatestVersion);
        }
        else
        {
            UpdateStatusText = L["About_UpToDate"];
        }
    }

    [RelayCommand]
    private async Task DownloadAndInstallUpdateAsync()
    {
        if (string.IsNullOrEmpty(_pendingInstallerUrl) || IsDownloadingUpdate) return;

        IsDownloadingUpdate = true;
        var progress = new Progress<(int Percent, string Status)>(p =>
        {
            UpdateDownloadProgress = p.Percent;
            UpdateStatusText = p.Status;
        });

        var (success, pathOrMessage) = await _updateChecker.DownloadInstallerAsync(_pendingInstallerUrl, progress);
        IsDownloadingUpdate = false;

        if (!success)
        {
            ShowNotificationMessage(pathOrMessage);
            return;
        }

        UpdateChecker.LaunchInstaller(pathOrMessage);
        ExitRequested?.Invoke();
    }

    [RelayCommand]
    private async Task SetDnsAsync()
    {
        if (SelectedDnsProvider == null) return;
        var result = await _dnsHelper.SetDnsAsync(SelectedDnsProvider);
        CurrentDnsInfo = _dnsHelper.GetCurrentDnsInfo();
        ShowNotificationMessage(result.Message);
    }

    [RelayCommand]
    private async Task ResetDnsAsync()
    {
        var result = await _dnsHelper.ResetDnsToAutomaticAsync();
        CurrentDnsInfo = _dnsHelper.GetCurrentDnsInfo();
        ShowNotificationMessage(result.Message);
    }

    [RelayCommand]
    private void InstallService()
    {
        if (!EngineReady)
        {
            ShowNotificationMessage("Engine binaries not found. Download them first.");
            return;
        }

        // Stop the process-based engine if running
        if (IsRunning)
            _engine.Stop();

        var result = _serviceManager.InstallService(EnginePath, GetCurrentArguments());
        IsServiceInstalled = _serviceManager.IsServiceInstalled();
        SaveSettings();
        ShowNotificationMessage(result.Message);
    }

    [RelayCommand]
    private void RemoveService()
    {
        var result = _serviceManager.RemoveService();
        IsServiceInstalled = _serviceManager.IsServiceInstalled();
        SaveSettings();
        ShowNotificationMessage(result.Message);
    }

    partial void OnAutoStartChanged(bool value)
    {
        _autoStartManager.SetAutoStart(value);
        Settings.AutoStart = value;
        SaveSettings();
    }

    partial void OnAutoSetDnsOnStartChanged(bool value)
    {
        Settings.AutoSetDnsOnStart = value;
        SaveSettings();
    }

    partial void OnAutoRestartOnCrashChanged(bool value)
    {
        SaveSettings();
    }

    private void ShowNotificationMessage(string message)
    {
        NotificationText = message;
        ShowNotification = true;

        // Auto-hide after 4 seconds
        Task.Delay(4000).ContinueWith(_ =>
        {
            Application.Current?.Dispatcher.InvokeAsync(() => ShowNotification = false);
        });
    }

    public void Shutdown()
    {
        try { _engine.Stop(); } catch { }
        SaveSettings();
    }

    public void ClearLogs()
    {
        LogLines.Clear();
    }
}
