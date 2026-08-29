namespace CleanDPI.Models;

public class DnsProvider
{
    public string Name { get; set; } = string.Empty;
    public string PrimaryIPv4 { get; set; } = string.Empty;
    public string SecondaryIPv4 { get; set; } = string.Empty;
    public string PrimaryIPv6 { get; set; } = string.Empty;
    public string SecondaryIPv6 { get; set; } = string.Empty;

    public override string ToString() => $"{Name} ({PrimaryIPv4})";

    public static List<DnsProvider> GetProviders() => new()
    {
        new DnsProvider
        {
            Name = "Yandex DNS",
            PrimaryIPv4 = "77.88.8.8",
            SecondaryIPv4 = "77.88.8.1",
            PrimaryIPv6 = "2a02:6b8::feed:0ff",
            SecondaryIPv6 = "2a02:6b8:0:1::feed:0ff"
        },
        new DnsProvider
        {
            Name = "Cloudflare",
            PrimaryIPv4 = "1.1.1.1",
            SecondaryIPv4 = "1.0.0.1",
            PrimaryIPv6 = "2606:4700:4700::1111",
            SecondaryIPv6 = "2606:4700:4700::1001"
        },
        new DnsProvider
        {
            Name = "Google DNS",
            PrimaryIPv4 = "8.8.8.8",
            SecondaryIPv4 = "8.8.4.4",
            PrimaryIPv6 = "2001:4860:4860::8888",
            SecondaryIPv6 = "2001:4860:4860::8844"
        },
        new DnsProvider
        {
            Name = "Quad9",
            PrimaryIPv4 = "9.9.9.9",
            SecondaryIPv4 = "149.112.112.112",
            PrimaryIPv6 = "2620:fe::fe",
            SecondaryIPv6 = "2620:fe::9"
        }
    };
}
