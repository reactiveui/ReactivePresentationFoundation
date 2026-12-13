// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Holds the types that the list editing passes between its steps.</summary>
internal static partial class TextEditorLists
{
    /// <summary>Describes the paragraphs between two offsets, from the first to the last.</summary>
    /// <param name="First">The first paragraph.</param>
    /// <param name="Last">The last paragraph.</param>
    /// <param name="EndsAtParagraphEnd">Whether the range reaches the end of the last paragraph.</param>
    internal readonly record struct ParagraphRange(Paragraph First, Paragraph Last, bool EndsAtParagraphEnd = true);

    /// <summary>Describes where a paragraph lies in the plain text of its document.</summary>
    /// <param name="Paragraph">The paragraph.</param>
    /// <param name="Start">The offset of the first character.</param>
    /// <param name="End">The offset after the last character, before the separator.</param>
    private readonly record struct ParagraphSpan(Paragraph Paragraph, int Start, int End);
}
