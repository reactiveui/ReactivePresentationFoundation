// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The line breaking state of one cluster: its class and what the pair rules need to know about the clusters before it.</summary>
/// <param name="Class">The class of the cluster, after the rules LB9 and LB10 resolved combining marks.</param>
/// <param name="Before">The break condition before the cluster (embedded objects only).</param>
/// <param name="After">The break condition after the cluster (embedded objects only).</param>
internal readonly record struct BreakInfo(LineBreakClass Class, LineBreakCondition? Before, LineBreakCondition? After)
{
    /// <summary>Gets the class of the last cluster that is not a space (the class a run of spaces stands behind).</summary>
    internal LineBreakClass Anchor { get; init; }

    /// <summary>Gets the class of the cluster before this one.</summary>
    internal LineBreakClass Prior { get; init; }

    /// <summary>Gets the number of regional indicators that end at this cluster.</summary>
    internal int RegionalCount { get; init; }

    /// <summary>Gets whether the cluster ends with a zero width joiner.</summary>
    internal bool AfterJoiner { get; init; }

    /// <summary>Gets whether the character of the cluster has a wide East Asian width.</summary>
    internal bool Wide { get; init; }

    /// <summary>Gets the class of the last character of the cluster, which differs from its class when the cluster ends with a virama.</summary>
    internal LineBreakClass Tail { get; init; }

    /// <summary>Gets whether the cluster is a quotation mark of the general category Pi.</summary>
    internal bool Initial { get; init; }

    /// <summary>Gets whether the cluster is a quotation mark of the general category Pf.</summary>
    internal bool Final { get; init; }

    /// <summary>Gets whether the cluster before this one has a wide East Asian width.</summary>
    internal bool PriorWide { get; init; }

    /// <summary>Gets whether the last cluster that is not a space is an initial quotation mark that LB15a keeps together with what follows.</summary>
    internal bool QuoteAnchor { get; init; }

    /// <summary>Gets whether a dictionary of the script of the cluster allows a break before it.</summary>
    internal bool DictionaryBreak { get; init; }

    /// <summary>Gets the cluster after this one.</summary>
    internal BreakLookahead Next { get; init; }

    /// <summary>Creates the information of a cluster of text.</summary>
    /// <param name="text">The text of the segment.</param>
    /// <param name="start">The index of the first character of the cluster.</param>
    /// <param name="end">The index after the last character of the cluster.</param>
    /// <returns>The information.</returns>
    internal static BreakInfo ForCluster(string text, int start, int end)
    {
        var codePoint = LineBreakClasses.CodePointAt(text, start);
        var value = LineBreakClasses.GetClass(codePoint);
        return new(value, null, null)
        {
            Wide = LineBreakClasses.IsWide(codePoint),
            Tail = end - start > 1 ? LineBreakClasses.GetClass(LineBreakClasses.LastCodePoint(text, start, end)) : value,
            AfterJoiner = LineBreakClasses.EndsWithJoiner(text, start, end),
            Initial = value == LineBreakClass.Quotation && LineBreakClasses.IsInitialQuote(codePoint),
            Final = value == LineBreakClass.Quotation && LineBreakClasses.IsFinalQuote(codePoint),
            Next = BreakLookahead.Scan(text, end),
        };
    }

    /// <summary>Creates the information of a cluster of a text segment of a line.</summary>
    /// <param name="segments">The segments of the line, which supply the clusters after the end of the segment.</param>
    /// <param name="index">The index of the segment.</param>
    /// <param name="cluster">The index of the cluster in the segment.</param>
    /// <returns>The information.</returns>
    internal static BreakInfo ForCluster(List<LineSegment> segments, int index, int cluster)
    {
        var segment = segments[index];
        var start = segment.GetClusterStart(cluster);
        var info = ForCluster(segment.Text, start, segment.GetClusterStart(cluster + 1));
        return info with
        {
            Next = info.Next.Present ? info.Next : BreakLookahead.AfterSegment(segments, index),
            DictionaryBreak = segment.HasDictionaryBreakAt(start),
        };
    }

    /// <summary>Decides whether a line may end between two clusters.</summary>
    /// <param name="previous">The cluster before the position, already followed.</param>
    /// <param name="current">The cluster after the position, already followed.</param>
    /// <returns>The decision.</returns>
    internal static BreakDecision Decide(in BreakInfo previous, in BreakInfo current)
    {
        if (previous.After == LineBreakCondition.BreakAlways || current.Before == LineBreakCondition.BreakAlways)
        {
            return BreakDecision.Forced;
        }

        return previous.After == LineBreakCondition.BreakRestrained || current.Before == LineBreakCondition.BreakRestrained ? BreakDecision.No : LineBreakRules.Decide(previous, current);
    }

    /// <summary>Resolves the cluster against the one before it (combining marks, runs of spaces, regional indicator pairs).</summary>
    /// <param name="previous">The cluster before this one.</param>
    /// <param name="hasPrevious">Whether there is a cluster before this one.</param>
    /// <returns>The resolved information.</returns>
    internal BreakInfo Follow(in BreakInfo previous, bool hasPrevious)
    {
        var joiner = AfterJoiner || Class == LineBreakClass.ZeroWidthJoiner;
        if (Class is not (LineBreakClass.CombiningMark or LineBreakClass.ZeroWidthJoiner))
        {
            return Resolve(Class, previous, hasPrevious, joiner);
        }

        return !hasPrevious || !LineBreakRules.IsAttachable(previous.Class)
            ? Resolve(LineBreakClass.Other, previous, hasPrevious, joiner)
            : this with
            {
                Class = previous.Class,
                Anchor = previous.Anchor,
                Prior = previous.Prior,
                RegionalCount = previous.RegionalCount,
                AfterJoiner = joiner,
                Wide = previous.Wide,
                Initial = previous.Initial,
                Final = previous.Final,
                PriorWide = previous.PriorWide,
                QuoteAnchor = previous.QuoteAnchor,
            };
    }

    /// <summary>Gives the cluster its own class and the state that follows from the cluster before it.</summary>
    /// <param name="resolved">The class of the cluster.</param>
    /// <param name="previous">The cluster before this one.</param>
    /// <param name="hasPrevious">Whether there is a cluster before this one.</param>
    /// <param name="joiner">Whether the cluster ends with a zero width joiner.</param>
    /// <returns>The resolved information.</returns>
    private BreakInfo Resolve(LineBreakClass resolved, in BreakInfo previous, bool hasPrevious, bool joiner) => this with
    {
        Class = resolved,
        Anchor = resolved == LineBreakClass.Space && hasPrevious ? previous.Anchor : resolved,
        Prior = hasPrevious ? previous.Class : LineBreakClass.Other,
        RegionalCount = resolved == LineBreakClass.RegionalIndicator ? (hasPrevious ? previous.RegionalCount : 0) + 1 : 0,
        AfterJoiner = joiner,
        PriorWide = hasPrevious && previous.Wide,
        QuoteAnchor = resolved == LineBreakClass.Space ? hasPrevious && previous.QuoteAnchor : IsOpeningQuote(resolved, previous, hasPrevious),
    };

    /// <summary>Gets whether a cluster is an initial quotation mark that stands at the start of the text or after the classes LB15a names.</summary>
    /// <param name="resolved">The class of the cluster.</param>
    /// <param name="previous">The cluster before this one.</param>
    /// <param name="hasPrevious">Whether there is a cluster before this one.</param>
    /// <returns>True when LB15a keeps the quotation mark together with what follows.</returns>
    private bool IsOpeningQuote(LineBreakClass resolved, in BreakInfo previous, bool hasPrevious) =>
        Initial && resolved == LineBreakClass.Quotation && (!hasPrevious || LineBreakRules.PrecedesOpeningQuote(previous.Class));
}
