// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Turns the segments of a hard line, formatted without a width limit, into the items of total-fit breaking.</summary>
internal sealed class ParagraphItemsBuilder
{
    /// <summary>Holds the items.</summary>
    private readonly ParagraphItems _items = new();

    /// <summary>Holds the context.</summary>
    private readonly LineContext _context;

    /// <summary>The segments of the hard line.</summary>
    private readonly List<LineSegment> _segments;

    /// <summary>Holds the previous.</summary>
    private BreakInfo _previous;

    /// <summary>Holds the has previous.</summary>
    private bool _hasPrevious;

    /// <summary>Holds the has content.</summary>
    private bool _hasContent;

    /// <summary>Holds the hyphen properties.</summary>
    private TextRunProperties? _hyphenProperties;

    /// <summary>Holds the hyphen width.</summary>
    private int _hyphenWidth;

    /// <summary>Initializes a new instance of the <see cref="ParagraphItemsBuilder"/> class.</summary>
    /// <param name="context">The context.</param>
    /// <param name="segments">The segments of the hard line.</param>
    private ParagraphItemsBuilder(LineContext context, List<LineSegment> segments)
    {
        _context = context;
        _segments = segments;
    }

    /// <summary>Builds the items of a hard line.</summary>
    /// <param name="context">The context the segments were formatted in (without a width limit).</param>
    /// <param name="segments">The segments of the hard line in logical order.</param>
    /// <returns>The items.</returns>
    internal static ParagraphItems Build(LineContext context, List<LineSegment> segments)
    {
        var builder = new ParagraphItemsBuilder(context, segments);
        for (var index = 0; index < segments.Count; index++)
        {
            builder.AddSegment(index);
        }

        return builder._items;
    }

    /// <summary>Adds a segment: text as one cluster for each shaped cluster, a tab or an object as one box, other segments as characters without width.</summary>
    /// <param name="index">The index of the segment.</param>
    private void AddSegment(int index)
    {
        var segment = _segments[index];
        if (segment.Kind == LineSegmentKind.Text)
        {
            AddText(index, segment);
        }
        else if (segment.Kind == LineSegmentKind.Tab)
        {
            _items.NoteTab();
            AddWhole(segment, new(LineBreakClass.Tab, null, null));
        }
        else if (segment.Kind == LineSegmentKind.Embedded)
        {
            var embedded = (TextEmbeddedObject)segment.Run;
            AddWhole(segment, new(LineBreakClass.Ideograph, embedded.BreakBefore, embedded.BreakAfter));
        }
        else
        {
            _items.AddLength(segment.Length);
        }
    }

    /// <summary>Adds the clusters of a text segment.</summary>
    /// <param name="index">The index of the segment.</param>
    /// <param name="segment">The segment.</param>
    private void AddText(int index, LineSegment segment)
    {
        if (_context.Hyphenator is { } service)
        {
            LineHyphenation.Prepare(segment, service);
        }

        for (var cluster = 0; cluster < segment.ClusterCount; cluster++)
        {
            var start = segment.GetClusterStart(cluster);
            var current = BreakInfo.ForCluster(_segments, index, cluster).Follow(_previous, _hasPrevious);
            var decision = _hasPrevious && _hasContent ? BreakInfo.Decide(_previous, current) : BreakDecision.No;
            var hyphen = decision == BreakDecision.No && _hasContent && segment.HyphenDependent is { } marks && marks[cluster] > 0 ? GetHyphenWidth(segment) : 0;
            Add(current, segment.GetClusterWidth(cluster), segment.GetClusterStart(cluster + 1) - start, decision != BreakDecision.No, hyphen);
        }
    }

    /// <summary>Performs the step 'add whole'.</summary>
    /// <param name="segment">The segment.</param>
    /// <param name="info">The info.</param>
    private void AddWhole(LineSegment segment, in BreakInfo info)
    {
        var current = info.Follow(_previous, _hasPrevious);
        var decision = _hasPrevious && _hasContent ? BreakInfo.Decide(_previous, current) : BreakDecision.No;
        Add(current, segment.Width, segment.Length, decision != BreakDecision.No, 0);
    }

    /// <summary>Performs the step 'add'.</summary>
    /// <param name="current">The current.</param>
    /// <param name="width">The width.</param>
    /// <param name="length">The length.</param>
    /// <param name="breakBefore">The breakBefore.</param>
    /// <param name="hyphenWidth">The hyphenWidth.</param>
    private void Add(in BreakInfo current, int width, int length, bool breakBefore, int hyphenWidth)
    {
        var space = LineBreakClasses.IsWhitespace(current.Class);
        _items.AddCluster(width, length, space, breakBefore, hyphenWidth);
        _hasContent |= !space;
        _previous = current;
        _hasPrevious = true;
    }

    /// <summary>Performs the step 'get hyphen width'.</summary>
    /// <param name="segment">The segment.</param>
    /// <returns>The result.</returns>
    private int GetHyphenWidth(LineSegment segment)
    {
        if (!ReferenceEquals(_hyphenProperties, segment.Properties))
        {
            _hyphenProperties = segment.Properties;
            _hyphenWidth = LineBuilder.SumWidths(LineHyphenation.Shape(segment, _context));
        }

        return _hyphenWidth;
    }
}
