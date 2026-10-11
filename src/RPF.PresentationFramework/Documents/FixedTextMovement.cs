// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A move of a position in the text of a fixed document.</summary>
internal enum FixedTextMovement
{
    /// <summary>One character forward.</summary>
    NextCharacter,

    /// <summary>One character back.</summary>
    PreviousCharacter,

    /// <summary>To the start of the next word.</summary>
    NextWord,

    /// <summary>To the start of the word, or of the previous word when at the start of a word.</summary>
    PreviousWord,

    /// <summary>To the start of the line.</summary>
    LineStart,

    /// <summary>To the end of the line.</summary>
    LineEnd,

    /// <summary>One line down, to the nearest place of the caret column.</summary>
    NextLine,

    /// <summary>One line up, to the nearest place of the caret column.</summary>
    PreviousLine,

    /// <summary>To the start of the next paragraph.</summary>
    NextParagraph,

    /// <summary>To the start of the paragraph, or of the previous paragraph when at the start of a paragraph.</summary>
    PreviousParagraph,

    /// <summary>To the start of the document.</summary>
    DocumentStart,

    /// <summary>To the end of the document.</summary>
    DocumentEnd,
}
