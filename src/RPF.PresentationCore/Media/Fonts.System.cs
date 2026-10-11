// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides system font enumeration.</summary>
public static partial class Fonts
{
    /// <summary>Gets the font families installed in the platform font directories.</summary>
    /// <remarks>Only single-face-readable TrueType and OpenType files are listed; the first face of a collection represents the collection. The list is read once, when first requested.</remarks>
    public static ICollection<FontFamily> SystemFontFamilies => SystemFontCatalog.Instance.Families;

    /// <summary>Gets the typefaces installed in the platform font directories.</summary>
    /// <remarks>Only single-face-readable TrueType and OpenType files are listed; the first face of a collection represents the collection. The list is read once, when first requested.</remarks>
    public static ICollection<Typeface> SystemTypefaces => SystemFontCatalog.Instance.Typefaces;
}
