// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A range of the text of a fixed document, with its start before or at its end.</summary>
internal readonly record struct FixedTextRange
{
    /// <summary>Initializes a new instance of the <see cref="FixedTextRange"/> struct; the ends are put in document order.</summary>
    /// <param name="first">One end of the range.</param>
    /// <param name="second">The other end of the range.</param>
    internal FixedTextRange(FixedTextPosition first, FixedTextPosition second)
    {
        Start = first <= second ? first : second;
        End = first <= second ? second : first;
    }

    /// <summary>Gets the start of the range.</summary>
    internal FixedTextPosition Start { get; }

    /// <summary>Gets the end of the range.</summary>
    internal FixedTextPosition End { get; }

    /// <summary>Gets a value indicating whether the range holds no characters.</summary>
    internal bool IsEmpty => Start == End;
}
