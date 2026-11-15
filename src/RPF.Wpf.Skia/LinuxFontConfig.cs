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
    internal static SKTypeface? TryLoad(Typeface request)
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        try
        {
            return Load(request);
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

    /// <summary>Matches the request and verifies that Fontconfig did not substitute another family.</summary>
    /// <param name="request">The requested family and style.</param>
    /// <returns>An owned matching face, or null.</returns>
    private static SKTypeface? Load(Typeface request)
    {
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
                return File.Exists(path) ? SKTypeface.FromFile(path, index) : null;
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

    /// <summary>Applies the requested family and style to a Fontconfig pattern.</summary>
    /// <param name="pattern">The pattern to configure.</param>
    /// <param name="request">The requested family and style.</param>
    /// <returns>Whether every property and substitution succeeded.</returns>
    private static bool ConfigurePattern(nint pattern, Typeface request)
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
            && NativeMethods.ConfigSubstitute(0, pattern, 0) != 0;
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
        /// <param name="kind">Zero for a request pattern.</param>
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

        /// <summary>Converts an OpenType weight to Fontconfig's weight scale.</summary>
        /// <param name="weight">The OpenType weight.</param>
        /// <returns>The Fontconfig weight.</returns>
        [LibraryImport("libfontconfig.so.1", EntryPoint = "FcWeightFromOpenType")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int WeightFromOpenType(int weight);
    }
}
