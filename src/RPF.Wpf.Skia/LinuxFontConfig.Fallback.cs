// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Wpf.Skia;

/// <summary>Finds installed faces that cover missing graphemes on Linux.</summary>
internal static partial class LinuxFontConfig
{
    /// <summary>The native coverage pattern property.</summary>
    private const string CoverageProperty = "charset";

    /// <summary>The Fontconfig property that names the language a face must support.</summary>
    private const string LanguageProperty = "lang";

    /// <summary>Finds the best readable installed face covering every visible scalar.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <param name="retained">Previously retained faces to borrow by physical identity.</param>
    /// <param name="identity">The chosen file and complete Fontconfig face index.</param>
    /// <param name="config">A borrowed configuration, or zero for the system configuration.</param>
    /// <param name="language">The BCP 47 language of the text, which ranks the faces of that language first, or null.</param>
    /// <returns>The resolved face, which the caller owns unless it was already retained.</returns>
    internal static SkiaResolvedFont? TryLoadFallback(
        Typeface request,
        ReadOnlySpan<char> grapheme,
        Dictionary<(string Path, int Index), SKTypeface> retained,
        out (string Path, int Index) identity,
        nint config = 0,
        string? language = null)
    {
        identity = default;
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        try
        {
            return LoadFallback(request, grapheme, retained, (config, language), out identity);
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null;
        }
    }

    /// <summary>Builds a Fontconfig request and searches the sorted candidates.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <param name="retained">Previously retained faces keyed by physical identity.</param>
    /// <param name="settings">The borrowed Fontconfig configuration and the language of the text, or null.</param>
    /// <param name="identity">The chosen file and full index.</param>
    /// <returns>The resolved face, or null.</returns>
    private static SkiaResolvedFont? LoadFallback(
        Typeface request,
        ReadOnlySpan<char> grapheme,
        Dictionary<(string Path, int Index), SKTypeface> retained,
        (nint Config, string? Language) settings,
        out (string Path, int Index) identity)
    {
        identity = default;
        var config = settings.Config;
        var charset = NativeMethods.CharSetCreate();
        if (charset == 0)
        {
            return null;
        }

        try
        {
            if (!AddVisibleScalars(charset, grapheme))
            {
                return null;
            }

            var pattern = NativeMethods.PatternCreate();
            if (pattern == 0)
            {
                return null;
            }

            try
            {
                if (NativeMethods.PatternAddCharSet(pattern, CoverageProperty, charset) == 0
                    || (settings.Language is not null && NativeMethods.PatternAddString(pattern, LanguageProperty, settings.Language) == 0)
                    || !ConfigurePattern(pattern, request, config))
                {
                    return null;
                }

                NativeMethods.DefaultSubstitute(pattern);

                // Trimming can discard a full-cluster face when earlier faces collectively
                // cover its characters in different fonts.
                var fonts = NativeMethods.FontSort(config, pattern, 0, 0, out _);
                if (fonts == 0)
                {
                    return null;
                }

                try
                {
                    return FindFallback(fonts, pattern, charset, grapheme, retained, config, out identity);
                }
                finally
                {
                    NativeMethods.FontSetDestroy(fonts);
                }
            }
            finally
            {
                NativeMethods.PatternDestroy(pattern);
            }
        }
        finally
        {
            NativeMethods.CharSetDestroy(charset);
        }
    }

    /// <summary>Populates the required coverage with independently rendered scalars.</summary>
    /// <param name="charset">The mutable request character set.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <returns>Whether a nonempty set was successfully built.</returns>
    private static bool AddVisibleScalars(nint charset, ReadOnlySpan<char> grapheme)
    {
        var hasVisibleScalar = false;
        foreach (var rune in grapheme.EnumerateRunes())
        {
            if (SkiaFontProvider.IsShapingControl(rune))
            {
                continue;
            }

            if (NativeMethods.CharSetAddChar(charset, (uint)rune.Value) == 0)
            {
                return false;
            }

            hasVisibleScalar = true;
        }

        return hasVisibleScalar;
    }

