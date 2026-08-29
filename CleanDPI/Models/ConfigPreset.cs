namespace CleanDPI.Models;

public class ConfigPreset
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public bool HasBuiltInDns { get; set; }
    public bool RequiresManualDns { get; set; }
    public string Category { get; set; } = string.Empty;

    public static List<ConfigPreset> GetTurkeyPresets() => new()
    {
        new ConfigPreset
        {
            Id = "turkey_standard",
            Name = "Turkey Standard",
            Description = "Default Turkey config with Yandex DNS redirect",
            Arguments = "-9 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253",
            HasBuiltInDns = true,
            RequiresManualDns = false,
            Category = "Standard"
        },
        new ConfigPreset
        {
            Id = "alt1_superonline",
            Name = "Alt 1 — Superonline",
            Description = "TTL-based bypass, requires manual DNS setup",
            Arguments = "-9 --set-ttl 3",
            HasBuiltInDns = false,
            RequiresManualDns = true,
            Category = "Superonline"
        },
        new ConfigPreset
        {
            Id = "alt2_superonline",
            Name = "Alt 2 — Superonline",
            Description = "Auto-TTL bypass, requires manual DNS setup",
            Arguments = "-9 --auto-ttl 1-4-10 --min-ttl 3",
            HasBuiltInDns = false,
            RequiresManualDns = true,
            Category = "Superonline"
        },
        new ConfigPreset
        {
            Id = "alt3_superonline",
            Name = "Alt 3 — Superonline",
            Description = "TTL + built-in Yandex DNS redirect",
            Arguments = "-9 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253 --set-ttl 3",
            HasBuiltInDns = true,
            RequiresManualDns = false,
            Category = "Superonline"
        },
        new ConfigPreset
        {
            Id = "alt4_superonline",
            Name = "Alt 4 — Superonline",
            Description = "Auto-TTL + built-in Yandex DNS redirect",
            Arguments = "-9 --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253 --auto-ttl 1-4-10 --min-ttl 3",
            HasBuiltInDns = true,
            RequiresManualDns = false,
            Category = "Superonline"
        },
        new ConfigPreset
        {
            Id = "alt5_superonline",
            Name = "Alt 5 — Superonline",
            Description = "Modern modeset + built-in Yandex DNS",
            Arguments = "-f 2 -e 2 --auto-ttl --reverse-frag --max-payload --dns-addr 77.88.8.8 --dns-port 1253 --dnsv6-addr 2a02:6b8::feed:0ff --dnsv6-port 1253",
            HasBuiltInDns = true,
            RequiresManualDns = false,
            Category = "Superonline"
        },
        new ConfigPreset
        {
            Id = "alt6_superonline",
            Name = "Alt 6 — Superonline",
            Description = "Modern modeset, requires manual DNS setup",
            Arguments = "-f 2 -e 2 --auto-ttl --reverse-frag --max-payload",
            HasBuiltInDns = false,
            RequiresManualDns = true,
            Category = "Superonline"
        },
        new ConfigPreset
        {
            Id = "custom",
            Name = "Custom",
            Description = "Enter your own command-line arguments",
            Arguments = "",
            HasBuiltInDns = false,
            RequiresManualDns = false,
            Category = "Advanced"
        }
    };
}
