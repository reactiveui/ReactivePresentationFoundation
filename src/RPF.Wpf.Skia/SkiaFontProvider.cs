// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Shares a bounded set of font faces without disposing references held by consumers.</summary>
internal static partial class SkiaFontProvider
{
    /// <summary>Defines the maximum number of requested font faces.</summary>
    private const int RequestedFaceCapacity = 32;

    /// <summary>Bounds retained system fallback faces independently of requested families.</summary>
    private const int FallbackFaceCapacity = 32;

    /// <summary>Defines the OpenType threshold for a bold face.</summary>
    private const int BoldWeightThreshold = 600;

    /// <summary>The portable serif family name.</summary>
    private const string SerifFamily = "Serif";

    /// <summary>Stores the font cache synchronization gate.</summary>
    private static readonly FontCacheLock Gate = new();

    /// <summary>Stores shared immutable font faces.</summary>
    private static readonly Dictionary<FontFaceKey, SkiaResolvedFont> Faces = [];

    /// <summary>Tracks requested faces in insertion order for bounded eviction.</summary>
    private static readonly Queue<FontFaceKey> FaceInsertionOrder = new();

    /// <summary>Retains a bounded set of glyph fallback candidates.</summary>
    private static readonly List<FallbackFace> FallbackFaces = [];

    /// <summary>Retains ranked results and physical faces for Linux glyph fallback.</summary>
    private static readonly LinuxFallbackCache LinuxFallback = new();

    /// <summary>Lazily stores known Linux fallback font files, including absent files.</summary>
    private static readonly Dictionary<string, SKTypeface?> LinuxFallbackFaces = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Retains Fontconfig rendering adjustments by physical fallback file and original request.</summary>
    private static readonly Dictionary<(string Path, FontFaceKey Request), SkiaFontStyle> LinuxFallbackStyles = [];

    /// <summary>Stores the shared plain text font request.</summary>
    private static readonly Typeface DefaultRequest = new("Segoe UI");

    /// <summary>Stores the original lazy default face used by plain text rendering.</summary>
    private static readonly Lazy<SkiaResolvedFont> DefaultFace = new(static () => ResolveFont(DefaultRequest));

    /// <summary>Gets the default font face.</summary>
    internal static SKTypeface Default => DefaultFace.Value.Face;

    /// <summary>Gets the plain text font request.</summary>
    internal static Typeface DefaultTypeface => DefaultRequest;

    /// <summary>Gets the retained requested-face entry count.</summary>
    internal static int RetainedFaceCount
    {
        get
        {
            lock (Gate)
            {
                return Faces.Count;
            }
        }
    }

    /// <summary>Creates the default font with its native rendering adjustments.</summary>
    /// <param name="size">The requested font size.</param>
    /// <returns>An owned native font.</returns>
    internal static SKFont CreateDefaultFont(float size) => DefaultFace.Value.CreateFont(size);

