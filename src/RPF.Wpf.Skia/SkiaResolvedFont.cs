// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Pairs a shared typeface with the rendering adjustments for its request.</summary>
/// <param name="Face">The physical typeface.</param>
/// <param name="Style">The synthetic style adjustments.</param>
/// <param name="CanCacheShape">Whether shared shaping resources may retain the face.</param>
internal readonly record struct SkiaResolvedFont(SKTypeface Face, SkiaFontStyle Style = default, bool CanCacheShape = true)
{
    /// <summary>Creates a native font with the selected style.</summary>
    /// <param name="size">The requested size.</param>
    /// <returns>An owned native font.</returns>
    internal SKFont CreateFont(float size) => new(Face, size, 1, Style.SkewX) { Embolden = Style.Embolden };
}
