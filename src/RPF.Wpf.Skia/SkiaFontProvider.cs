// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Shares a bounded set of process lifetime font faces.</summary>
internal static class SkiaFontProvider
{
    /// <summary>Defines the maximum number of requested font faces.</summary>
    private const int RequestedFaceCapacity = 32;

    /// <summary>Defines the OpenType threshold for a bold face.</summary>
    private const int BoldWeightThreshold = 600;

    /// <summary>The portable serif family name.</summary>
    private const string SerifFamily = "Serif";

    /// <summary>Stores the font cache synchronization gate.</summary>
    private static readonly FontCacheLock Gate = new();

    /// <summary>Stores shared immutable font faces.</summary>
    private static readonly Dictionary<string, SKTypeface> Faces = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Stores the original lazy default face used by plain text rendering.</summary>
    private static readonly Lazy<SKTypeface> DefaultFace = new(static () => Resolve(new("Segoe UI")));

    /// <summary>Gets the default font face.</summary>
    internal static SKTypeface Default => DefaultFace.Value;

    /// <summary>Resolves a shared font face.</summary>
    /// <param name="face">The requested face.</param>
    /// <returns>The shared face.</returns>
    internal static SKTypeface Resolve(Typeface face)
    {
        var bold = face.Weight.ToOpenTypeWeight() >= BoldWeightThreshold;
        var italic = face.Style != FontStyles.Normal;
        var key = $"{face.FontFamily.Source}|{face.Weight.ToOpenTypeWeight()}|{face.Style}|{face.Stretch.ToOpenTypeStretch()}";
        lock (Gate)
        {
            if (Faces.TryGetValue(key, out var cached))
            {
                return cached;
            }

            // Returned faces remain alive because measurement and drawing share them.
            if (Faces.Count >= RequestedFaceCapacity)
            {
                key = $"fallback|{GetLogicalFamily(face.FontFamily.Source)}|{bold}|{italic}";
                if (Faces.TryGetValue(key, out cached))
                {
                    return cached;
                }
            }

            var loaded = Load(face, bold, italic);
            Faces.Add(key, loaded);
            return loaded;
        }
    }

    /// <summary>Maps font names to installed portable families.</summary>
    /// <param name="source">The requested family name.</param>
    /// <returns>The portable family category.</returns>
    private static string GetLogicalFamily(string source)
    {
        if (source.Contains("Mono", StringComparison.OrdinalIgnoreCase)
            || source.Contains("Consolas", StringComparison.OrdinalIgnoreCase)
            || source.Contains("Courier", StringComparison.OrdinalIgnoreCase))
        {
            return "Mono";
        }

        return ((source.Contains(SerifFamily, StringComparison.OrdinalIgnoreCase) && !source.Contains("Sans", StringComparison.OrdinalIgnoreCase))
            || source.Contains("Times", StringComparison.OrdinalIgnoreCase)
            || source.Contains("Georgia", StringComparison.OrdinalIgnoreCase))
            ? SerifFamily
            : "Sans";
    }

    /// <summary>Gets an explicit installed font variant name.</summary>
    /// <param name="bold">Whether the variant is bold.</param>
    /// <param name="italic">Whether the variant is italic.</param>
    /// <param name="regular">The regular name.</param>
    /// <param name="boldItalic">The combined variant name.</param>
    /// <param name="italicName">The italic variant name.</param>
    /// <returns>The installed variant name.</returns>
    private static string GetVariant(bool bold, bool italic, string regular, string boldItalic, string italicName)
    {
        if (bold && italic)
        {
            return boldItalic;
        }

        if (bold)
        {
            return "Bold";
        }

        return italic ? italicName : regular;
    }

    /// <summary>Loads a requested font face or an explicit portable fallback.</summary>
    /// <param name="face">The requested face.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <returns>The loaded font.</returns>
    private static SKTypeface Load(Typeface face, bool bold, bool italic)
    {
        var suffix = GetVariant(bold, italic, string.Empty, "BOLD_ITALIC", "ITALIC").ToUpperInvariant();
        var variable = suffix.Length == 0 ? "RPF_FONT_PATH" : $"RPF_FONT_{suffix}_PATH";
        var configured = Environment.GetEnvironmentVariable(variable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return SKTypeface.FromFile(configured) ?? throw new InvalidOperationException($"The configured font is unreadable: {configured}");
        }

        if (OperatingSystem.IsLinux())
        {
            return LoadLinuxFont(face, bold, italic, variable);
        }

        using var style = new SKFontStyle(face.Weight.ToOpenTypeWeight(), face.Stretch.ToOpenTypeStretch(), italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        return SKTypeface.FromFamilyName(face.FontFamily.Source, style)
            ?? SKTypeface.FromFamilyName("Arial", style)
            ?? throw new InvalidOperationException("No matching font face is available.");
    }

    /// <summary>Loads an actual regular, bold, italic, or bold italic face on Linux.</summary>
    /// <param name="face">The requested face.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="variable">The explicit configuration variable.</param>
    /// <returns>The installed portable font.</returns>
    private static SKTypeface LoadLinuxFont(Typeface face, bool bold, bool italic, string variable)
    {
        var family = GetLogicalFamily(face.FontFamily.Source);
        var dejavu = family == SerifFamily ? GetVariant(bold, italic, string.Empty, "BoldItalic", "Italic") : GetVariant(bold, italic, string.Empty, "BoldOblique", "Oblique");
        var liberation = GetVariant(bold, italic, "Regular", "BoldItalic", "Italic");
        var dejavuFamily = family == "Mono" ? "SansMono" : family;
        var dejavuSuffix = dejavu.Length > 0 ? $"-{dejavu}" : string.Empty;
        string[] paths =
        [
            $"/usr/share/fonts/truetype/dejavu/DejaVu{dejavuFamily}{dejavuSuffix}.ttf",
            $"/usr/share/fonts/truetype/liberation2/Liberation{family}-{liberation}.ttf",
            $"/usr/share/fonts/truetype/liberation/Liberation{family}-{liberation}.ttf",
        ];
        foreach (var path in paths)
        {
            if (File.Exists(path) && SKTypeface.FromFile(path) is { } font)
            {
                return font;
            }
        }

        throw new InvalidOperationException($"No requested font variant is installed. Install DejaVu/Liberation fonts or configure {variable}.");
    }
}
