using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CleanDPI.Models;

public enum GoodbyeDpiMode
{
    Custom,
    Legacy1,
    Legacy2,
    Legacy3,
    Legacy4,
    Modern5,
    Modern6,
    Modern7,
    Modern8,
    Modern9
}

public enum FragmentationStrategy
{
    None,
    Native,
    Reverse
}

/// <summary>
/// Structured, editable model behind the CLI arguments passed to goodbyedpi.exe. Mirrors the real
/// flags documented at https://github.com/ValdikSS/GoodbyeDPI - a "Base Mode" contributes the legacy/modern
/// modeset shortcut (or nothing, for Custom), and everything else layers independently on top, matching how
/// the original bundled presets actually combine flags (e.g. "-9 --set-ttl 3").
/// </summary>
public partial class PresetBuilderOptions : ObservableObject
{
    [ObservableProperty] private GoodbyeDpiMode _mode = GoodbyeDpiMode.Modern9;

    // Fake Request Mode tricks - independently combinable, layered on top of any base mode.
    [ObservableProperty] private bool _useFixedTtl;
    [ObservableProperty] private int _fixedTtlValue = 3;
    [ObservableProperty] private bool _useAutoTtl;
    [ObservableProperty] private string _autoTtlProfile = "1-4-10";
    [ObservableProperty] private bool _useMinTtl;
    [ObservableProperty] private int _minTtlValue = 3;
    [ObservableProperty] private bool _useWrongChecksum;
    [ObservableProperty] private bool _useWrongSequence;

    // Independent extras.
    [ObservableProperty] private bool _blockQuic;
    [ObservableProperty] private bool _limitMaxPayload;
    [ObservableProperty] private bool _blockPassiveDpi;

    // Only meaningful when Mode == Custom - the numbered modesets already fix these internally.
    [ObservableProperty] private bool _useHttpFrag;
    [ObservableProperty] private int _httpFragValue = 2;
    [ObservableProperty] private bool _useHttpsFrag;
    [ObservableProperty] private int _httpsFragValue = 2;
    [ObservableProperty] private FragmentationStrategy _fragStrategy = FragmentationStrategy.None;
    [ObservableProperty] private bool _replaceHostCase;
    [ObservableProperty] private bool _removeHeaderSpace;
    [ObservableProperty] private bool _mixHostCase;
    [ObservableProperty] private bool _extraSpace;
    [ObservableProperty] private bool _parseAllPorts;

    // DNS redirect at the goodbyedpi process level (distinct from the OS adapter DNS on the DNS tab).
    [ObservableProperty] private bool _useDnsRedirect;
    [ObservableProperty] private string _dnsRedirectProviderName = string.Empty;
    [ObservableProperty] private string _dnsRedirectIPv4 = string.Empty;
    [ObservableProperty] private string _dnsRedirectIPv6 = string.Empty;
    [ObservableProperty] private int _dnsRedirectPort = 1253;

    // Power-user escape hatch: type the exact command line yourself.
    [ObservableProperty] private bool _isRawOverrideEnabled;
    [ObservableProperty] private string _rawArguments = string.Empty;

    public string BuildArguments()
    {
        if (IsRawOverrideEnabled)
            return RawArguments;

        var parts = new List<string>();

        switch (Mode)
        {
            case GoodbyeDpiMode.Legacy1: parts.Add("-1"); break;
            case GoodbyeDpiMode.Legacy2: parts.Add("-2"); break;
            case GoodbyeDpiMode.Legacy3: parts.Add("-3"); break;
            case GoodbyeDpiMode.Legacy4: parts.Add("-4"); break;
            case GoodbyeDpiMode.Modern5: parts.Add("-5"); break;
            case GoodbyeDpiMode.Modern6: parts.Add("-6"); break;
            case GoodbyeDpiMode.Modern7: parts.Add("-7"); break;
            case GoodbyeDpiMode.Modern8: parts.Add("-8"); break;
            case GoodbyeDpiMode.Modern9: parts.Add("-9"); break;
            case GoodbyeDpiMode.Custom:
                if (ReplaceHostCase) parts.Add("-r");
                if (RemoveHeaderSpace) parts.Add("-s");
                if (MixHostCase) parts.Add("-m");
                if (ExtraSpace) parts.Add("-a");
                if (ParseAllPorts) parts.Add("-w");
                if (UseHttpFrag) parts.Add($"-f {HttpFragValue}");
                if (UseHttpsFrag) parts.Add($"-e {HttpsFragValue}");
                if (FragStrategy == FragmentationStrategy.Native) parts.Add("--native-frag");
                else if (FragStrategy == FragmentationStrategy.Reverse) parts.Add("--reverse-frag");
                break;
        }

        if (BlockPassiveDpi) parts.Add("-p");
        if (BlockQuic) parts.Add("-q");
        if (LimitMaxPayload) parts.Add("--max-payload");

        if (UseFixedTtl) parts.Add($"--set-ttl {FixedTtlValue}");
        if (UseAutoTtl)
        {
            parts.Add(string.IsNullOrWhiteSpace(AutoTtlProfile) ? "--auto-ttl" : $"--auto-ttl {AutoTtlProfile}");
            if (UseMinTtl) parts.Add($"--min-ttl {MinTtlValue}");
        }
        if (UseWrongChecksum) parts.Add("--wrong-chksum");
        if (UseWrongSequence) parts.Add("--wrong-seq");

        if (UseDnsRedirect && !string.IsNullOrWhiteSpace(DnsRedirectIPv4))
        {
            parts.Add($"--dns-addr {DnsRedirectIPv4} --dns-port {DnsRedirectPort}");
            if (!string.IsNullOrWhiteSpace(DnsRedirectIPv6))
                parts.Add($"--dnsv6-addr {DnsRedirectIPv6} --dnsv6-port {DnsRedirectPort}");
        }

        return string.Join(" ", parts);
    }

