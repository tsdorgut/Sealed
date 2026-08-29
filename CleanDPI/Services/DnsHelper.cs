using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using CleanDPI.Models;

namespace CleanDPI.Services;

public class DnsHelper
{
    public async Task<(bool Success, string Message)> SetDnsAsync(DnsProvider provider)
    {
        return await Task.Run(() =>
        {
            try
            {
                var interfaceName = GetActiveInterfaceName();
                if (string.IsNullOrEmpty(interfaceName))
                    return (false, "No active network interface found.");

                // Set primary IPv4 DNS
                RunNetsh($"interface ip set dns name=\"{interfaceName}\" static {provider.PrimaryIPv4}");
                // Add secondary IPv4 DNS
                RunNetsh($"interface ip add dns name=\"{interfaceName}\" {provider.SecondaryIPv4} index=2");

                return (true, $"DNS set to {provider.Name} ({provider.PrimaryIPv4}) on \"{interfaceName}\"");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to set DNS: {ex.Message}");
            }
        });
    }

    public (bool Success, string Message) SetDns(DnsProvider provider)
    {
        return Task.Run(() => SetDnsAsync(provider)).GetAwaiter().GetResult();
    }

    public async Task<(bool Success, string Message)> ResetDnsToAutomaticAsync()
    {
        return await Task.Run(() =>
        {
            try
            {
                var interfaceName = GetActiveInterfaceName();
                if (string.IsNullOrEmpty(interfaceName))
                    return (false, "No active network interface found.");

                RunNetsh($"interface ip set dns name=\"{interfaceName}\" dhcp");
                return (true, $"DNS reset to automatic (DHCP) on \"{interfaceName}\"");
            }
            catch (Exception ex)
            {
                return (false, $"Failed to reset DNS: {ex.Message}");
            }
        });
    }

    public (bool Success, string Message) ResetDnsToAutomatic()
    {
        return Task.Run(ResetDnsToAutomaticAsync).GetAwaiter().GetResult();
    }

    public bool IsUsingRouterOrLocalDns()
    {
        try
        {
            var interfaceName = GetActiveInterfaceName();
            if (interfaceName == null) return true;

            var iface = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(ni => ni.Name == interfaceName);

            if (iface == null) return true;

            var dnsAddresses = iface.GetIPProperties().DnsAddresses;
            if (dnsAddresses.Count == 0) return true; // DHCP / empty

            foreach (var addr in dnsAddresses)
            {
                var str = addr.ToString();
                if (IsPrivateOrLoopbackIp(str))
                    return true;
            }

            return false;
        }
        catch
        {
            return true;
        }
    }

    public static bool IsPrivateOrLoopbackIp(string ipString)
    {
        if (string.IsNullOrWhiteSpace(ipString)) return true;
        if (ipString.StartsWith("127.") || ipString == "::1") return true;
        if (ipString.StartsWith("192.168.")) return true;
        if (ipString.StartsWith("10.")) return true;
        if (ipString.StartsWith("169.254.")) return true;
        if (ipString.StartsWith("fe80:", StringComparison.OrdinalIgnoreCase)) return true;

        if (IPAddress.TryParse(ipString, out var ip))
        {
            var bytes = ip.GetAddressBytes();
            if (bytes.Length == 4)
            {
                // 172.16.0.0 - 172.31.255.255
                if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                    return true;
            }
        }

        return false;
    }

    public async Task<(bool Changed, string Message)> EnsureValidDnsAsync(DnsProvider provider, bool force = false)
    {
        if (force || IsUsingRouterOrLocalDns())
        {
            var result = await SetDnsAsync(provider);
            return (result.Success, result.Message);
        }

        return (false, "DNS is already configured with a valid public server.");
    }

    public string? GetActiveInterfaceName()
    {
        try
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == OperationalStatus.Up
                    && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
                    && ni.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .OrderByDescending(ni => ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                .ThenByDescending(ni => ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                .FirstOrDefault();

            return interfaces?.Name;
        }
        catch
        {
            return null;
        }
    }

    public string GetCurrentDnsInfo()
    {
        try
        {
            var interfaceName = GetActiveInterfaceName();
            if (interfaceName == null) return "No active interface";

            var iface = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(ni => ni.Name == interfaceName);
            
            if (iface == null) return "Interface not found";

            var dnsAddresses = iface.GetIPProperties().DnsAddresses;
            if (dnsAddresses.Count == 0) return "DHCP (Router Default)";

            var list = string.Join(", ", dnsAddresses.Select(d => d.ToString()));
            if (IsUsingRouterOrLocalDns())
                return $"{list} (Router / Local)";

            return list;
        }
        catch
        {
            return "Unknown";
        }
    }

    private void RunNetsh(string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "netsh.exe",
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var proc = Process.Start(psi)!;
        proc.WaitForExit(8000);
    }
}
