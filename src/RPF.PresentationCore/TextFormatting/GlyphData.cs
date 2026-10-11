// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The glyphs of a shaped run in logical order.</summary>
/// <param name="Glyphs">The glyph indices.</param>
/// <param name="Advances">The glyph advances in device-independent units.</param>
/// <param name="Clusters">The index of the cluster of each glyph.</param>
internal readonly record struct GlyphData(ushort[] Glyphs, double[] Advances, int[] Clusters);
