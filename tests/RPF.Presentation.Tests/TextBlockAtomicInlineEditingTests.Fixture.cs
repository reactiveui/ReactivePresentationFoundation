// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Provides a direct paragraph split fixture with two preexisting trailing anchors.</summary>
public sealed partial class TextBlockAtomicInlineEditingTests
{
    /// <summary>Holds the original ownership and character identities for a paragraph split.</summary>
    private sealed class DirectSplitFixture
    {
        /// <summary>The expected retained prefix length.</summary>
        private readonly int _offset;

        /// <summary>The inherited document context.</summary>
        private readonly object _context = new();

        /// <summary>Initializes a new instance of the <see cref="DirectSplitFixture"/> class.</summary>
        /// <param name="offset">The split offset in the first run.</param>
        internal DirectSplitFixture(int offset)
        {
            _offset = offset;
            First = new("abcd") { FontSize = FirstFontSize };
            Paragraph = new(First) { TextAlignment = TextAlignment.Right };
            foreach (var tail in Tails)
            {
                Paragraph.Inlines.Add(tail);
            }

            Document = new(Paragraph) { DataContext = _context };
            Position = First.ContentStart.GetPositionAtOffset(offset)!;
            Anchors = CaptureAnchors(Tails);
        }

        /// <summary>Gets the original run whose text is split.</summary>
        internal Run First { get; }

        /// <summary>Gets the original paragraph whose prefix remains.</summary>
        internal Paragraph Paragraph { get; }

        /// <summary>Gets the attached document.</summary>
        internal FlowDocument Document { get; }

        /// <summary>Gets the existing trailing run identities.</summary>
        internal CallbackRun[] Tails { get; } = [new("tail0"), new("tail1")];

        /// <summary>Gets the preexisting trailing character anchors.</summary>
        internal TextPointer[] Anchors { get; }

        /// <summary>Gets the public edit position.</summary>
        internal TextPointer Position { get; }

        /// <summary>Captures the callback-visible graph and positions.</summary>
        /// <returns>The current graph and anchor invariants.</returns>
        internal MoveObservation Observe()
        {
            return new(
                HasCompleteGraph(Document, First, Tails),
                HasCompleteParagraph(),
                HaveContext(Tails, _context),
                HaveLiveAnchors(Document, Tails, Anchors));
        }

        /// <summary>Checks the complete retained paragraph and newly attached sibling.</summary>
        /// <returns>Whether both block lists and their populated split content are committed.</returns>
        private bool HasCompleteParagraph() => Document.Blocks.Count == 2
                && ReferenceEquals(Document.Blocks[0], Paragraph)
                && Paragraph.Inlines.Count == 1
                && Document.Blocks[1] is Paragraph second
                && HasCompleteSuffix(second);

        /// <summary>Checks the cloned suffix formatting and moved child identities.</summary>
        /// <param name="second">The attached second paragraph.</param>
        /// <returns>Whether the entire trailing range and its owners are committed.</returns>
        private bool HasCompleteSuffix(Paragraph second) => second.Inlines.Count == 3
                && second.Inlines[0] is Run suffix
                && suffix.Text == "abcd"[_offset..]
                && Math.Abs(suffix.FontSize - FirstFontSize) < FormattingTolerance
                && second.TextAlignment == TextAlignment.Right
                && ReferenceEquals(second.Inlines[1], Tails[0])
                && ReferenceEquals(second.Inlines[2], Tails[1])
                && ReferenceEquals(Tails[0].Parent, second)
                && ReferenceEquals(Tails[1].Parent, second);
    }
}
