// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Marks a clause of the composition text with the style that the input method assigns to it.</summary>
/// <param name="Start">The index of the first UTF-16 code unit of the clause in the composition text.</param>
/// <param name="Length">The number of UTF-16 code units of the clause.</param>
/// <param name="Style">The style of the clause.</param>
public readonly record struct ImePreeditRun(int Start, int Length, ImePreeditStyle Style)
{
    /// <summary>Gets the requested line color as 0xAARRGGBB, or null to use the foreground of the text.</summary>
    public uint? UnderlineArgb { get; init; }

    /// <summary>Gets whether the input method requests a bold line independently of the clause style.</summary>
    public bool BoldUnderline { get; init; }
}
