// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/AppModel/DefaultCredentialsZonePolicy.cs.
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using RPF.Presentation;

namespace MS.Internal;

/// <summary>Decides whether the default network credentials may go to a host: only to the local machine, the intranet and the trusted sites.</summary>
/// <remarks>
/// A host whose addresses are all loopback, private or link-local is allowed without asking the operating system. Any other host is mapped to a security zone
/// by the registered <see cref="IInternetSettingsProvider"/> (Windows: IInternetSecurityManager.MapUrlToZone); without a provider no such host is allowed.
/// </remarks>
internal static class DefaultCredentialsZonePolicy
{
    /// <summary>The compatibility switch that sends the default credentials to every host.</summary>
    internal const string DoNotApplyZoneCheckSwitch = "Switch.System.Windows.Net.DoNotApplyZoneCheckForDefaultCredentials";

    /// <summary>The URLZONE value of the local machine.</summary>
    internal const int ZoneLocalMachine = 0;

    /// <summary>The URLZONE value of the local intranet.</summary>
    internal const int ZoneIntranet = 1;

    /// <summary>The URLZONE value of the trusted sites.</summary>
    internal const int ZoneTrusted = 2;

    /// <summary>The first octet of the 10.0.0.0/8 private range.</summary>
    private const byte PrivateTenFirstOctet = 10;

    /// <summary>The first octet of the 172.16.0.0/12 private range.</summary>
    private const byte PrivateOneSevenTwoFirstOctet = 172;

    /// <summary>The first octet of the 192.168.0.0/16 private range.</summary>
    private const byte PrivateOneNineTwoFirstOctet = 192;

    /// <summary>The second octet of the 192.168.0.0/16 private range.</summary>
    private const byte PrivateOneNineTwoSecondOctet = 168;

    /// <summary>The lowest second octet of the 172.16.0.0/12 private range.</summary>
    private const byte PrivateOneSevenTwoLowSecondOctet = 16;

    /// <summary>The highest second octet of the 172.16.0.0/12 private range.</summary>
    private const byte PrivateOneSevenTwoHighSecondOctet = 31;

    /// <summary>The first octet of the 169.254.0.0/16 link-local range.</summary>
    private const byte LinkLocalFirstOctet = 169;

    /// <summary>The second octet of the 169.254.0.0/16 link-local range.</summary>
    private const byte LinkLocalSecondOctet = 254;

    /// <summary>The capacity of the table of resolved hosts.</summary>
    private const int HostCacheCapacity = 64;

    /// <summary>Remembers whether all addresses of a host name are local or private, which does not change for the life of the process.</summary>
    private static readonly ConcurrentDictionary<string, bool> HostCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Decides whether a request to an address may use the default credentials.</summary>
    /// <param name="uri">The request address.</param>
    /// <returns>Whether the default credentials may be sent.</returns>
    internal static bool ShouldSend(Uri uri)
    {
        if (AppContext.TryGetSwitch(DoNotApplyZoneCheckSwitch, out bool noZoneCheck) && noZoneCheck)
        {
            return true;
        }

        return ShouldSend(uri, OperatingSystem.IsWindows());
    }

    /// <summary>Decides whether a request to an address may use the default credentials.</summary>
    /// <param name="uri">The request address.</param>
    /// <param name="isWindows">Whether the platform has the security zones of Windows; credentials are only sent there.</param>
    /// <returns>Whether the default credentials may be sent.</returns>
    internal static bool ShouldSend(Uri? uri, bool isWindows)
    {
        if (!isWindows || uri is null || !uri.IsAbsoluteUri)
        {
            return false;
        }

        if (IsLiteralNonRoutable(uri) || ResolvesOnlyToNonRoutable(uri))
        {
            return true;
        }

        return InternetSettings.Provider?.MapUrlToZone(uri) is ZoneLocalMachine or ZoneIntranet or ZoneTrusted;
    }

    /// <summary>Checks whether the host is an address literal that never leaves the local machine or the private network.</summary>
    /// <param name="uri">The request address.</param>
    /// <returns>Whether the host is a loopback, private or link-local address.</returns>
    private static bool IsLiteralNonRoutable(Uri uri) => IPAddress.TryParse(uri.IdnHost, out IPAddress? address) && IsNonRoutable(address);

    /// <summary>Checks whether every address of a host name is non-routable; names are only resolved when the operating system supplies settings.</summary>
    /// <param name="uri">The request address.</param>
    /// <returns>Whether the host name resolves only to loopback, private or link-local addresses.</returns>
    private static bool ResolvesOnlyToNonRoutable(Uri uri)
    {
        if (InternetSettings.Provider is null || string.IsNullOrEmpty(uri.DnsSafeHost) || uri.HostNameType == UriHostNameType.IPv4 || uri.HostNameType == UriHostNameType.IPv6)
        {
            return false;
        }

        if (HostCache.TryGetValue(uri.DnsSafeHost, out bool cached))
        {
            return cached;
        }

        bool result = ResolveAllNonRoutable(uri.DnsSafeHost);
        if (HostCache.Count < HostCacheCapacity)
        {
            HostCache[uri.DnsSafeHost] = result;
        }

        return result;
    }

    /// <summary>Resolves a host name and checks every address; a name that cannot be resolved does not relax the policy.</summary>
    /// <param name="host">The host name.</param>
    /// <returns>Whether the name resolves, and only to non-routable addresses.</returns>
    private static bool ResolveAllNonRoutable(string host)
    {
        IPAddress[] addresses;
        try
        {
            addresses = Dns.GetHostAddresses(host);
        }
        catch (SocketException)
        {
            return false;
        }

        if (addresses.Length == 0)
        {
            return false;
        }

        for (var index = 0; index < addresses.Length; index++)
        {
            if (!IsNonRoutable(addresses[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks for the addresses that never leave the local machine or the private network.</summary>
    /// <param name="address">The address.</param>
    /// <returns>Whether the address is loopback, private or link-local.</returns>
    private static bool IsNonRoutable(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6UniqueLocal
            : IsPrivateIPv4(address.GetAddressBytes());
    }

    /// <summary>Checks the private and link-local IPv4 ranges.</summary>
    /// <param name="octets">The four octets of the address.</param>
    /// <returns>Whether the address is in 10.0.0.0/8, 172.16.0.0/12, 192.168.0.0/16 or 169.254.0.0/16.</returns>
    private static bool IsPrivateIPv4(byte[] octets) => octets[0] switch
    {
        PrivateTenFirstOctet => true,
        PrivateOneSevenTwoFirstOctet => octets[1] is >= PrivateOneSevenTwoLowSecondOctet and <= PrivateOneSevenTwoHighSecondOctet,
        PrivateOneNineTwoFirstOctet => octets[1] == PrivateOneNineTwoSecondOctet,
        LinkLocalFirstOctet => octets[1] == LinkLocalSecondOctet,
        _ => false,
    };
}
