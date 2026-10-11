// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>The size, resolution and native pixel format of an encoded image, read from its header without decoding pixels.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Format">The pixel format that the Windows imaging codec of the container reports for the first frame.</param>
/// <param name="Palette">The palette of an indexed format, or null.</param>
/// <param name="DpiX">The horizontal resolution, valid when <paramref name="HasDpi"/> is true.</param>
/// <param name="DpiY">The vertical resolution, valid when <paramref name="HasDpi"/> is true.</param>
/// <param name="HasDpi">Whether the header holds the resolution of the container.</param>
internal sealed record ImageHeader(int Width, int Height, PixelFormat Format, BitmapPalette? Palette, double DpiX, double DpiY, bool HasDpi);
