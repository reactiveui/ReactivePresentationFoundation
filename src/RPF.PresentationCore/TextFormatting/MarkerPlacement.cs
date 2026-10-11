// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The formatted marker of a line and where it and the main text start, in ideal units from the start of the line.</summary>
/// <param name="Segments">The shaped text of the marker in logical order.</param>
/// <param name="Width">The advance of the marker.</param>
/// <param name="Start">The distance from the start of the line to the start of the marker.</param>
/// <param name="TextStart">The distance from the start of the line to the start of the main text.</param>
internal sealed record MarkerPlacement(List<LineSegment> Segments, int Width, int Start, int TextStart);
