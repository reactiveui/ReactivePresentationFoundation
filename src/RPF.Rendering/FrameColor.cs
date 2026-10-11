// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Rendering;

/// <summary>An unpremultiplied sRGB color with byte-sized channels.</summary>
/// <param name = "Red">The red channel.</param>
/// <param name = "Green">The green channel.</param>
/// <param name = "Blue">The blue channel.</param>
/// <param name = "Alpha">The alpha channel.</param>
public readonly record struct FrameColor(byte Red, byte Green, byte Blue, byte Alpha);
