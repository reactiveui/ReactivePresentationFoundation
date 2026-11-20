// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The part of one <see cref="Glyphs"/> element that is highlighted, in the coordinates of the element.</summary>
/// <param name="Glyphs">The element.</param>
/// <param name="Bounds">The highlighted rectangle.</param>
internal sealed record FixedHighlight(Glyphs Glyphs, Rect Bounds);
