// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// Total-fit line breaking after Knuth and Plass: it picks the set of breaks of a whole hard line that has the least total
/// demerits, rather than filling each line as far as it goes. Spaces stretch by half their width and do not shrink (the lines
/// the formatter produces are not compressed, so a line wider than the paragraph is overfull); the demerits are those of TeX
/// (line penalty 10, hyphen penalty 50, consecutive hyphens 3000).
/// </summary>
/// <param name="items">The material of the hard line.</param>
/// <param name="lineWidth">The width of every line but the first, in ideal units.</param>
/// <param name="firstLineWidth">The width of the first line, in ideal units.</param>
internal sealed class TotalFitBreaker(ParagraphItems items, int lineWidth, int firstLineWidth)
{
    /// <summary>Holds the stretch ratio.</summary>
    private const double StretchRatio = 0.5;

    /// <summary>Holds the line penalty.</summary>
    private const double LinePenalty = 10;

    /// <summary>Holds the hyphen penalty.</summary>
    private const double HyphenPenalty = 50;

    /// <summary>Holds the consecutive hyphen demerits.</summary>
    private const double ConsecutiveHyphenDemerits = 3000;

    /// <summary>Holds the badness scale.</summary>
    private const double BadnessScale = 100;

    /// <summary>Holds the maximum badness.</summary>
    private const double MaximumBadness = 10_000;

    /// <summary>Holds the overfull demerits.</summary>
    private const double OverfullDemerits = 1e8;

    /// <summary>Holds the cubed.</summary>
    private const double Cubed = 3;

    /// <summary>The nodes besides the break positions: the start of the paragraph and its end.</summary>
    private const int ExtraNodes = 2;

    /// <summary>Holds the best.</summary>
    private readonly double[] _best = new double[items.BreakPositions.Count + ExtraNodes];

    /// <summary>Holds the previous.</summary>
    private readonly int[] _previous = new int[items.BreakPositions.Count + ExtraNodes];

    /// <summary>Holds the positions.</summary>
    private readonly int[] _positions = CreatePositions(items);

    /// <summary>Holds the prefix.</summary>
    private readonly int[] _prefix = CreatePrefix(items, false);

    /// <summary>Holds the space prefix.</summary>
    private readonly int[] _spacePrefix = CreatePrefix(items, true);

    /// <summary>Finds the breaks of the least total demerits.</summary>
    /// <returns>The source offset at which each line but the last one ends.</returns>
    internal List<int> Solve()
    {
        List<int> result = [];
        if (items.Count == 0 || lineWidth == int.MaxValue || firstLineWidth == int.MaxValue)
        {
            return result;
        }

        for (var node = 1; node < _positions.Length; node++)
        {
            Relax(node);
        }

        for (var node = _previous[^1]; node > 0; node = _previous[node])
        {
            result.Add(items.GetOffset(_positions[node]));
        }

        result.Reverse();
        return result;
    }

    /// <summary>Lists the positions of the nodes: the start, every break position and the end of the hard line.</summary>
    /// <param name="source">The material of the hard line.</param>
    /// <returns>The cluster index of each node.</returns>
    private static int[] CreatePositions(ParagraphItems source)
    {
        var positions = new int[source.BreakPositions.Count + ExtraNodes];
        for (var index = 0; index < source.BreakPositions.Count; index++)
        {
            positions[index + 1] = source.BreakPositions[index];
        }

        positions[^1] = source.Count;
        return positions;
    }

    /// <summary>Sums the widths of the clusters from the start of the hard line.</summary>
    /// <param name="source">The material of the hard line.</param>
    /// <param name="spacesOnly">Whether only the widths of spaces are summed.</param>
    /// <returns>The sum before each cluster and after the last one.</returns>
    private static int[] CreatePrefix(ParagraphItems source, bool spacesOnly)
    {
        var prefix = new int[source.Count + 1];
        for (var cluster = 0; cluster < source.Count; cluster++)
        {
            prefix[cluster + 1] = prefix[cluster] + (!spacesOnly || source.IsSpace(cluster) ? source.GetWidth(cluster) : 0);
        }

        return prefix;
    }

    /// <summary>Gets the badness of a line from the ratio by which its glue is stretched.</summary>
    /// <param name="ratio">The adjustment ratio.</param>
    /// <returns>The badness, at most the maximum badness.</returns>
    private static double GetBadness(double ratio) => Math.Min(MaximumBadness, BadnessScale * Math.Pow(Math.Abs(ratio), Cubed));

    /// <summary>Gets the badness of a line from the room that is left on it.</summary>
    /// <param name="difference">The width that is left on the line (negative when the line is too wide).</param>
    /// <param name="glue">The width of the spaces of the line.</param>
    /// <param name="isLast">Whether the line is the last one of the hard line.</param>
    /// <param name="tooWide">Receives whether the line is wider than the paragraph.</param>
    /// <returns>The badness.</returns>
    private static double GetLineBadness(double difference, int glue, bool isLast, out bool tooWide)
    {
        tooWide = false;
        if (difference >= 0)
        {
            if (isLast || difference == 0)
            {
                return 0;
            }

            return glue > 0 ? GetBadness(difference / (glue * StretchRatio)) : MaximumBadness;
        }

        tooWide = true;
        return 0;
    }

    /// <summary>Finds the cheapest way to reach a node from the nodes before it.</summary>
    /// <param name="node">The index of the node.</param>
    private void Relax(int node)
    {
        var isLast = node == _positions.Length - 1;
        var hyphenWidth = isLast ? 0 : items.HyphenWidths[node - 1];
        var best = double.PositiveInfinity;
        var from = 0;
        for (var candidate = node - 1; candidate >= 0; candidate--)
        {
            var (demerits, tooWide) = GetDemerits(candidate, node, isLast, hyphenWidth);
            if (tooWide && double.IsFinite(best))
            {
                break;
            }

            var total = _best[candidate] + demerits;
            if (total < best || (tooWide && !double.IsFinite(best)))
            {
                best = total;
                from = candidate;
            }

            if (tooWide)
            {
                break;
            }
        }

        _best[node] = best;
        _previous[node] = from;
    }

    /// <summary>Gets the demerits of the line between two nodes.</summary>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="isLast">The isLast.</param>
    /// <param name="hyphenWidth">The hyphenWidth.</param>
    /// <returns>The result.</returns>
    private (double Demerits, bool TooWide) GetDemerits(int from, int to, bool isLast, int hyphenWidth)
    {
        var start = _positions[from];
        var contentEnd = _positions[to];
        while (contentEnd > start && items.IsSpace(contentEnd - 1))
        {
            contentEnd--;
        }

        double natural = _prefix[contentEnd] - _prefix[start] + hyphenWidth;
        var glue = _spacePrefix[contentEnd] - _spacePrefix[start];
        var difference = (from == 0 ? firstLineWidth : lineWidth) - natural;
        var penalty = LinePenalty + GetLineBadness(difference, glue, isLast, out var tooWide);
        var demerits = penalty * penalty;
        if (hyphenWidth > 0)
        {
            demerits += HyphenPenalty * HyphenPenalty;
            demerits += from > 0 && items.HyphenWidths[from - 1] > 0 ? ConsecutiveHyphenDemerits : 0;
        }

        return (tooWide ? OverfullDemerits + Math.Abs(difference) : demerits, tooWide);
    }
}
