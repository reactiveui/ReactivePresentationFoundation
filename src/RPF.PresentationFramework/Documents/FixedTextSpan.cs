// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// A range of the text places of a fixed document (page, text run and offset), with its start before or at its end. It is the form in which the container
/// measures and reads a <see cref="FixedTextRange"/>: the range holds <see cref="ITextPointer"/> ends and <c>FixedTextContainer.GetSpan</c> maps them to places.
/// </summary>
internal readonly record struct FixedTextSpan
{
    /// <summary>Initializes a new instance of the <see cref="FixedTextSpan"/> struct; the ends are put in document order.</summary>
    /// <param name="first">One end of the range.</param>
    /// <param name="second">The other end of the range.</param>
    internal FixedTextSpan(FixedTextPosition first, FixedTextPosition second)
    {
        Start = first <= second ? first : second;
        End = first <= second ? second : first;
    }

    /// <summary>Gets the start of the range.</summary>
    internal FixedTextPosition Start { get; }

    /// <summary>Gets the end of the range.</summary>
    internal FixedTextPosition End { get; }

    /// <summary>
    /// Gets a value indicating whether the range reaches the end of the flow of the document, as WPF's Select All and selection to the end of the document do,
    /// which then holds the leftover hyperlinks that follow the text of each page; a selection that ends at the last character does not.
    /// </summary>
    internal bool IncludesFlowEnd { get; init; }

    /// <summary>Gets a value indicating whether the range holds no characters.</summary>
    internal bool IsEmpty => Start == End;
}
