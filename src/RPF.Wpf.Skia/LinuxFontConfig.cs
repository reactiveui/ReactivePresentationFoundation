// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Wpf.Skia;

/// <summary>Discovers installed Linux font files independently of the minimal Skia font manager.</summary>
internal static partial class LinuxFontConfig
{
    /// <summary>Loads an exact installed family, or leaves selection to the deterministic fallback.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <returns>An owned face, or null if discovery is unavailable or the family is absent.</returns>
    internal static SKTypeface? TryLoad(Typeface request) => TryLoad(request, out _);

    /// <summary>Loads an installed face and reads its requested rasterization adjustments.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="style">The adjustments from the resolved Fontconfig pattern.</param>
    /// <returns>An owned face when an installed family matched.</returns>
    internal static SKTypeface? TryLoad(Typeface request, out SkiaFontStyle style)
    {
        style = default;
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        try
        {
            return Load(request, out style);
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }
        catch (BadImageFormatException)
        {
            return null;
        }
    }

    /// <summary>Applies Fontconfig rendering rules to a previously selected fallback file.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="path">The selected fallback file.</param>
    /// <returns>The rendering adjustments for the selected face.</returns>
    internal static SkiaFontStyle GetFallbackStyle(Typeface request, string path)
    {
        try
        {
            return PrepareFallbackStyle(request, path);
        }
        catch (DllNotFoundException)
        {
            return default;
        }
        catch (EntryPointNotFoundException)
        {
            return default;
        }
        catch (BadImageFormatException)
        {
            return default;
        }
    }

    /// <summary>Prepares a rendering pattern without rematching the selected face.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="path">The selected fallback file.</param>
    /// <returns>The rendering adjustments for the selected face.</returns>
    private static SkiaFontStyle PrepareFallbackStyle(Typeface request, string path)
    {
        const int scanSubstitution = 2; // FcMatchScan
        var font = NativeMethods.FreeTypeQuery(path, 0, 0, out _);
        if (font == 0)
        {
            return default;
        }

        try
        {
            if (NativeMethods.ConfigSubstitute(0, font, scanSubstitution) == 0)
            {
                return default;
            }

            var pattern = NativeMethods.PatternCreate();
            if (pattern == 0)
            {
                return default;
            }

            try
            {
                if (!ConfigurePattern(pattern, request))
                {
                    return default;
                }

                NativeMethods.DefaultSubstitute(pattern);
                var prepared = NativeMethods.FontRenderPrepare(0, pattern, font);
                if (prepared == 0)
                {
                    return default;
                }

                try
                {
                    return GetStyle(prepared);
                }
                finally
                {
                    NativeMethods.PatternDestroy(prepared);
                }
            }
            finally
            {
                NativeMethods.PatternDestroy(pattern);
            }
        }
        finally
        {
            NativeMethods.PatternDestroy(font);
        }
    }

    /// <summary>Matches the request and verifies that Fontconfig did not substitute another family.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <param name="style">The adjustments from the resolved Fontconfig pattern.</param>
    /// <returns>An owned matching face, or null.</returns>
    private static SKTypeface? Load(Typeface request, out SkiaFontStyle style)
    {
        style = default;
        var pattern = NativeMethods.PatternCreate();
        if (pattern == 0)
        {
            return null;
        }

        try
        {
            if (!ConfigurePattern(pattern, request))
            {
                return null;
            }

            NativeMethods.DefaultSubstitute(pattern);
            var match = NativeMethods.FontMatch(0, pattern, out _);
            if (match == 0)
            {
                return null;
            }

            try
            {
                if (!HasFamily(match, request.FontFamily.Source)
                    || NativeMethods.PatternGetString(match, "file", 0, out var file) != 0
                    || Marshal.PtrToStringUTF8(file) is not { Length: > 0 } path)
                {
                    return null;
                }

                // Skia supports Fontconfig/FreeType's full index encoding: the low 16 bits
                // select the collection face and the upper bits select a named variable instance.
                // Masking the upper bits silently loads the default instance (often regular).
                var index = NativeMethods.PatternGetInteger(match, "index", 0, out var value) == 0 ? value : 0;
                style = GetStyle(match);
                return File.Exists(path) ? SkiaFontFiles.Record(SKTypeface.FromFile(path, index), path, index) : null;
            }
            finally
            {
                NativeMethods.PatternDestroy(match);
            }
        }
        finally
        {
            NativeMethods.PatternDestroy(pattern);
        }
    }

