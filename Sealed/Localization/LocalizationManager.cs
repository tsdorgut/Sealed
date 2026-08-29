using System.ComponentModel;
using System.Globalization;

namespace Sealed.Localization;

public enum AppLanguage
{
    English,
    Turkish
}

public sealed class LocalizationManager : INotifyPropertyChanged
{
    public static LocalizationManager Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    private AppLanguage _language = AppLanguage.English;

    public AppLanguage Language
    {
        get => _language;
        set
        {
            if (_language == value) return;
            _language = value;
            // "Item[]" is the WPF-recognized convention meaning "any indexer value may have changed".
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        }
    }

    public string this[string key]
    {
        get
        {
            var table = _language == AppLanguage.Turkish ? Turkish : English;
            if (table.TryGetValue(key, out var value))
                return value;
            return English.TryGetValue(key, out var fallback) ? fallback : key;
        }
    }

    public static AppLanguage DetectSystemLanguage()
    {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("tr", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.Turkish
            : AppLanguage.English;
    }

    private static readonly Dictionary<string, string> English = new()
    {
        ["TitleBar_Main"] = "Sealed",
        ["TitleBar_Console"] = "Sealed - Console",

        ["Hero_ProtectionActive"] = "Protection Active",
        ["Hero_ProtectionDisabled"] = "Protection Disabled",
        ["Hero_Connect"] = "Connect",
        ["Hero_Disconnect"] = "Disconnect",

        ["Tab_Builder"] = "Builder",
        ["Tab_Dns"] = "DNS",
        ["Tab_Service"] = "Service",
        ["Tab_Settings"] = "Settings",
        ["Tab_Logs"] = "Logs",
        ["Tab_About"] = "About",

        ["Builder_MissingBinariesTitle"] = "GoodbyeDPI Binaries Missing",
        ["Builder_MissingBinariesDesc"] = "Click below to download the official GoodbyeDPI-Turkey release automatically.",
        ["Builder_DownloadButton"] = "Download GoodbyeDPI-Turkey",
        ["Builder_QuickPresetLabel"] = "Quick Preset",
        ["Builder_QuickPresetHint"] = "Loads a starting point below. Tweak anything afterward.",
        ["Builder_BaseModeLabel"] = "Base Mode",
        ["Builder_FakeRequestHeader"] = "Fake Request Tricks",
        ["Builder_FakeRequestDesc"] = "Layer these on top of any base mode to fool TTL- or sequence-based DPI.",
        ["Builder_FixedTtl"] = "Fixed TTL",
        ["Builder_AutoTtl"] = "Auto TTL",
        ["Builder_AutoTtlProfile"] = "Profile (a1-a2-max)",
        ["Builder_MinTtl"] = "Minimum TTL",
        ["Builder_WrongChecksum"] = "Wrong Checksum",
        ["Builder_WrongSequence"] = "Wrong Sequence",
        ["Builder_ExtrasHeader"] = "Extras",
        ["Builder_BlockQuic"] = "Block QUIC / HTTP3",
        ["Builder_LimitPayload"] = "Limit large payloads (--max-payload)",
        ["Builder_BlockPassiveDpi"] = "Block passive DPI",
        ["Builder_CustomHeader"] = "Manual Fragmentation & Header Tricks",
        ["Builder_CustomDesc"] = "Only applied when Base Mode is set to Custom.",
        ["Builder_HttpFrag"] = "HTTP Fragmentation (-f)",
        ["Builder_HttpsFrag"] = "HTTPS Fragmentation (-e)",
        ["Builder_FragStrategy"] = "Fragmentation Strategy",
        ["Builder_ReplaceHostCase"] = "Replace Host with hoSt",
        ["Builder_RemoveHeaderSpace"] = "Remove space after Host header",
        ["Builder_MixHostCase"] = "Mix Host header case",
        ["Builder_ExtraSpace"] = "Extra space (may break sites)",
        ["Builder_ParseAllPorts"] = "Check all ports for HTTP",
        ["Builder_DnsRedirectHeader"] = "DNS Redirect (built into GoodbyeDPI)",
        ["Builder_DnsRedirectDesc"] = "Redirects GoodbyeDPI's own DNS traffic to dodge ISP poisoning. This is separate from the DNS tab, which reconfigures your network adapter.",
        ["Builder_DnsRedirectEnable"] = "Enable DNS Redirect",
        ["Builder_DnsRedirectProvider"] = "Provider",
        ["Builder_DnsRedirectPort"] = "Port",
        ["Builder_PreviewHeader"] = "Generated Command",
        ["Builder_RawOverride"] = "Edit raw arguments manually",

        ["Mode_Custom"] = "Custom (build manually)",
        ["Mode_Legacy1"] = "Legacy -1 (most compatible)",
        ["Mode_Legacy2"] = "Legacy -2 (faster HTTPS)",
        ["Mode_Legacy3"] = "Legacy -3 (faster)",
        ["Mode_Legacy4"] = "Legacy -4 (fastest, legacy)",
        ["Mode_Modern5"] = "Modern -5 (auto-TTL)",
        ["Mode_Modern6"] = "Modern -6 (wrong sequence)",
        ["Mode_Modern7"] = "Modern -7 (wrong checksum)",
        ["Mode_Modern8"] = "Modern -8 (wrong seq + checksum)",
        ["Mode_Modern9"] = "Modern -9 (recommended default)",

        ["Frag_None"] = "Off",
        ["Frag_Native"] = "Native fragmentation",
        ["Frag_Reverse"] = "Reverse fragmentation",

        ["Dns_Header"] = "Active DNS Configuration",
        ["Dns_Desc"] = "Prevent DNS poisoning by routing queries through a verified DNS provider:",
        ["Dns_CurrentAdapter"] = "Current Adapter DNS:",
        ["Dns_SelectResolver"] = "Select Public Resolver:",
        ["Dns_Apply"] = "Apply DNS",
        ["Dns_Reset"] = "Reset to DHCP (Automatic)",

        ["Service_Header"] = "Windows Background Service",
        ["Service_Desc"] = "Run protection as a system service so it starts automatically on boot, without needing to open this app.",
        ["Service_NotInstalled"] = "Service is not installed.",
        ["Service_Installed"] = "Service installed (auto-starts with Windows).",
        ["Service_Install"] = "Install as Service",
        ["Service_Remove"] = "Remove Service",

        ["Settings_AutomationHeader"] = "Automation Preferences",
        ["Settings_EnforceDns"] = "Enforce Secure DNS on Start",
        ["Settings_LaunchOnLogin"] = "Launch Sealed on Windows Login",
        ["Settings_AutoRestart"] = "Auto-restart engine if process exits",
        ["Settings_EngineDirHeader"] = "Engine Directory",
        ["Settings_Redownload"] = "Redownload Engine Binaries",
        ["Settings_LanguageHeader"] = "Language",
        ["Settings_LanguageDesc"] = "Choose the app display language.",

        ["Logs_Clear"] = "Clear",
        ["Logs_Popout"] = "Popout Window",
        ["Logs_Buffer"] = "Buffer:",
        ["Logs_Lines"] = "lines",
        ["Logs_Stream"] = "GoodbyeDPI Stream",

        ["Tray_Connect"] = "Connect",
        ["Tray_Disconnect"] = "Disconnect",
        ["Tray_Settings"] = "Settings",
        ["Tray_Logs"] = "Logs",
        ["Tray_InstallService"] = "Install as Service",
        ["Tray_RemoveService"] = "Remove Service",
        ["Tray_AutoStart"] = "Auto-start with Windows",
        ["Tray_Exit"] = "Exit",

        ["About_Description"] = "A modern tray app for DPI circumvention, built on GoodbyeDPI.",
        ["About_UpdatesHeader"] = "Updates",
        ["About_CheckForUpdates"] = "Check for Updates",
        ["About_CheckingForUpdates"] = "Checking for updates...",
        ["About_UpToDate"] = "You're up to date.",
        ["About_UpdateAvailable"] = "Update {0} available.",
        ["About_UpdateCheckFailed"] = "Couldn't check for updates. Try again later.",
        ["About_DownloadAndInstall"] = "Download & Install",
        ["About_CreditsHeader"] = "Credits",
        ["About_CreditsDesc"] = "Sealed builds and runs these open-source projects in-process. None of this would work without them.",
        ["About_GoodbyeDpiCredit"] = "The DPI circumvention engine Sealed builds from source and runs in-process. Licensed under the Apache License 2.0.",
        ["About_GoodbyeDpiTurkeyCredit"] = "Sealed's Superonline presets are adapted from this project's Turkey-focused GoodbyeDPI configurations.",
        ["About_WinDivertCredit"] = "The Windows packet capture/divert driver GoodbyeDPI uses to intercept and modify traffic. Dual-licensed under LGPLv3 or GPLv2.",
    };

    private static readonly Dictionary<string, string> Turkish = new()
    {
        ["TitleBar_Main"] = "Sealed",
        ["TitleBar_Console"] = "Sealed - Konsol",

        ["Hero_ProtectionActive"] = "Koruma Aktif",
        ["Hero_ProtectionDisabled"] = "Koruma Devre Dışı",
        ["Hero_Connect"] = "Bağlan",
        ["Hero_Disconnect"] = "Bağlantıyı Kes",

        ["Tab_Builder"] = "Oluşturucu",
        ["Tab_Dns"] = "DNS",
        ["Tab_Service"] = "Servis",
        ["Tab_Settings"] = "Ayarlar",
        ["Tab_Logs"] = "Günlükler",
        ["Tab_About"] = "Hakkında",

        ["Builder_MissingBinariesTitle"] = "GoodbyeDPI Dosyaları Eksik",
        ["Builder_MissingBinariesDesc"] = "Resmi GoodbyeDPI-Turkey sürümünü otomatik indirmek için aşağıya tıklayın.",
        ["Builder_DownloadButton"] = "GoodbyeDPI-Turkey İndir",
        ["Builder_QuickPresetLabel"] = "Hazır Ayar",
        ["Builder_QuickPresetHint"] = "Aşağıya bir başlangıç noktası yükler. Ardından dilediğiniz gibi değiştirebilirsiniz.",
        ["Builder_BaseModeLabel"] = "Temel Mod",
        ["Builder_FakeRequestHeader"] = "Sahte İstek Yöntemleri",
        ["Builder_FakeRequestDesc"] = "TTL veya sıra numarası tabanlı DPI'yi atlatmak için temel modun üzerine ekleyin.",
        ["Builder_FixedTtl"] = "Sabit TTL",
        ["Builder_AutoTtl"] = "Otomatik TTL",
        ["Builder_AutoTtlProfile"] = "Profil (a1-a2-maks)",
        ["Builder_MinTtl"] = "Minimum TTL",
        ["Builder_WrongChecksum"] = "Hatalı Sağlama Toplamı",
        ["Builder_WrongSequence"] = "Hatalı Sıra Numarası",
        ["Builder_ExtrasHeader"] = "Ekstralar",
        ["Builder_BlockQuic"] = "QUIC / HTTP3 Engelle",
        ["Builder_LimitPayload"] = "Büyük veri paketlerini sınırla (--max-payload)",
        ["Builder_BlockPassiveDpi"] = "Pasif DPI'yi engelle",
        ["Builder_CustomHeader"] = "Manuel Parçalama ve Başlık Yöntemleri",
        ["Builder_CustomDesc"] = "Yalnızca Temel Mod \"Özel\" olarak ayarlandığında uygulanır.",
        ["Builder_HttpFrag"] = "HTTP Parçalama (-f)",
        ["Builder_HttpsFrag"] = "HTTPS Parçalama (-e)",
        ["Builder_FragStrategy"] = "Parçalama Stratejisi",
        ["Builder_ReplaceHostCase"] = "Host Başlığını hoSt Yap",
        ["Builder_RemoveHeaderSpace"] = "Host Başlığından Sonraki Boşluğu Kaldır",
        ["Builder_MixHostCase"] = "Host Başlığı Harflerini Karıştır",
        ["Builder_ExtraSpace"] = "Ekstra boşluk ekle (siteleri bozabilir)",
        ["Builder_ParseAllPorts"] = "HTTP için tüm portları kontrol et",
        ["Builder_DnsRedirectHeader"] = "DNS Yönlendirme (GoodbyeDPI'ye yerleşik)",
        ["Builder_DnsRedirectDesc"] = "GoodbyeDPI, İSS kaynaklı DNS zehirlenmesini önlemek için kendi DNS trafiğini yönlendirir. Bu, ağ adaptörünüzü yapılandıran DNS sekmesinden farklı bir özelliktir.",
        ["Builder_DnsRedirectEnable"] = "DNS Yönlendirmeyi Etkinleştir",
        ["Builder_DnsRedirectProvider"] = "Sağlayıcı",
        ["Builder_DnsRedirectPort"] = "Port",
        ["Builder_PreviewHeader"] = "Oluşturulan Komut",
        ["Builder_RawOverride"] = "Argümanları manuel düzenle",

        ["Mode_Custom"] = "Özel (manuel oluştur)",
        ["Mode_Legacy1"] = "Eski -1 (en uyumlu)",
        ["Mode_Legacy2"] = "Eski -2 (daha hızlı HTTPS)",
        ["Mode_Legacy3"] = "Eski -3 (daha hızlı)",
        ["Mode_Legacy4"] = "Eski -4 (en hızlı, eski)",
        ["Mode_Modern5"] = "Modern -5 (otomatik TTL)",
        ["Mode_Modern6"] = "Modern -6 (hatalı sıra numarası)",
        ["Mode_Modern7"] = "Modern -7 (hatalı sağlama toplamı)",
        ["Mode_Modern8"] = "Modern -8 (hatalı sıra + sağlama toplamı)",
        ["Mode_Modern9"] = "Modern -9 (önerilen varsayılan)",

        ["Frag_None"] = "Kapalı",
        ["Frag_Native"] = "Doğal parçalama",
        ["Frag_Reverse"] = "Ters parçalama",

        ["Dns_Header"] = "Aktif DNS Yapılandırması",
        ["Dns_Desc"] = "Sorguları doğrulanmış bir DNS sağlayıcısı üzerinden yönlendirerek DNS zehirlenmesini önleyin:",
        ["Dns_CurrentAdapter"] = "Mevcut Adaptör DNS:",
        ["Dns_SelectResolver"] = "Genel DNS Sunucusu Seçin:",
        ["Dns_Apply"] = "DNS Uygula",
        ["Dns_Reset"] = "DHCP'ye Sıfırla (Otomatik)",

        ["Service_Header"] = "Windows Arka Plan Servisi",
        ["Service_Desc"] = "Korumayı sistem servisi olarak çalıştırın; böylece bu uygulamayı açmanıza gerek kalmadan Windows açılışında otomatik olarak başlar.",
        ["Service_NotInstalled"] = "Servis kurulu değil.",
        ["Service_Installed"] = "Servis kuruldu (Windows ile otomatik başlar).",
        ["Service_Install"] = "Servis Olarak Kur",
        ["Service_Remove"] = "Servisi Kaldır",

        ["Settings_AutomationHeader"] = "Otomasyon Tercihleri",
        ["Settings_EnforceDns"] = "Başlangıçta Güvenli DNS'i Zorla",
        ["Settings_LaunchOnLogin"] = "Windows Girişinde Sealed'i Başlat",
        ["Settings_AutoRestart"] = "İşlem kapanırsa motoru otomatik yeniden başlat",
        ["Settings_EngineDirHeader"] = "Motor Dizini",
        ["Settings_Redownload"] = "Motor Dosyalarını Yeniden İndir",
        ["Settings_LanguageHeader"] = "Dil",
        ["Settings_LanguageDesc"] = "Uygulama görüntüleme dilini seçin.",

        ["Logs_Clear"] = "Temizle",
        ["Logs_Popout"] = "Ayrı Pencerede Aç",
        ["Logs_Buffer"] = "Tampon:",
        ["Logs_Lines"] = "satır",
        ["Logs_Stream"] = "GoodbyeDPI Akışı",

        ["Tray_Connect"] = "Bağlan",
        ["Tray_Disconnect"] = "Bağlantıyı Kes",
        ["Tray_Settings"] = "Ayarlar",
        ["Tray_Logs"] = "Günlükler",
        ["Tray_InstallService"] = "Servis Olarak Kur",
        ["Tray_RemoveService"] = "Servisi Kaldır",
        ["Tray_AutoStart"] = "Windows ile Otomatik Başlat",
        ["Tray_Exit"] = "Çıkış",

        ["About_Description"] = "GoodbyeDPI temelli, modern bir DPI atlatma sistem tepsisi uygulaması.",
        ["About_UpdatesHeader"] = "Güncellemeler",
        ["About_CheckForUpdates"] = "Güncellemeleri Denetle",
        ["About_CheckingForUpdates"] = "Güncellemeler denetleniyor...",
        ["About_UpToDate"] = "En güncel sürümü kullanıyorsunuz.",
        ["About_UpdateAvailable"] = "{0} sürümü mevcut.",
        ["About_UpdateCheckFailed"] = "Güncellemeler denetlenemedi. Daha sonra tekrar deneyin.",
        ["About_DownloadAndInstall"] = "İndir ve Kur",
        ["About_CreditsHeader"] = "Emeği Geçenler",
        ["About_CreditsDesc"] = "Sealed, bu açık kaynak projeleri kaynağından derleyip süreç içinde çalıştırır. Onlar olmadan bu uygulama çalışmazdı.",
        ["About_GoodbyeDpiCredit"] = "Sealed'in kaynağından derleyip süreç içinde çalıştırdığı DPI atlatma motoru. Apache License 2.0 ile lisanslanmıştır.",
        ["About_GoodbyeDpiTurkeyCredit"] = "Sealed'in Superonline hazır ayarları, bu projenin Türkiye'ye özel GoodbyeDPI yapılandırmalarından uyarlanmıştır.",
        ["About_WinDivertCredit"] = "GoodbyeDPI'nin trafiği yakalamak ve değiştirmek için kullandığı Windows paket yakalama/yönlendirme sürücüsü. LGPLv3 veya GPLv2 ile çift lisanslıdır.",
    };
}
