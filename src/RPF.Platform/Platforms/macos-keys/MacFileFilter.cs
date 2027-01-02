// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.MacOS;

/// <summary>One WPF filter pair and the extensions representable by AppKit.</summary>
/// <param name="Label">The menu title.</param>
/// <param name="Extensions">Literal extensions, or an empty array for unrestricted selection.</param>
internal readonly record struct MacFileFilter(string Label, string[] Extensions)
{
    /// <summary>Reads the label and pattern pairs validated by FileDialog.Filter.</summary>
    /// <param name="filter">The validated filter.</param>
    /// <returns>One entry per menu item, preserving empty and duplicate labels.</returns>
    internal static MacFileFilter[] Parse(string filter)
    {
        if (filter.Length == 0)
        {
            return [];
        }

        const int PairSize = 2;
        var remaining = filter.AsSpan();
        var result = new MacFileFilter[(remaining.Count('|') + 1) / PairSize];
        for (var index = 0; index < result.Length; index++)
        {
            var separator = remaining.IndexOf('|');
            var label = remaining[..separator].ToString();
            remaining = remaining[(separator + 1)..];
            var end = remaining.IndexOf('|');
            result[index] = new(label, ReadExtensions(end < 0 ? remaining : remaining[..end]));
            remaining = remaining[(end + 1)..];
        }

        return result;
    }

    /// <summary>Maps the native zero-based selection back to the dialog.</summary>
    /// <param name="selected">The selected row, or minus one without a menu.</param>
    /// <param name="original">The index supplied by the application.</param>
    /// <returns>The one-based filter index.</returns>
    internal static int ResultIndex(nint selected, int original) => selected < 0 ? original : checked((int)selected + 1);

    /// <summary>Chooses the starting folder before the panel can reenter managed code.</summary>
    /// <param name="dialog">The requested name and locations.</param>
    /// <returns>The existing folder or null to leave the panel default.</returns>
    internal static string? StartDirectory(FileDialog dialog)
    {
        if (Path.IsPathFullyQualified(dialog.FileName))
        {
            var folder = Path.GetDirectoryName(dialog.FileName);
            if (Directory.Exists(folder))
            {
                return folder;
            }
        }

        if (Directory.Exists(dialog.InitialDirectory))
        {
            return Path.GetFullPath(dialog.InitialDirectory);
        }

        return Directory.Exists(dialog.DefaultDirectory) ? Path.GetFullPath(dialog.DefaultDirectory) : null;
    }

    /// <summary>Leaves extension decisions to managed validation when AppKit could append the wrong suffix.</summary>
    /// <param name="dialog">The open or save settings.</param>
    /// <returns>Extensions suitable for native content type filtering.</returns>
    internal string[] AllowedExtensions(FileDialog dialog)
    {
        var unrestricted = dialog is SaveFileDialog && (!dialog.AddExtension || !dialog.ValidateNames || dialog.CheckFileExists ||
            (dialog.DefaultExt.Length != 0 && (Extensions.Length == 0 || !dialog.DefaultExt.Equals(Extensions[0], StringComparison.OrdinalIgnoreCase))));
        return unrestricted ? [] : Extensions;
    }

    /// <summary>Falls back to all types when a pattern cannot be expressed as a type.</summary>
    /// <param name="patterns">The semicolon-separated patterns.</param>
    /// <returns>The supported extensions in preference order.</returns>
    private static string[] ReadExtensions(ReadOnlySpan<char> patterns)
    {
        const string Prefix = "*.";
        if (patterns.SequenceEqual("*.*"))
        {
            return [];
        }

        var extensions = new string[patterns.Count(';') + 1];
        var index = 0;
        foreach (var range in patterns.Split(';'))
        {
            var pattern = patterns[range].Trim();
            if (!pattern.StartsWith(Prefix, StringComparison.Ordinal) || pattern.Length == Prefix.Length || pattern[Prefix.Length..].ContainsAny('*', '?', '.'))
            {
                return [];
            }

            extensions[index] = pattern[Prefix.Length..].ToString();
            index++;
        }

        return extensions;
    }
}
