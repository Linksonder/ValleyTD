using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

public static class LanAddress
{
    // Enumerate local adapters only; no request to an external IP lookup service.
    public static string[] GetIPv4Addresses()
    {
        try
        {
            var candidates=NetworkInterface.GetAllNetworkInterfaces()
                .Where(n=>n.OperationalStatus==OperationalStatus.Up &&
                    (n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType==NetworkInterfaceType.Ethernet))
                .SelectMany(n=>
                {
                    var properties=n.GetIPProperties();
                    bool gateway=properties.GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                    return properties.UnicastAddresses.Select(a=>new {a.Address,Gateway=gateway,Wifi=n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211});
                })
                .Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address) && IsPrivate(a.Address))
                .OrderByDescending(a=>a.Gateway).ThenByDescending(a=>a.Wifi)
                .Select(a=>a.Address.ToString()).Distinct().ToArray();
            return candidates;
        }
        catch(NetworkInformationException){return Array.Empty<string>();}
        catch(PlatformNotSupportedException){return Array.Empty<string>();}
    }
    private static bool IsPrivate(IPAddress address)
    {
        byte[] bytes=address.GetAddressBytes();
        return bytes[0]==10 || (bytes[0]==172 && bytes[1]>=16 && bytes[1]<=31) || (bytes[0]==192 && bytes[1]==168);
    }
}

