// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides standard font widths.</summary>
public static class FontStretches
{
    /// <summary>Defines the condensed OpenType width.</summary>
    private const int CondensedWidth = 3;

    /// <summary>Defines the expanded OpenType width.</summary>
    private const int ExpandedWidth = 7;

    /// <summary>Gets the normal width.</summary>
    public static FontStretch Normal => default;

    /// <summary>Gets the condensed width.</summary>
    public static FontStretch Condensed => FontStretch.FromOpenTypeStretch(CondensedWidth);

    /// <summary>Gets the expanded width.</summary>
    public static FontStretch Expanded => FontStretch.FromOpenTypeStretch(ExpandedWidth);
}
