// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>A settings file of a Linux desktop in the key file format: [group] headers and key=value lines. KDE and GTK keep their settings in such files.</summary>
internal sealed partial class DesktopIniFile
{
    /// <summary>The values by group and key.</summary>
    private readonly Dictionary<(string Group, string Key), string> _values = new();

    /// <summary>Gets the file without any setting.</summary>
    internal static DesktopIniFile Empty { get; } = new();

    /// <summary>Reads the text of a settings file.</summary>
    /// <param name="text">The content of the file.</param>
    /// <returns>The settings; a later line overrides an earlier one with the same group and key.</returns>
    internal static DesktopIniFile Parse(string text)
    {
        DesktopIniFile file = new();
        var group = string.Empty;
        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] is '#' or ';')
            {
                continue;
            }

            if (line[0] == '[' && line[^1] == ']')
            {
                group = line[1..^1];
                continue;
            }

            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator > 0)
            {
                file._values[(group, line[..separator].Trim())] = line[(separator + 1)..].Trim();
            }
        }

        return file;
    }

    /// <summary>Reads a setting.</summary>
    /// <param name="group">The group, without brackets; empty for the keys before the first group.</param>
    /// <param name="key">The key.</param>
    /// <returns>The value; null when the file does not have the key.</returns>
    internal string? Get(string group, string key) => _values.TryGetValue((group, key), out var value) ? value : null;
}