    public void CopyFrom(PresetBuilderOptions other)
    {
        Mode = other.Mode;
        UseFixedTtl = other.UseFixedTtl;
        FixedTtlValue = other.FixedTtlValue;
        UseAutoTtl = other.UseAutoTtl;
        AutoTtlProfile = other.AutoTtlProfile;
        UseMinTtl = other.UseMinTtl;
        MinTtlValue = other.MinTtlValue;
        UseWrongChecksum = other.UseWrongChecksum;
        UseWrongSequence = other.UseWrongSequence;
        BlockQuic = other.BlockQuic;
        LimitMaxPayload = other.LimitMaxPayload;
        BlockPassiveDpi = other.BlockPassiveDpi;
        UseHttpFrag = other.UseHttpFrag;
        HttpFragValue = other.HttpFragValue;
        UseHttpsFrag = other.UseHttpsFrag;
        HttpsFragValue = other.HttpsFragValue;
        FragStrategy = other.FragStrategy;
        ReplaceHostCase = other.ReplaceHostCase;
        RemoveHeaderSpace = other.RemoveHeaderSpace;
        MixHostCase = other.MixHostCase;
        ExtraSpace = other.ExtraSpace;
        ParseAllPorts = other.ParseAllPorts;
        UseDnsRedirect = other.UseDnsRedirect;
        DnsRedirectProviderName = other.DnsRedirectProviderName;
        DnsRedirectIPv4 = other.DnsRedirectIPv4;
        DnsRedirectIPv6 = other.DnsRedirectIPv6;
        DnsRedirectPort = other.DnsRedirectPort;
        IsRawOverrideEnabled = other.IsRawOverrideEnabled;
        RawArguments = other.RawArguments;
    }

    /// <summary>
    /// Reconstructs the exact flag combinations the original hardcoded presets used to send,
    /// now expressed as builder state so picking a quick preset just pre-fills the builder.
    /// </summary>
    public static PresetBuilderOptions CreateForPreset(string presetId)
    {
        var yandexV4 = "77.88.8.8";
        var yandexV6 = "2a02:6b8::feed:0ff";

        var o = new PresetBuilderOptions();

        switch (presetId)
        {
            case "turkey_standard":
                o.Mode = GoodbyeDpiMode.Modern9;
                o.UseDnsRedirect = true;
                o.DnsRedirectProviderName = "Yandex DNS";
                o.DnsRedirectIPv4 = yandexV4;
                o.DnsRedirectIPv6 = yandexV6;
                o.DnsRedirectPort = 1253;
                break;
            case "alt1_superonline":
                o.Mode = GoodbyeDpiMode.Modern9;
                o.UseFixedTtl = true;
                o.FixedTtlValue = 3;
                break;
            case "alt2_superonline":
                o.Mode = GoodbyeDpiMode.Modern9;
                o.UseAutoTtl = true;
                o.AutoTtlProfile = "1-4-10";
                o.UseMinTtl = true;
                o.MinTtlValue = 3;
                break;
            case "alt3_superonline":
                o.Mode = GoodbyeDpiMode.Modern9;
                o.UseDnsRedirect = true;
                o.DnsRedirectProviderName = "Yandex DNS";
                o.DnsRedirectIPv4 = yandexV4;
                o.DnsRedirectIPv6 = yandexV6;
                o.DnsRedirectPort = 1253;
                o.UseFixedTtl = true;
                o.FixedTtlValue = 3;
                break;
            case "alt4_superonline":
                o.Mode = GoodbyeDpiMode.Modern9;
                o.UseDnsRedirect = true;
                o.DnsRedirectProviderName = "Yandex DNS";
                o.DnsRedirectIPv4 = yandexV4;
                o.DnsRedirectIPv6 = yandexV6;
                o.DnsRedirectPort = 1253;
                o.UseAutoTtl = true;
                o.AutoTtlProfile = "1-4-10";
                o.UseMinTtl = true;
                o.MinTtlValue = 3;
                break;
            case "alt5_superonline":
                o.Mode = GoodbyeDpiMode.Modern5;
                o.UseDnsRedirect = true;
                o.DnsRedirectProviderName = "Yandex DNS";
                o.DnsRedirectIPv4 = yandexV4;
                o.DnsRedirectIPv6 = yandexV6;
                o.DnsRedirectPort = 1253;
                break;
            case "alt6_superonline":
                o.Mode = GoodbyeDpiMode.Modern5;
                break;
            case "custom":
            default:
                o.Mode = GoodbyeDpiMode.Custom;
                o.IsRawOverrideEnabled = true;
                o.RawArguments = "-9";
                break;
        }

        return o;
    }
}
