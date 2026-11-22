// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>The place of a misspelled word in the text of a control.</summary>
/// <param name="Start">The UTF-16 offset of the first character.</param>
/// <param name="Length">The number of UTF-16 units.</param>
internal readonly record struct SpellingErrorSpan(int Start, int Length)
{
    /// <summary>Gets the offset behind the last character.</summary>
    internal int End => Start + Length;
}
