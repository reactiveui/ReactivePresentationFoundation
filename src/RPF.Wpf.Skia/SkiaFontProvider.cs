// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia font provider behavior.</summary>
internal static class SkiaFontProvider
{
    // One immutable typeface is retained for the process lifetime and shared by measurement and drawing.
    /// <summary>Stores the typeface.</summary>
    private static readonly Lazy<SKTypeface> Typeface = new(Load);

    /// <summary>Gets the default.</summary>
    internal static SKTypeface Default => Typeface.Value;

    /// <summary>Performs the load operation.</summary>
    /// <returns>The operation result.</returns>
    private static SKTypeface Load()
    {
        var configured = Environment.GetEnvironmentVariable("RPF_FONT_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return SKTypeface.FromFile(configured) ?? throw new InvalidOperationException($"RPF_FONT_PATH is not a readable font: {configured}");
        }

        return !OperatingSystem.IsLinux() ? SKTypeface.Default : LoadLinuxFont();
    }

    /// <summary>Finds an installed TrueType font for Skia builds without fontconfig.</summary>
    /// <returns>The first readable font.</returns>
    private static SKTypeface LoadLinuxFont()
    {
        // The Linux NoDependencies Skia build requires explicit fonts rather than fontconfig enumeration.
        foreach (var path in new[]
        {
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
            "/usr/share/fonts/truetype/liberation2/LiberationSans-Regular.ttf",
            "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
        }

        )
        {
            if (File.Exists(path) && SKTypeface.FromFile(path) is { } font)
            {
                return font;
            }
        }

        foreach (var directory in new[]
        {
            "/usr/share/fonts",
            "/usr/local/share/fonts",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/fonts")
        }

        )
        {
            if (!Directory.Exists(directory))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(directory, "*.ttf", SearchOption.AllDirectories))
            {
                if (SKTypeface.FromFile(path) is { } font)
                {
                    return font;
                }
            }
        }

        throw new InvalidOperationException("RPF needs an installed TrueType font on Linux. Install a font package or set RPF_FONT_PATH to a readable font file.");
    }
}
