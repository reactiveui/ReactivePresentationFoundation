// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides system font enumeration.</summary>
public static partial class Fonts
{
    /// <summary>Gets the font families available from the system font collection.</summary>
    /// <remarks>The collection is cached on first access. Windows uses DirectWrite order when available, including named instances and simulated styles.</remarks>
    public static ICollection<FontFamily> SystemFontFamilies => SystemFontCatalog.Instance.Families;

    /// <summary>Gets the typefaces available from the system font collection.</summary>
    /// <remarks>The collection is cached on first access. Windows uses DirectWrite order when available, including named instances and simulated styles.</remarks>
    public static ICollection<Typeface> SystemTypefaces => SystemFontCatalog.Instance.Typefaces;
}
