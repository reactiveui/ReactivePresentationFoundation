// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Stores per-request font rasterization adjustments.</summary>
/// <param name="Embolden">Whether to thicken the glyph outlines.</param>
/// <param name="SkewX">The horizontal shear in Skia coordinates.</param>
internal readonly record struct SkiaFontStyle(bool Embolden, float SkewX);
