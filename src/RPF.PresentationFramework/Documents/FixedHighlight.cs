// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The part of one glyph run element or one image that is highlighted, in the coordinates of the element.</summary>
/// <param name="Element">The element.</param>
/// <param name="Bounds">The highlighted rectangle.</param>
/// <param name="Line">The index of the line of the element on its page, in reading order.</param>
internal sealed record FixedHighlight(UIElement Element, Rect Bounds, int Line = 0);
