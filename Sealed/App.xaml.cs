using System.Drawing;
using System.Drawing.Text;
using System.Threading;
using System.Windows;
using Sealed.Localization;
using Sealed.ViewModels;
using Sealed.Views;
using WinForms = System.Windows.Forms;

namespace Sealed;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = "Sealed_GoodbyeDPI_SingleInstance_Mutex";
    private const string ShowRequestEventName = "Sealed_GoodbyeDPI_SingleInstance_ShowRequest";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _showRequestEvent;

    private WinForms.NotifyIcon? _notifyIcon;
    private MainViewModel _viewModel = null!;
    private SettingsWindow? _settingsWindow;

    private WinForms.ToolStripMenuItem? _startStopItem;
    private WinForms.ToolStripMenuItem? _settingsItem;
    private WinForms.ToolStripMenuItem? _logsItem;
    private WinForms.ToolStripMenuItem? _serviceInstallItem;
    private WinForms.ToolStripMenuItem? _serviceRemoveItem;
    private WinForms.ToolStripMenuItem? _autoStartItem;
    private WinForms.ToolStripMenuItem? _exitItem;

    // Segoe Fluent Icons glyph codepoints (falls back to Segoe MDL2 Assets on Windows 10, which shares them).
    private const char GlyphPlugConnected = '';
    private const char GlyphPlugDisconnected = '';
    private const char GlyphSettings = '';
    private const char GlyphConsole = '';
    private const char GlyphServer = '';
    private const char GlyphDelete = '';
    private const char GlyphPower = '';
    private const char GlyphDismiss = '';

    private static readonly Color MenuIconColor = Color.FromArgb(226, 232, 240);
    private static readonly Color DangerIconColor = Color.FromArgb(239, 68, 68);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            try
            {
                using var existingInstanceEvent = EventWaitHandle.OpenExisting(ShowRequestEventName);
                existingInstanceEvent.Set();
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                // The running instance hasn't created its event yet; nothing more we can do.
            }

            Shutdown();
            return;
        }

        _showRequestEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowRequestEventName);
        StartShowRequestListener(_showRequestEvent);

        Wpf.Ui.Appearance.ApplicationThemeManager.Apply(Wpf.Ui.Appearance.ApplicationTheme.Dark);

        _viewModel = new MainViewModel();

        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsRunning))
                UpdateTrayIcon();
        };

        _viewModel.ExitRequested += () => Dispatcher.Invoke(ExitApplication);

        LocalizationManager.Instance.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(LocalizationManager.Language) || args.PropertyName == string.Empty)
                RelocalizeTrayMenu();
        };

        CreateTrayIcon();
        UpdateTrayIcon();

        bool startMinimized = e.Args.Contains("--minimized");
        if (!startMinimized)
        {
            ShowSettingsWindow();
        }

        // Silent, non-blocking check so the About tab is already up to date
        // if/when the user opens Settings - no popup on its own.
        _ = Task.Delay(TimeSpan.FromSeconds(5)).ContinueWith(
            _ => _viewModel.CheckForUpdatesCommand.ExecuteAsync(null),
            TaskScheduler.FromCurrentSynchronizationContext());
    }

    private void StartShowRequestListener(EventWaitHandle showRequestEvent)
    {
        var thread = new Thread(() =>
        {
            while (true)
            {
                showRequestEvent.WaitOne();
                Dispatcher.Invoke(ShowSettingsWindow);
            }
        })
        {
            IsBackground = true,
            Name = "SingleInstanceShowListener"
        };
        thread.Start();
    }

    private void CreateTrayIcon()
    {
        var L = LocalizationManager.Instance;

        _notifyIcon = new WinForms.NotifyIcon
        {
            Visible = true,
            Text = "Sealed — GoodbyeDPI Turkey"
        };

        UpdateTrayIconImage(false);

        // Context menu
        var menu = new WinForms.ContextMenuStrip();
        menu.BackColor = Color.FromArgb(22, 27, 34);
        menu.ForeColor = MenuIconColor;
        menu.Renderer = new DarkMenuRenderer();

        _startStopItem = new WinForms.ToolStripMenuItem(L["Tray_Connect"], CreateGlyphIcon(GlyphPlugConnected, MenuIconColor), (_, _) => StartStop());
        _startStopItem.Font = new Font("Segoe UI", 9.5f, System.Drawing.FontStyle.Bold);
        menu.Items.Add(_startStopItem);

        menu.Items.Add(new WinForms.ToolStripSeparator());

        _settingsItem = new WinForms.ToolStripMenuItem(L["Tray_Settings"], CreateGlyphIcon(GlyphSettings, MenuIconColor), (_, _) => ShowSettingsWindow());
        _logsItem = new WinForms.ToolStripMenuItem(L["Tray_Logs"], CreateGlyphIcon(GlyphConsole, MenuIconColor), (_, _) => ShowLogWindow());
        menu.Items.Add(_settingsItem);
        menu.Items.Add(_logsItem);

        menu.Items.Add(new WinForms.ToolStripSeparator());

        _serviceInstallItem = new WinForms.ToolStripMenuItem(L["Tray_InstallService"], CreateGlyphIcon(GlyphServer, MenuIconColor), (_, _) => _viewModel.InstallServiceCommand.Execute(null));
        _serviceRemoveItem = new WinForms.ToolStripMenuItem(L["Tray_RemoveService"], CreateGlyphIcon(GlyphDelete, MenuIconColor), (_, _) => _viewModel.RemoveServiceCommand.Execute(null));
        menu.Items.Add(_serviceInstallItem);
        menu.Items.Add(_serviceRemoveItem);

        menu.Items.Add(new WinForms.ToolStripSeparator());

        _autoStartItem = new WinForms.ToolStripMenuItem(L["Tray_AutoStart"], CreateGlyphIcon(GlyphPower, MenuIconColor), (_, _) => ToggleAutoStart());
        _autoStartItem.Checked = _viewModel.AutoStart;
        menu.Items.Add(_autoStartItem);

        menu.Items.Add(new WinForms.ToolStripSeparator());

        _exitItem = new WinForms.ToolStripMenuItem(L["Tray_Exit"], CreateGlyphIcon(GlyphDismiss, DangerIconColor), (_, _) => ExitApplication());
        _exitItem.ForeColor = DangerIconColor;
        menu.Items.Add(_exitItem);

        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.DoubleClick += (_, _) => ShowSettingsWindow();
    }

    private void RelocalizeTrayMenu()
    {
        var L = LocalizationManager.Instance;
        if (_startStopItem != null) _startStopItem.Text = _viewModel.IsRunning ? L["Tray_Disconnect"] : L["Tray_Connect"];
        if (_settingsItem != null) _settingsItem.Text = L["Tray_Settings"];
        if (_logsItem != null) _logsItem.Text = L["Tray_Logs"];
        if (_serviceInstallItem != null) _serviceInstallItem.Text = L["Tray_InstallService"];
        if (_serviceRemoveItem != null) _serviceRemoveItem.Text = L["Tray_RemoveService"];
        if (_autoStartItem != null) _autoStartItem.Text = L["Tray_AutoStart"];
        if (_exitItem != null) _exitItem.Text = L["Tray_Exit"];
    }

    private void UpdateTrayIcon()
    {
        Dispatcher.Invoke(() =>
        {
            var running = _viewModel.IsRunning;
            UpdateTrayIconImage(running);

            if (_startStopItem != null)
            {
                _startStopItem.Text = running ? LocalizationManager.Instance["Tray_Disconnect"] : LocalizationManager.Instance["Tray_Connect"];
                _startStopItem.Image = CreateGlyphIcon(
                    running ? GlyphPlugDisconnected : GlyphPlugConnected,
                    running ? DangerIconColor : MenuIconColor);
            }

            if (_notifyIcon != null)
            {
                _notifyIcon.Text = running
                    ? "Sealed — Active"
                    : "Sealed — Inactive";
            }
        });
    }

    private void UpdateTrayIconImage(bool running)
    {
        if (_notifyIcon == null) return;

        // A 16x16 status dot: teal/accent when connected, red when disconnected.
        using var bmp = new Bitmap(16, 16);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        var color = running ? Color.FromArgb(0, 212, 170) : Color.FromArgb(239, 68, 68);
        using var brush = new SolidBrush(color);
        g.FillEllipse(brush, 1, 1, 14, 14);

        using var innerBrush = new SolidBrush(Color.FromArgb(80, 255, 255, 255));
        g.FillEllipse(innerBrush, 4, 3, 6, 5);

        var oldIcon = _notifyIcon.Icon;
        _notifyIcon.Icon = Icon.FromHandle(bmp.GetHicon());
        oldIcon?.Dispose();
    }

    private static string? _resolvedIconFontName;

    private static string ResolveIconFontName()
    {
        if (_resolvedIconFontName != null)
            return _resolvedIconFontName;

        using var installed = new InstalledFontCollection();
        var families = new HashSet<string>(installed.Families.Select(f => f.Name), StringComparer.OrdinalIgnoreCase);

        _resolvedIconFontName = families.Contains("Segoe Fluent Icons")
            ? "Segoe Fluent Icons"
            : families.Contains("Segoe MDL2 Assets")
                ? "Segoe MDL2 Assets"
                : "Segoe UI Symbol";

        return _resolvedIconFontName;
    }

    private static Bitmap CreateGlyphIcon(char glyph, Color color)
    {
        var bmp = new Bitmap(16, 16);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Transparent);

        var text = glyph.ToString();
        using var font = new Font(ResolveIconFontName(), 10.5f, System.Drawing.FontStyle.Regular, GraphicsUnit.Point);
        using var brush = new SolidBrush(color);
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, (16 - size.Width) / 2f, (16 - size.Height) / 2f);

        return bmp;
    }

    private async void StartStop()
    {
        await _viewModel.ToggleEngineCommand.ExecuteAsync(null);
    }

    private void ToggleAutoStart()
    {
        _viewModel.AutoStart = !_viewModel.AutoStart;
        if (_autoStartItem != null)
            _autoStartItem.Checked = _viewModel.AutoStart;
    }

    private void ShowSettingsWindow()
    {
        if (_settingsWindow == null || !_settingsWindow.IsLoaded)
        {
            _settingsWindow = new SettingsWindow(_viewModel);
        }

        _settingsWindow.Show();
        _settingsWindow.Activate();
        if (_settingsWindow.WindowState == WindowState.Minimized)
            _settingsWindow.WindowState = WindowState.Normal;
    }

    private void ShowLogWindow()
    {
        var logWindow = new LogWindow(_viewModel);
        logWindow.Show();
    }

    private void ExitApplication()
    {
        _viewModel.Shutdown();
        _notifyIcon?.Dispose();
        _showRequestEvent?.Dispose();
        if (_singleInstanceMutex != null)
        {
            _singleInstanceMutex.ReleaseMutex();
            _singleInstanceMutex.Dispose();
        }
        Shutdown();
    }
}

