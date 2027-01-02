// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Enumeration;
using System.Text;

namespace RPF.Wpf.Skia;

/// <summary>Makes the font files of the macOS font folders that the system has not activated available to this process.</summary>
/// <remarks>
/// Core Text only matches fonts that the font service activated. A font copied to a font folder can stay inactive, while
/// <see cref="Fonts.SystemFontFamilies"/> lists it from its file. Registering such files for the process keeps both views equal.
/// </remarks>
internal static class MacUserFonts
{
    /// <summary>The scope of a font file that is not registered.</summary>
    private const uint ScopeNone = 0;

    /// <summary>The scope of a registration that lasts as long as this process.</summary>
    private const uint ScopeProcess = 1;

    /// <summary>Registers the inactive font files of the user and machine font folders once.</summary>
    private static readonly Lazy<int> Registration = new(static () => Register(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Fonts"),
        "/Library/Fonts"));

    /// <summary>Registers the inactive installed fonts on the first call.</summary>
    /// <returns>Whether any font became available through this process.</returns>
    internal static bool EnsureRegistered() => Registration.Value > 0;

    /// <summary>Registers every font file of the folders that Core Text does not know.</summary>
    /// <param name="directories">The font folders, which need not exist.</param>
    /// <returns>The number of files that were registered.</returns>
    internal static int Register(params ReadOnlySpan<string> directories)
    {
        var registered = 0;
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var directory in directories)
        {
            if (!Directory.Exists(directory))
            {
                continue;
            }

            var files = new FileSystemEnumerable<string>(directory, static (ref FileSystemEntry entry) => entry.ToFullPath(), options)
            {
                ShouldIncludePredicate = static (ref FileSystemEntry entry) => !entry.IsDirectory && IsFontFile(entry.FileName),
            };
            foreach (var file in files)
            {
                if (RegisterFile(file))
                {
                    registered++;
                }
            }
        }

        return registered;
    }

    /// <summary>Checks whether a file name has the extension of a font that both Core Text and the font catalog read.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>Whether the file is a TrueType or OpenType font or collection.</returns>
    private static bool IsFontFile(ReadOnlySpan<char> name)
    {
        var extension = Path.GetExtension(name);
        return extension.Equals(".ttf", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".otf", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ttc", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".otc", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Registers one file unless the system or this process already did.</summary>
    /// <param name="path">The font file.</param>
    /// <returns>Whether this call registered the file.</returns>
    private static bool RegisterFile(string path)
    {
        var bytes = Encoding.UTF8.GetBytes(path);
        var url = NativeMethods.CreateUrl(0, bytes, bytes.Length, 0);
        if (url == 0)
        {
            return false;
        }

        try
        {
            return NativeMethods.GetScope(url) == ScopeNone && NativeMethods.RegisterUrl(url, ScopeProcess, 0) != 0;
        }
        finally
        {
            NativeMethods.Release(url);
        }
    }
}
