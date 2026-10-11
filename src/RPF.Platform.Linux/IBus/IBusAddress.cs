// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux;

/// <summary>
/// Finds the address of the private bus of the IBus daemon as <c>ibus_get_address</c> does: <c>IBUS_ADDRESS</c>, or the <c>IBUS_ADDRESS=</c> line of the
/// address file that the daemon writes under <c>$XDG_CONFIG_HOME/ibus/bus</c> (or <c>IBUS_ADDRESS_FILE</c>), named after the machine id and the display.
/// </summary>
internal static class IBusAddress
{
    /// <summary>The environment variable that holds the address.</summary>
    internal const string AddressVariable = "IBUS_ADDRESS";

    /// <summary>The environment variable that names the address file.</summary>
    internal const string AddressFileVariable = "IBUS_ADDRESS_FILE";

    /// <summary>The prefix of the address line of the file.</summary>
    private const string AddressPrefix = "IBUS_ADDRESS=";

    /// <summary>The host part of a display on the local machine.</summary>
    private const string LocalHost = "unix";

    /// <summary>The largest address file that is read; the daemon writes a few hundred bytes.</summary>
    private const int MaxFileLength = 64 * 1024;

    /// <summary>Finds the address.</summary>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="readFile">Reads a file, or returns null when it cannot.</param>
    /// <returns>The address, or null when IBus has none.</returns>
    internal static string? Find(Func<string, string?> environment, Func<string, string?> readFile)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(readFile);
        if (environment(AddressVariable) is { Length: > 0 } address)
        {
            return address;
        }

        return FilePath(environment, readFile) is { } path && readFile(path) is { } content ? Parse(content) : null;
    }

    /// <summary>Finds the address with the process environment and the file system.</summary>
    /// <returns>The address, or null.</returns>
    internal static string? Find() => Find(Environment.GetEnvironmentVariable, ReadSmallFile);

    /// <summary>Gets the path of the address file.</summary>
    /// <param name="environment">Reads an environment variable.</param>
    /// <param name="readFile">Reads a file.</param>
    /// <returns>The path, or null when the machine id is not known.</returns>
    internal static string? FilePath(Func<string, string?> environment, Func<string, string?> readFile)
    {
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(readFile);
        if (environment(AddressFileVariable) is { Length: > 0 } file)
        {
            return file;
        }

        var machine = (readFile("/var/lib/dbus/machine-id") ?? readFile("/etc/machine-id"))?.Trim();
        if (string.IsNullOrEmpty(machine))
        {
            return null;
        }

        var configuration = environment("XDG_CONFIG_HOME") is { Length: > 0 } config
            ? config
            : Path.Join(environment("HOME") ?? string.Empty, ".config");
        return Path.Join(configuration, "ibus", "bus", $"{machine}-{DisplayName(environment)}");
    }

    /// <summary>Reads the address line of an address file.</summary>
    /// <param name="content">The file.</param>
    /// <returns>The address, or null when the file has none.</returns>
    internal static string? Parse(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var remaining = content.AsSpan();
        while (!remaining.IsEmpty)
        {
            var end = remaining.IndexOf('\n');
            var line = (end < 0 ? remaining : remaining[..end]).Trim();
            remaining = end < 0 ? [] : remaining[(end + 1)..];
            if (line.StartsWith(AddressPrefix, StringComparison.Ordinal) && line.Length > AddressPrefix.Length)
            {
                return line[AddressPrefix.Length..].ToString();
            }
        }

        return null;
    }

    /// <summary>Names the display the way the daemon names its address file: <c>unix-wayland-0</c> for a Wayland display, <c>host-number</c> for an X11 display.</summary>
    /// <param name="environment">Reads an environment variable.</param>
    /// <returns>The host and display part of the file name.</returns>
    private static string DisplayName(Func<string, string?> environment)
    {
        if (environment("WAYLAND_DISPLAY") is { Length: > 0 } wayland)
        {
            return $"{LocalHost}-{wayland}";
        }

        var display = environment("DISPLAY") ?? ":0.0";
        var colon = display.LastIndexOf(':');
        var host = colon > 0 ? display[..colon] : LocalHost;
        var number = colon < 0 ? display : display[(colon + 1)..];
        var dot = number.IndexOf('.', StringComparison.Ordinal);
        number = dot < 0 ? number : number[..dot];
        return $"{host}-{(number.Length == 0 ? "0" : number)}";
    }

    /// <summary>Reads a small file.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The content, or null when it cannot be read or is too large.</returns>
    private static string? ReadSmallFile(string path)
    {
        try
        {
            var info = new FileInfo(path);
            return info.Exists && info.Length <= MaxFileLength ? File.ReadAllText(path) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
