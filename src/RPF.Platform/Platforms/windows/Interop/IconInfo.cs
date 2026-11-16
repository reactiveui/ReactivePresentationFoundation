// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Describes the bitmaps of an icon or cursor (ICONINFO).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct IconInfo
{
    /// <summary>Gets or sets whether the structure describes an icon; zero describes a cursor.</summary>
    internal int IsIcon { get; set; }

    /// <summary>Gets or sets the horizontal hot spot of a cursor.</summary>
    internal uint HotspotX { get; set; }

    /// <summary>Gets or sets the vertical hot spot of a cursor.</summary>
    internal uint HotspotY { get; set; }

    /// <summary>Gets or sets the mask bitmap.</summary>
    internal nint Mask { get; set; }

    /// <summary>Gets or sets the colour bitmap.</summary>
    internal nint Color { get; set; }
}
