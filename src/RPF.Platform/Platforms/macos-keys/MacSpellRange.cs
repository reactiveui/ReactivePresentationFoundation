// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>The range of a misspelling that <c>NSSpellChecker</c> returns (<c>NSRange</c>).</summary>
/// <param name="Location">The offset of the first UTF-16 unit, or <see cref="NotFound"/> when the text has no misspelling.</param>
/// <param name="Length">The number of UTF-16 units.</param>
internal readonly record struct MacSpellRange(long Location, long Length)
{
    /// <summary>The location that <c>NSNotFound</c> stands for: the largest <c>NSInteger</c> of a 64-bit process.</summary>
    internal const long NotFound = long.MaxValue;

    /// <summary>Gets a value indicating whether the range marks a misspelling.</summary>
    internal bool IsMisspelling => Location != NotFound && Length > 0;
}
