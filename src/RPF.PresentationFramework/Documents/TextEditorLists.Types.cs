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

    /// <summary>Collects the paragraphs that a selection covers from the segments of the top level blocks in reading order.</summary>
    private sealed class ParagraphScan
    {
        /// <summary>Stores the first selected offset.</summary>
        private readonly int _start;

        /// <summary>Stores the offset after the last selected character.</summary>
        private readonly int _end;

        /// <summary>Stores the offset where the next paragraph starts.</summary>
        private int _spanStart;

        /// <summary>Stores whether the first paragraph of the selection was found.</summary>
        private bool _found;

        /// <summary>Stores whether a paragraph in front of the selection was seen.</summary>
        private bool _seen;

        /// <summary>Stores the first paragraph of the selection.</summary>
        private ParagraphSpan _first;

        /// <summary>Stores the last paragraph of the selection so far.</summary>
        private ParagraphSpan _last;

        /// <summary>Stores the last paragraph in front of the selection.</summary>
        private ParagraphSpan _latest;

        /// <summary>Initializes a new instance of the <see cref="ParagraphScan"/> class.</summary>
        /// <param name="start">The first selected offset.</param>
        /// <param name="end">The offset after the last selected character.</param>
        /// <param name="firstOffset">The offset of the first segment that is added.</param>
        internal ParagraphScan(int start, int end, int firstOffset)
        {
            _start = start;
            _end = end;
            _spanStart = firstOffset;
        }

        /// <summary>Gets whether the last paragraph of the selection is known, so that no later segment changes the result.</summary>
        internal bool IsComplete { get; private set; }

        /// <summary>Takes the segments of the next top level block.</summary>
        /// <param name="segments">The segments.</param>
        internal void Add(List<FlowDocument.DocumentSegment> segments)
        {
            for (var index = 0; index < segments.Count && !IsComplete; index++)
            {
                AddSegment(segments[index]);
            }
        }

        /// <summary>Gets the paragraphs of the selection.</summary>
        /// <param name="first">Receives the first paragraph that ends at or after the start, or the last paragraph in front of the selection when none does.</param>
        /// <param name="last">Receives the last paragraph that starts in front of the end.</param>
        /// <returns>Whether the segments held a paragraph from the start on, or in front of it.</returns>
        internal bool TryGetResult(out ParagraphSpan first, out ParagraphSpan last)
        {
            if (_found)
            {
                first = _first;
                last = _last;
                return true;
            }

            first = _latest;
            last = _latest;
            return _seen;
        }

        /// <summary>Takes a segment, where a block container resets the start of the next paragraph as a paragraph separator does.</summary>
        /// <param name="segment">The segment.</param>
        private void AddSegment(FlowDocument.DocumentSegment segment)
        {
            if (segment.Element is BlockUIContainer)
            {
                _spanStart = segment.Start + segment.Text.Length;
            }
            else if (segment.IsParagraphBreak)
            {
                var span = new ParagraphSpan(segment.Paragraph, _spanStart, segment.Start);
                _spanStart = segment.Start + ParagraphSeparatorLength;
                AddSpan(span);
            }
        }

        /// <summary>Takes a paragraph.</summary>
        /// <param name="span">The paragraph.</param>
        private void AddSpan(ParagraphSpan span)
        {
            if (!_found)
            {
                AddBeforeFirst(span);
            }
            else if (span.Start >= _end)
            {
                IsComplete = true;
            }
            else
            {
                _last = span;
            }
        }

        /// <summary>Takes a paragraph while the first paragraph of the selection is not known.</summary>
        /// <param name="span">The paragraph.</param>
        private void AddBeforeFirst(ParagraphSpan span)
        {
            if (span.End < _start)
            {
                _latest = span;
                _seen = true;
                return;
            }

            _first = span;
            _last = span;
            _found = true;
            IsComplete = _end <= _start;
        }
    }
}
