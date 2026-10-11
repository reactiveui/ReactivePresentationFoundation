// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>Finds the paragraphs that hold the ends of a range, also when floaters and figures lie in the text.</content>
public partial class FlowDocument
{
    /// <summary>Walks the segments of a document and finds the paragraphs that hold the two ends of a range, keeping the text of an anchored block apart from its host.</summary>
    /// <param name="start">The first offset of the range.</param>
    /// <param name="end">The offset after the range.</param>
    private sealed class SpanScan(int start, int end)
    {
        /// <summary>Stores the floaters and figures whose text is being walked, with the paragraph that was open when each began; null until one is met.</summary>
        private List<AnchorFrame>? _frames;

        /// <summary>Stores the offset where the paragraph that is being walked started, or minus one when none has.</summary>
        private int _begin = -1;

        /// <summary>Stores whether the paragraph that holds the start of the range was found.</summary>
        private bool _hasFirst;

        /// <summary>Gets the paragraph that holds the start of the range.</summary>
        internal ParagraphSpan First { get; private set; }

        /// <summary>Gets the paragraph that holds the end of the range.</summary>
        internal ParagraphSpan Last { get; private set; }

        /// <summary>Takes the next segment of the document.</summary>
        /// <param name="segment">The segment.</param>
        /// <returns>Whether both paragraphs were found.</returns>
        internal bool Add(DocumentSegment segment)
        {
            CloseFrames(segment);
            if (segment.Element is AnchoredBlock anchored)
            {
                OpenFrame(anchored, segment);
                return false;
            }

            if (segment.Element is BlockUIContainer)
            {
                _begin = -1;
                return false;
            }

            if (_begin < 0)
            {
                _begin = segment.Start;
            }

            return segment.IsParagraphBreak && CloseParagraph(segment);
        }

        /// <summary>Ends the paragraphs of floaters and figures that the segment does not belong to, and goes on with the paragraph that held them.</summary>
        /// <param name="segment">The segment.</param>
        private void CloseFrames(DocumentSegment segment)
        {
            while (_frames is { Count: > 0 } frames && !IsInsideAnchored(segment, frames[^1].Block))
            {
                _begin = frames[^1].Begin;
                frames.RemoveAt(frames.Count - 1);
            }
        }

        /// <summary>Starts the text of a floater or figure: the paragraph that holds it goes on after the block.</summary>
        /// <param name="anchored">The floater or figure.</param>
        /// <param name="segment">The segment of its anchor.</param>
        private void OpenFrame(AnchoredBlock anchored, DocumentSegment segment)
        {
            if (_begin < 0)
            {
                _begin = segment.Start;
            }

            (_frames ??= []).Add(new(anchored, segment.Start, _begin));
            _begin = -1;
        }

        /// <summary>Ends the paragraph that a paragraph break ends and checks whether it holds an end of the range.</summary>
        /// <param name="segment">The paragraph break.</param>
        /// <returns>Whether both paragraphs were found.</returns>
        private bool CloseParagraph(DocumentSegment segment)
        {
            var inside = _frames is { Count: > 0 } frames && frames[^1].Offset == _begin;
            var span = new ParagraphSpan(segment.Paragraph, _begin, segment.Start, inside);
            _begin = -1;
            if (!_hasFirst && span.Holds(start))
            {
                First = span;
                _hasFirst = true;
            }

            if (!_hasFirst || !span.Holds(end))
            {
                return false;
            }

            Last = span;
            return true;
        }

        /// <summary>A floater or figure whose text is being walked.</summary>
        /// <param name="Block">The floater or figure.</param>
        /// <param name="Offset">The offset of its anchor.</param>
        /// <param name="Begin">The offset where the paragraph that holds it started, or minus one.</param>
        private readonly record struct AnchorFrame(AnchoredBlock Block, int Offset, int Begin);
    }
}
