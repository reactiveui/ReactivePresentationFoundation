// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The outcome of line breaking.</summary>
/// <param name="Segments">The segments of the line in logical order.</param>
/// <param name="IsTerminated">Whether the line ends with a newline or a line or paragraph end run.</param>
/// <param name="ReachedEnd">Whether the line consumed all fetched content without a terminator and without a break.</param>
internal readonly record struct BreakResult(List<LineSegment> Segments, bool IsTerminated, bool ReachedEnd = false);
