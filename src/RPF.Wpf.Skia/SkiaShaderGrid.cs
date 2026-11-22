// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>The pixel grid that a pixel shader runs over, which covers the rendered bounds of an effect.</summary>
/// <param name="Left">The device pixel column of the left edge.</param>
/// <param name="Top">The device pixel row of the top edge.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="ScaleX">The pixels per local unit horizontally.</param>
/// <param name="ScaleY">The pixels per local unit vertically.</param>
internal readonly record struct SkiaShaderGrid(int Left, int Top, int Width, int Height, double ScaleX, double ScaleY)
{
    /// <summary>The number of bytes of a pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>Creates the image description of the grid, with premultiplied BGRA pixels.</summary>
    /// <returns>The description.</returns>
    internal SKImageInfo CreateInfo() => new(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul);

    /// <summary>Gets the rectangle that the grid covers in local units.</summary>
    /// <returns>The rectangle.</returns>
    internal Rect GetLocalBounds() => new(Left / ScaleX, Top / ScaleY, Width / ScaleX, Height / ScaleY);
}