    /// <summary>Reads the supported rendering adjustments of a prepared pattern.</summary>
    /// <param name="pattern">The prepared font pattern.</param>
    /// <returns>The rendering adjustments.</returns>
    private static SkiaFontStyle GetStyle(nint pattern) => new(
        NativeMethods.PatternGetBool(pattern, "embolden", 0, out var bold) == 0 && bold != 0,
        GetSkewX(pattern));

    /// <summary>Reads the horizontal shear used for synthetic italic.</summary>
    /// <param name="pattern">The matched pattern.</param>
    /// <returns>The horizontal shear in Skia coordinates.</returns>
    private static float GetSkewX(nint pattern)
    {
        if (NativeMethods.PatternGetMatrix(pattern, "matrix", 0, out var pointer) != 0 || pointer == 0)
        {
            return 0;
        }

        const double identityTolerance = 1E-9;
        var matrix = Marshal.PtrToStructure<FontConfigMatrix>(pointer);

        // Fontconfig uses positive Y upwards. Skia's glyph coordinate system uses positive Y downwards.
        return Math.Abs(matrix.Xx - 1) <= identityTolerance
            && Math.Abs(matrix.Yx) <= identityTolerance
            && Math.Abs(matrix.Yy - 1) <= identityTolerance
            && float.IsFinite((float)matrix.Xy)
            ? -(float)matrix.Xy
            : 0;
    }

    /// <summary>Applies the requested family and style to a Fontconfig pattern.</summary>
    /// <param name="pattern">The pattern to configure.</param>
    /// <param name="request">The requested family and style.</param>
    /// <param name="config">A borrowed configuration, or zero for the default.</param>
    /// <returns>Whether every property and substitution succeeded.</returns>
    private static bool ConfigurePattern(nint pattern, Typeface request, nint config = 0)
    {
        var configSlant = FontConfigSlant.Italic;
        if (request.Style == FontStyles.Normal)
        {
            configSlant = FontConfigSlant.Roman;
        }
        else if (request.Style == FontStyles.Oblique)
        {
            configSlant = FontConfigSlant.Oblique;
        }

        return NativeMethods.PatternAddString(pattern, "family", request.FontFamily.Source) != 0
            && NativeMethods.PatternAddInteger(pattern, "weight", NativeMethods.WeightFromOpenType(request.Weight.ToOpenTypeWeight())) != 0
            && NativeMethods.PatternAddInteger(pattern, "width", (int)GetWidth(request)) != 0
            && NativeMethods.PatternAddInteger(pattern, "slant", (int)configSlant) != 0
            && NativeMethods.ConfigSubstitute(config, pattern, 0) != 0;
    }

    /// <summary>Converts the OpenType width class to Fontconfig's width scale.</summary>
    /// <param name="request">The requested face.</param>
    /// <returns>The corresponding Fontconfig width.</returns>
    private static FontConfigWidth GetWidth(Typeface request) => (OpenTypeWidth)request.Stretch.ToOpenTypeStretch() switch
    {
        OpenTypeWidth.UltraCondensed => FontConfigWidth.UltraCondensed,
        OpenTypeWidth.ExtraCondensed => FontConfigWidth.ExtraCondensed,
        OpenTypeWidth.Condensed => FontConfigWidth.Condensed,
        OpenTypeWidth.SemiCondensed => FontConfigWidth.SemiCondensed,
        OpenTypeWidth.SemiExpanded => FontConfigWidth.SemiExpanded,
        OpenTypeWidth.Expanded => FontConfigWidth.Expanded,
        OpenTypeWidth.ExtraExpanded => FontConfigWidth.ExtraExpanded,
        OpenTypeWidth.UltraExpanded => FontConfigWidth.UltraExpanded,
        _ => FontConfigWidth.Normal,
    };