    /// <summary>Tests candidates in Fontconfig order, verifying coverage in Skia.</summary>
    /// <param name="fonts">The borrowed FcFontSet.</param>
    /// <param name="pattern">The request pattern.</param>
    /// <param name="charset">The complete coverage required of a single candidate.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <param name="retained">Previously retained faces keyed by physical identity.</param>
    /// <param name="config">The borrowed Fontconfig configuration.</param>
    /// <param name="identity">The chosen file and full index.</param>
    /// <returns>The first prepared candidate covering the grapheme, or null.</returns>
    private static SkiaResolvedFont? FindFallback(
        nint fonts,
        nint pattern,
        nint charset,
        ReadOnlySpan<char> grapheme,
        Dictionary<(string Path, int Index), SKTypeface> retained,
        nint config,
        out (string Path, int Index) identity)
    {
        identity = default;

        // FcFontSet stores nfont, sfont and then the pointer to its borrowed pattern array.
        const int patternsOffset = sizeof(int) + sizeof(int);
        var count = Marshal.ReadInt32(fonts);
        var patterns = Marshal.ReadIntPtr(fonts, patternsOffset);
        for (var offset = 0; offset < count; offset++)
        {
            var candidate = Marshal.ReadIntPtr(patterns, offset * IntPtr.Size);
            if (NativeMethods.PatternGetCharSet(candidate, CoverageProperty, 0, out var coverage) != 0
                || NativeMethods.CharSetIsSubset(charset, coverage) == 0)
            {
                continue;
            }

            var prepared = NativeMethods.FontRenderPrepare(config, pattern, candidate);
            if (prepared == 0)
            {
                continue;
            }

            try
            {
                var resolved = LoadPreparedFallback(prepared, grapheme, retained, out identity);
                if (resolved is not null)
                {
                    return resolved;
                }
            }
            finally
            {
                NativeMethods.PatternDestroy(prepared);
            }
        }

        return null;
    }

    /// <summary>Loads a prepared face and confirms real glyph coverage.</summary>
    /// <param name="prepared">The rendering pattern for the candidate.</param>
    /// <param name="grapheme">The complete grapheme.</param>
    /// <param name="retained">Previously retained faces keyed by physical identity.</param>
    /// <param name="identity">The file and full index when the face is accepted.</param>
    /// <returns>The verified candidate and rendering adjustments, or null.</returns>
    private static SkiaResolvedFont? LoadPreparedFallback(
        nint prepared,
        ReadOnlySpan<char> grapheme,
        Dictionary<(string Path, int Index), SKTypeface> retained,
        out (string Path, int Index) identity)
    {
        identity = default;
        if (NativeMethods.PatternGetString(prepared, "file", 0, out var file) != 0
            || Marshal.PtrToStringUTF8(file) is not { Length: > 0 } path)
        {
            return null;
        }

        var index = NativeMethods.PatternGetInteger(prepared, "index", 0, out var value) == 0 ? value : 0;
        var style = GetStyle(prepared);
        var key = (path, index);
        var borrowed = retained.TryGetValue(key, out var face);
        face ??= File.Exists(path) ? SkiaFontFiles.Record(SKTypeface.FromFile(path, index), path, index) : null;
        if (face is null)
        {
            return null;
        }

        var accepted = false;
        try
        {
            accepted = SkiaFontProvider.HasCoverage(face, grapheme);
            if (!accepted)
            {
                return null;
            }

            identity = key;
            return new(face, style, CanCacheShape: false);
        }
        finally
        {
            if (!accepted && !borrowed)
            {
                face.Dispose();
            }
        }
    }

    /// <summary>Bindings for temporary Fontconfig fallback query resources.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a mutable character set.</summary>
        /// <returns>The owned set.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcCharSetCreate")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint CharSetCreate();

        /// <summary>Releases a character set.</summary>
        /// <param name="charset">The owned set.</param>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcCharSetDestroy")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void CharSetDestroy(nint charset);

        /// <summary>Adds a Unicode scalar to the requested coverage.</summary>
        /// <param name="charset">The mutable character set.</param>
        /// <param name="scalar">The code point.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcCharSetAddChar")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int CharSetAddChar(nint charset, uint scalar);

        /// <summary>Adds a character set property to the request.</summary>
        /// <param name="pattern">The request pattern.</param>
        /// <param name="name">The native property name.</param>
        /// <param name="charset">The input character set.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternAddCharSet", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternAddCharSet(nint pattern, string name, nint charset);

        /// <summary>Reads a character set property from a candidate.</summary>
        /// <param name="pattern">The candidate pattern.</param>
        /// <param name="name">The native property name.</param>
        /// <param name="index">The property value index.</param>
        /// <param name="charset">The set borrowed from the pattern.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternGetCharSet", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternGetCharSet(nint pattern, string name, int index, out nint charset);

        /// <summary>Tests whether one set contains every scalar from another.</summary>
        /// <param name="subset">The required scalars.</param>
        /// <param name="superset">The scalars supplied by the candidate.</param>
        /// <returns>Nonzero when all required scalars are supplied.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcCharSetIsSubset")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int CharSetIsSubset(nint subset, nint superset);

        /// <summary>Sorts installed faces by match ranking.</summary>
        /// <param name="config">The configuration, or zero for the default.</param>
        /// <param name="pattern">The prepared query.</param>
        /// <param name="trim">Whether to remove faces adding no new coverage.</param>
        /// <param name="charset">Optional output pointer for aggregate coverage.</param>
        /// <param name="result">The native result status.</param>
        /// <returns>The owned candidate set.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcFontSort")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint FontSort(nint config, nint pattern, int trim, nint charset, out int result);

        /// <summary>Releases the candidate set and its references to the patterns.</summary>
        /// <param name="fonts">The owned candidate set.</param>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcFontSetDestroy")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void FontSetDestroy(nint fonts);
    }
}
