// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Renders a visual tree into a premultiplied BGRA pixel buffer.</summary>
public interface IVisualRasterizer
{
    /// <summary>Draws a visual over existing pixels.</summary>
    /// <param name="visual">The visual to draw.</param>
    /// <param name="pixels">Tightly packed premultiplied BGRA rows, updated in place.</param>
    /// <param name="pixelWidth">The width in pixels.</param>
    /// <param name="pixelHeight">The height in pixels.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY);
}
