// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Describes the mask bitmap of a cursor.</summary>
/// <param name="BitmapWidth">The width of the mask bitmap in pixels.</param>
/// <param name="BitmapHeight">The height of the mask bitmap in pixels, which is twice the height of the cursor when the cursor has no colour bitmap.</param>
/// <param name="HasColorBitmap">Whether the cursor has a colour bitmap beside its mask.</param>
/// <param name="HotSpotX">The horizontal hot spot of the cursor image.</param>
/// <param name="HotSpotY">The vertical hot spot of the cursor image.</param>
internal readonly record struct NativeCursorMaskInfo(int BitmapWidth, int BitmapHeight, bool HasColorBitmap, int HotSpotX, int HotSpotY);