/// <summary>
/// Custom dark renderer for the context menu strip
/// </summary>
internal class DarkMenuRenderer : WinForms.ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkMenuColors()) { }

    protected override void OnRenderItemText(WinForms.ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = Color.FromArgb(226, 232, 240);
        base.OnRenderItemText(e);
    }
}

internal class DarkMenuColors : WinForms.ProfessionalColorTable
{
    public override Color MenuItemSelected => Color.FromArgb(28, 35, 51);
    public override Color MenuItemSelectedGradientBegin => Color.FromArgb(28, 35, 51);
    public override Color MenuItemSelectedGradientEnd => Color.FromArgb(28, 35, 51);
    public override Color MenuBorder => Color.FromArgb(45, 55, 72);
    public override Color MenuItemBorder => Color.FromArgb(45, 55, 72);
    public override Color ToolStripDropDownBackground => Color.FromArgb(22, 27, 34);
    public override Color ImageMarginGradientBegin => Color.FromArgb(22, 27, 34);
    public override Color ImageMarginGradientMiddle => Color.FromArgb(22, 27, 34);
    public override Color ImageMarginGradientEnd => Color.FromArgb(22, 27, 34);
    public override Color SeparatorDark => Color.FromArgb(45, 55, 72);
    public override Color SeparatorLight => Color.FromArgb(45, 55, 72);
}
