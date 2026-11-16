// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>A maximal run of text at one embedding level.</summary>
/// <param name="Start">The first UTF-16 index, relative to the analyzed text.</param>
/// <param name="Length">The number of UTF-16 code units.</param>
/// <param name="Level">The embedding level.</param>
internal readonly record struct BidiRun(int Start, int Length, byte Level)
{
    /// <summary>Gets the exclusive end.</summary>
    internal int End => Start + Length;

    /// <summary>Gets a value indicating whether the run is shaped and read from right to left.</summary>
    internal bool IsRightToLeft => Bidi.IsRightToLeft(Level);
}
