// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>The drawn part of a cursor image, in pixels.</summary>
/// <param name="Width">The width of the drawn part.</param>
/// <param name="Height">The height of the drawn part.</param>
/// <param name="HotX">The horizontal hot spot relative to the drawn part.</param>
/// <param name="HotY">The vertical hot spot relative to the drawn part.</param>
internal readonly record struct NativeCursorExtent(int Width, int Height, int HotX, int HotY);
