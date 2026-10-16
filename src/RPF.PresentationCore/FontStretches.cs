// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable

namespace System.Windows;

/// <summary>Provides standard font widths.</summary>
public static class FontStretches
{
    /// <summary>Defines the extra-condensed OpenType width.</summary>
    private const int ExtraCondensedWidth = 2;

    /// <summary>Defines the condensed OpenType width.</summary>
    private const int CondensedWidth = 3;

    /// <summary>Defines the semi-condensed OpenType width.</summary>
    private const int SemiCondensedWidth = 4;

    /// <summary>Defines the semi-expanded OpenType width.</summary>
    private const int SemiExpandedWidth = 6;

    /// <summary>Defines the expanded OpenType width.</summary>
    private const int ExpandedWidth = 7;

    /// <summary>Defines the extra-expanded OpenType width.</summary>
    private const int ExtraExpandedWidth = 8;

    /// <summary>Defines the ultra-expanded OpenType width.</summary>
    private const int UltraExpandedWidth = 9;

    /// <summary>Stores the canonical names indexed by OpenType width minus one.</summary>
    private static readonly string[] Names = ["UltraCondensed", "ExtraCondensed", "Condensed", "SemiCondensed", "Normal", "SemiExpanded", "Expanded", "ExtraExpanded", "UltraExpanded"];

    /// <summary>Gets the ultra-condensed width.</summary>
    public static FontStretch UltraCondensed => FontStretch.FromOpenTypeStretch(1);

    /// <summary>Gets the extra-condensed width.</summary>
    public static FontStretch ExtraCondensed => FontStretch.FromOpenTypeStretch(ExtraCondensedWidth);

    /// <summary>Gets the condensed width.</summary>
    public static FontStretch Condensed => FontStretch.FromOpenTypeStretch(CondensedWidth);

    /// <summary>Gets the semi-condensed width.</summary>
    public static FontStretch SemiCondensed => FontStretch.FromOpenTypeStretch(SemiCondensedWidth);

    /// <summary>Gets the normal width.</summary>
    public static FontStretch Normal => default;

    /// <summary>Gets the medium width, which equals the normal width.</summary>
    public static FontStretch Medium => default;

    /// <summary>Gets the semi-expanded width.</summary>
    public static FontStretch SemiExpanded => FontStretch.FromOpenTypeStretch(SemiExpandedWidth);

    /// <summary>Gets the expanded width.</summary>
    public static FontStretch Expanded => FontStretch.FromOpenTypeStretch(ExpandedWidth);

    /// <summary>Gets the extra-expanded width.</summary>
    public static FontStretch ExtraExpanded => FontStretch.FromOpenTypeStretch(ExtraExpandedWidth);

    /// <summary>Gets the ultra-expanded width.</summary>
    public static FontStretch UltraExpanded => FontStretch.FromOpenTypeStretch(UltraExpandedWidth);

    /// <summary>Returns the canonical name of a valid OpenType width.</summary>
    /// <param name="stretch">The OpenType width.</param>
    /// <returns>The canonical stretch name.</returns>
    internal static string GetName(int stretch) => Names[stretch - 1];
}