    /// <summary>Checks every localized family name on the matched font.</summary>
    /// <param name="pattern">The matched font pattern.</param>
    /// <param name="familyName">The requested family.</param>
    /// <returns>Whether the font belongs to the exact requested family.</returns>
    private static bool HasFamily(nint pattern, string familyName)
    {
        for (var index = 0; NativeMethods.PatternGetString(pattern, "family", index, out var value) == 0; index++)
        {
            if (string.Equals(Marshal.PtrToStringUTF8(value), familyName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The four coefficients of Fontconfig's native FcMatrix in row-major order.</summary>
    /// <param name="Xx">The horizontal scale.</param>
    /// <param name="Xy">The horizontal shear.</param>
    /// <param name="Yx">The vertical shear.</param>
    /// <param name="Yy">The vertical scale.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct FontConfigMatrix(double Xx, double Xy, double Yx, double Yy);

    /// <summary>Defines source-generated, Native AOT-compatible Fontconfig bindings.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates an empty pattern.</summary>
        /// <returns>The owned pattern.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternCreate")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint PatternCreate();

        /// <summary>Destroys an owned pattern.</summary>
        /// <param name="pattern">The pattern.</param>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternDestroy")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void PatternDestroy(nint pattern);

        /// <summary>Adds a UTF-8 string property.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The value.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternAddString", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternAddString(nint pattern, string name, string value);

        /// <summary>Adds an integer property.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The property name.</param>
        /// <param name="value">The value.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternAddInteger", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternAddInteger(nint pattern, string name, int value);

        /// <summary>Applies configuration substitutions.</summary>
        /// <param name="config">Zero for the default configuration.</param>
        /// <param name="pattern">The pattern.</param>
        /// <param name="kind">Whether rules apply to the request, font, or scan pattern.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcConfigSubstitute")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int ConfigSubstitute(nint config, nint pattern, int kind);

        /// <summary>Fills omitted request properties.</summary>
        /// <param name="pattern">The pattern.</param>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcDefaultSubstitute")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void DefaultSubstitute(nint pattern);

        /// <summary>Finds the closest installed font.</summary>
        /// <param name="config">Zero for the default configuration.</param>
        /// <param name="pattern">The request.</param>
        /// <param name="result">The result status.</param>
        /// <returns>An owned matched pattern.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcFontMatch")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint FontMatch(nint config, nint pattern, out int result);

        /// <summary>Reads the pattern for a face in a font file.</summary>
        /// <param name="file">The physical file.</param>
        /// <param name="index">The file face index.</param>
        /// <param name="blanks">The deprecated blanks argument.</param>
        /// <param name="count">The number of file faces.</param>
        /// <returns>An owned font pattern.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcFreeTypeQuery", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint FreeTypeQuery(string file, int index, nint blanks, out int count);

        /// <summary>Prepares the rendering pattern for a selected physical face.</summary>
        /// <param name="config">Zero for the default configuration.</param>
        /// <param name="pattern">The request pattern.</param>
        /// <param name="font">The selected font pattern.</param>
        /// <returns>An owned rendering pattern.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcFontRenderPrepare")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint FontRenderPrepare(nint config, nint pattern, nint font);

        /// <summary>Reads a UTF-8 property owned by the pattern.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The property name.</param>
        /// <param name="index">The value index.</param>
        /// <param name="value">The borrowed UTF-8 value.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternGetString", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternGetString(nint pattern, string name, int index, out nint value);

        /// <summary>Reads an integer property.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The property name.</param>
        /// <param name="index">The value index.</param>
        /// <param name="value">The value.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternGetInteger", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternGetInteger(nint pattern, string name, int index, out int value);

        /// <summary>Reads a boolean property represented by a native integer.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The property name.</param>
        /// <param name="index">The value index.</param>
        /// <param name="value">The property value.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternGetBool", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternGetBool(nint pattern, string name, int index, out int value);

        /// <summary>Reads a matrix owned by the pattern.</summary>
        /// <param name="pattern">The pattern.</param>
        /// <param name="name">The property name.</param>
        /// <param name="index">The value index.</param>
        /// <param name="value">The borrowed matrix pointer.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcPatternGetMatrix", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PatternGetMatrix(nint pattern, string name, int index, out nint value);

        /// <summary>Converts an OpenType weight to Fontconfig's weight scale.</summary>
        /// <param name="weight">The OpenType weight.</param>
        /// <returns>The Fontconfig weight.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcWeightFromOpenType")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int WeightFromOpenType(int weight);
    }
}
