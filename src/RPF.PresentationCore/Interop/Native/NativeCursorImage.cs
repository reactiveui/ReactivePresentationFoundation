// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Native;

/// <summary>Holds the image and hot spot of a native cursor.</summary>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="HotspotX">The horizontal hot spot in pixels.</param>
/// <param name="HotspotY">The vertical hot spot in pixels.</param>
/// <param name="Bgra">The pixels with straight alpha, four bytes each in the order blue, green, red, alpha, top row first.</param>
internal readonly record struct NativeCursorImage(int Width, int Height, int HotspotX, int HotspotY, byte[] Bgra);