    /// <summary>Checks visible glyph coverage without requiring standalone joiner or variation glyphs.</summary>
    /// <param name="font">The native font.</param>
    /// <param name="text">The complete text or grapheme.</param>
    /// <returns>Whether every visible scalar is covered.</returns>
    internal static bool Covers(SKFont font, ReadOnlySpan<char> text)
    {
        if (font.ContainsGlyphs(text))
        {
            return true;
        }

        foreach (var rune in text.EnumerateRunes())
        {
            if (!IsShapingControl(rune) && !font.ContainsGlyph(rune.Value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Finds an installed face covering a complete grapheme.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <param name="ownedFaces">Receives transient faces once the retained cache is full.</param>
    /// <param name="language">The BCP 47 language of the text, which ranks the faces of that language first, or null.</param>
    /// <returns>The matching face, or null when installed fonts do not cover it.</returns>
    internal static SkiaResolvedFont? ResolveFallback(Typeface request, ReadOnlySpan<char> grapheme, List<SKTypeface> ownedFaces, string? language = null)
    {
        if (OperatingSystem.IsLinux())
        {
            return LinuxFallback.Resolve(request, grapheme, 0, language);
        }

        var weight = request.Weight.ToOpenTypeWeight();
        var width = request.Stretch.ToOpenTypeStretch();
        var slant = request.Style == FontStyles.Normal ? SKFontStyleSlant.Upright : SKFontStyleSlant.Italic;
        lock (Gate)
        {
            foreach (var cached in FallbackFaces)
            {
                if (Matches(cached, request, (weight, width, slant), language) && HasCoverage(cached.Face, grapheme))
                {
                    return new(cached.Face);
                }
            }

            using var style = new SKFontStyle(weight, width, slant);
            var loaded = MatchSystemFallback(request, style, grapheme, language);
            if (loaded is null)
            {
                return null;
            }

            if (FallbackFaces.Count < FallbackFaceCapacity)
            {
                FallbackFaces.Add(new(loaded, request.FontFamily.Source, weight, width, slant) { Language = language });
            }
            else
            {
                ownedFaces.Add(loaded);
            }

            return new(loaded);
        }
    }

    /// <summary>Resolves a shared font face.</summary>
    /// <param name="face">The requested face.</param>
    /// <returns>The shared face.</returns>
    internal static SKTypeface Resolve(Typeface face) => ResolveFont(face).Face;

    /// <summary>Resolves the native face and its rendering adjustments together.</summary>
    /// <param name="face">The requested face.</param>
    /// <returns>The shared face and adjustments.</returns>
    internal static SkiaResolvedFont ResolveFont(Typeface face)
    {
        var bold = face.Weight.ToOpenTypeWeight() >= BoldWeightThreshold;
        var italic = face.Style != FontStyles.Normal;
        var key = FontFaceKey.Requested(face);
        lock (Gate)
        {
            if (Faces.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var loaded = Load(face, bold, italic);
            if (Faces.Count >= RequestedFaceCapacity)
            {
                // Consumers can still own the evicted managed face. Let its finalizer release
                // the native reference only after those consumers have released it.
                _ = Faces.Remove(FaceInsertionOrder.Dequeue());
            }

            Faces.Add(key, loaded);
            FaceInsertionOrder.Enqueue(key);
            return loaded;
        }
    }

    /// <summary>Recognizes scalars interpreted by shaping rather than rendered independently.</summary>
    /// <param name="rune">The Unicode scalar.</param>
    /// <returns>Whether the scalar need not have a standalone glyph.</returns>
    internal static bool IsShapingControl(System.Text.Rune rune) => System.Text.Rune.GetUnicodeCategory(rune) == System.Globalization.UnicodeCategory.Format
        || rune.Value is >= 0xFE00 and <= 0xFE0F or >= 0xE0100 and <= 0xE01EF;

    /// <summary>Checks coverage with the current Skia font API.</summary>
    /// <param name="face">The candidate face.</param>
    /// <param name="text">The complete grapheme.</param>
    /// <returns>Whether the candidate covers all visible scalars.</returns>
    internal static bool HasCoverage(SKTypeface face, ReadOnlySpan<char> text)
    {
        using var font = new SKFont(face);
        return Covers(font, text);
    }

    /// <summary>Checks a cached fallback's requested family and style.</summary>
    /// <param name="cached">The retained fallback.</param>
    /// <param name="request">The requested family.</param>
    /// <param name="style">The requested weight, width and slant.</param>
    /// <param name="language">The requested language, or null.</param>
    /// <returns>Whether the request matches.</returns>
    private static bool Matches(in FallbackFace cached, Typeface request, (int Weight, int Width, SKFontStyleSlant Slant) style, string? language) => cached.Weight == style.Weight
        && cached.Width == style.Width && cached.Slant == style.Slant && string.Equals(cached.Language, language, StringComparison.OrdinalIgnoreCase)
        && string.Equals(cached.Family, request.FontFamily.Source, StringComparison.OrdinalIgnoreCase);

    /// <summary>Matches native system fonts and rejects incomplete grapheme candidates.</summary>
    /// <param name="request">The font request.</param>
    /// <param name="style">The native font style.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <param name="language">The BCP 47 language of the text, or null.</param>
    /// <returns>An owned matching face, or null.</returns>
    private static SKTypeface? MatchSystemFallback(Typeface request, SKFontStyle style, ReadOnlySpan<char> grapheme, string? language)
    {
        foreach (var rune in grapheme.EnumerateRunes())
        {
            if (IsShapingControl(rune))
            {
                continue;
            }

            var candidate = SKFontManager.Default.MatchCharacter(request.FontFamily.Source, style, language is null ? null : [language], rune.Value);
            if (candidate is null)
            {
                continue;
            }

            if (HasCoverage(candidate, grapheme))
            {
                return candidate;
            }

            candidate.Dispose();
        }

        return null;
    }

    /// <summary>Loads installed Noto files without requiring Fontconfig in the native runtime.</summary>
    /// <param name="request">The font request.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <returns>A shared matching face, or null when fonts are absent or incomplete.</returns>
    private static SkiaResolvedFont? LoadLinuxFallback(Typeface request, ReadOnlySpan<char> grapheme)
    {
        var family = GetLogicalFamily(request.FontFamily.Source) == SerifFamily ? SerifFamily : "Sans";
        var variant = request.Weight.ToOpenTypeWeight() >= BoldWeightThreshold ? "Bold" : "Regular";
        string[] paths =
        [
            $"/usr/share/fonts/opentype/noto/Noto{family}CJK-{variant}.ttc",
            "/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf",
            $"/usr/share/fonts/google-noto-{family.ToLowerInvariant()}-cjk-fonts/Noto{family}CJK-{variant}.ttc",
            "/usr/share/fonts/google-noto-color-emoji-fonts/NotoColorEmoji.ttf",
            "/usr/share/fonts/google-noto-color-emoji-fonts/Noto-COLRv1.ttf",
        ];
        foreach (var path in paths)
        {
            ref var candidate = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(LinuxFallbackFaces, path, out var exists);
            if (!exists)
            {
                candidate = File.Exists(path) ? SkiaFontFiles.Record(SKTypeface.FromFile(path), path, 0) : null;
            }

            if (candidate is null)
            {
                continue;
            }

            if (HasCoverage(candidate, grapheme))
            {
                return new(candidate, GetLinuxFallbackStyle(request, path));
            }
        }

        return null;
    }

    /// <summary>Retrieves or computes the rendering style for a selected Linux fallback.</summary>
    /// <param name="request">The original font request.</param>
    /// <param name="path">The selected physical file.</param>
    /// <returns>The selected fallback's rendering adjustments.</returns>
    private static SkiaFontStyle GetLinuxFallbackStyle(Typeface request, string path)
    {
        if (LinuxFallbackStyles.Count >= FallbackFaceCapacity)
        {
            LinuxFallbackStyles.Clear();
        }

        var key = (path, FontFaceKey.Requested(request));
        ref var style = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(LinuxFallbackStyles, key, out var exists);
        if (!exists)
        {
            style = LinuxFontConfig.GetFallbackStyle(request, path);
        }

        return style;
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
    private static string GetVariant(bool bold, bool italic, string regular, string boldItalic, string italicName) => (bold, italic) switch
    {
        (true, true) => boldItalic,
        (true, false) => "Bold",
        (false, true) => italicName,
        _ => regular,
    };

    /// <summary>Loads a requested font face or an explicit portable fallback.</summary>
    /// <param name="face">The requested face.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <returns>The loaded font.</returns>
    private static SkiaResolvedFont Load(Typeface face, bool bold, bool italic)
    {
        var suffix = GetVariant(bold, italic, string.Empty, "BOLD_ITALIC", "ITALIC").ToUpperInvariant();
        var variable = suffix.Length == 0 ? "RPF_FONT_PATH" : $"RPF_FONT_{suffix}_PATH";
        var configured = Environment.GetEnvironmentVariable(variable);
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return new(SkiaFontFiles.Record(SKTypeface.FromFile(configured), configured, 0) ?? throw new InvalidOperationException($"The configured font is unreadable: {configured}"));
        }

        if (OperatingSystem.IsLinux())
        {
            var installed = LinuxFontConfig.TryLoad(face, out var adjustments);
            return installed is null ? new(LoadLinuxFont(face, bold, italic, variable)) : new(installed, adjustments);
        }

        using var style = new SKFontStyle(face.Weight.ToOpenTypeWeight(), face.Stretch.ToOpenTypeStretch(), italic ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright);
        return new(LoadInstalledFont(face.FontFamily.Source, style)
            ?? SKTypeface.FromFamilyName("Arial", style)
            ?? throw new InvalidOperationException("No matching font face is available."));
    }

    /// <summary>Loads a family from the fonts of Windows or macOS, including macOS fonts that the system left inactive.</summary>
    /// <param name="family">The requested family.</param>
    /// <param name="style">The requested native style.</param>
    /// <returns>An owned face of the family, or the default face of the system when no installed font has the name.</returns>
    private static SKTypeface? LoadInstalledFont(string family, SKFontStyle style)
    {
        if (OperatingSystem.IsMacOS())
        {
            if (SKFontManager.Default.MatchFamily(family, style) is { } active)
            {
                return active;
            }

            _ = MacUserFonts.EnsureRegistered();
        }

        return SKTypeface.FromFamilyName(family, style);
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
        var fedoraFamily = family == "Mono" ? "sans-mono" : family.ToLowerInvariant();
        string[] paths =
        [
            $"/usr/share/fonts/truetype/dejavu/DejaVu{dejavuFamily}{dejavuSuffix}.ttf",
            $"/usr/share/fonts/truetype/liberation2/Liberation{family}-{liberation}.ttf",
            $"/usr/share/fonts/truetype/liberation/Liberation{family}-{liberation}.ttf",
            $"/usr/share/fonts/dejavu-{fedoraFamily}-fonts/DejaVu{dejavuFamily}{dejavuSuffix}.ttf",
            $"/usr/share/fonts/liberation-{family.ToLowerInvariant()}-fonts/Liberation{family}-{liberation}.ttf",
        ];
        foreach (var path in paths)
        {
            if (File.Exists(path) && SkiaFontFiles.Record(SKTypeface.FromFile(path), path, 0) is { } font)
            {
                return font;
            }
        }

        throw new InvalidOperationException($"No requested font variant is installed. Install DejaVu/Liberation fonts or configure {variable}.");
    }

    /// <summary>Retains a fallback face with its requested style.</summary>
    /// <param name="Face">The shared native face.</param>
    /// <param name="Family">The requested family.</param>
    /// <param name="Weight">The requested OpenType weight.</param>
    /// <param name="Width">The requested OpenType width.</param>
    /// <param name="Slant">The requested slant.</param>
    private readonly record struct FallbackFace(SKTypeface Face, string Family, int Weight, int Width, SKFontStyleSlant Slant)
    {
        /// <summary>Gets the language the face was selected for, or null.</summary>
        internal string? Language { get; init; }
    }
}
