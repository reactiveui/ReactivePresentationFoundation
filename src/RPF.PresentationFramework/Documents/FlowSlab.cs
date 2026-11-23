// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>One column of a page: a horizontal band of the document laid out in a single column.</summary>
/// <param name="Top">The top of the band in document coordinates.</param>
/// <param name="Bottom">The bottom of the band in document coordinates.</param>
/// <param name="TextStart">The first UTF-16 offset of the band.</param>
/// <param name="TextEnd">The UTF-16 offset after the band.</param>
/// <param name="EndedBy">What forced the band to end, or none when the next content did not fit.</param>
internal readonly record struct FlowSlab(double Top, double Bottom, int TextStart, int TextEnd, FlowBreakKind EndedBy)
{
    /// <summary>Gets the height of the band.</summary>
    internal double Height => Bottom - Top;
}
