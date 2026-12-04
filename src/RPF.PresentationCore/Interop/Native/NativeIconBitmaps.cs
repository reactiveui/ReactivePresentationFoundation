// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Native;

/// <summary>Holds the bitmaps and the hot spot of a native icon or cursor. The handles stay private; the reader of icons asks for them.</summary>
internal readonly record struct NativeIconBitmaps
{
    /// <summary>The colour bitmap, or zero for a monochrome icon.</summary>
    private readonly IntPtr _color;

    /// <summary>The mask bitmap; for a monochrome icon it holds the mask above the image and is twice as high.</summary>
    private readonly IntPtr _mask;

    /// <summary>Initializes a new instance of the <see cref="NativeIconBitmaps"/> struct.</summary>
    /// <param name="color">The colour bitmap, or zero for a monochrome icon.</param>
    /// <param name="mask">The mask bitmap, or zero.</param>
    /// <param name="isIcon">Whether the handle is an icon rather than a cursor.</param>
    /// <param name="hotspotX">The horizontal hot spot of a cursor.</param>
    /// <param name="hotspotY">The vertical hot spot of a cursor.</param>
    internal NativeIconBitmaps(IntPtr color, IntPtr mask, bool isIcon, int hotspotX, int hotspotY)
    {
        _color = color;
        _mask = mask;
        IsIcon = isIcon;
        HotspotX = hotspotX;
        HotspotY = hotspotY;
    }

    /// <summary>Gets a value indicating whether the handle is an icon rather than a cursor.</summary>
    internal bool IsIcon { get; }

    /// <summary>Gets the horizontal hot spot of a cursor.</summary>
    internal int HotspotX { get; }

    /// <summary>Gets the vertical hot spot of a cursor.</summary>
    internal int HotspotY { get; }

    /// <summary>Gets the colour bitmap.</summary>
    /// <returns>The handle, or zero for a monochrome icon.</returns>
    internal IntPtr GetColor() => _color;

    /// <summary>Gets the mask bitmap.</summary>
    /// <returns>The handle, or zero.</returns>
    internal IntPtr GetMask() => _mask;
}
