// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedPageStructure.cs.
namespace System.Windows.Documents;

/// <summary>
/// What is known of one page of a fixed document: where its text lies in the flow order and the lines of its text. A page that was not read yet has one
/// virtual flow node and no lines.
/// </summary>
internal sealed class FixedPageStructure
{
    /// <summary>The lines of a page that has none.</summary>
    private static readonly FixedLineResult[] NoLines = [];

    /// <summary>The lines of the page, in reading order.</summary>
    private FixedLineResult[] _lineResults = NoLines;

    /// <summary>The flow node of each text run, by run index.</summary>
    private FlowNode[] _runNodes = [];

    /// <summary>Measures a text run in the coordinates of the page.</summary>
    private Func<int, Rect>? _runBounds;

    /// <summary>Initializes a new instance of the <see cref="FixedPageStructure"/> class for a page that was not read yet.</summary>
    /// <param name="pageIndex">The page index.</param>
    internal FixedPageStructure(int pageIndex)
    {
        PageIndex = pageIndex;
        FlowStart = new(FixedFlowMap.FlowOrderVirtualScopeId, FlowNodeType.Virtual, pageIndex);
        FlowEnd = FlowStart;
    }

    /// <summary>Gets the page index.</summary>
    internal int PageIndex { get; }

    /// <summary>Gets a value indicating whether the page was read, so that its flow nodes replace the virtual node.</summary>
    internal bool Loaded => FlowStart.Type != FlowNodeType.Virtual;

    /// <summary>Gets the first flow node of the page, or the virtual node of a page that was not read.</summary>
    internal FlowNode FlowStart { get; private set; }

    /// <summary>Gets the last flow node of the page, or the virtual node of a page that was not read.</summary>
    internal FlowNode FlowEnd { get; private set; }

    /// <summary>Gets the flow node of each text run of the page, by run index.</summary>
    internal FlowNode[] RunNodes => _runNodes;

    /// <summary>Gets the number of lines of text of the page.</summary>
    internal int LineCount => _lineResults.Length;

    /// <summary>Gets the nodes of the first line of the page.</summary>
    /// <value>The nodes; null when the page has no text.</value>
    internal FixedNode[]? FirstLine => _lineResults.Length > 0 ? _lineResults[0].Nodes : null;

    /// <summary>Gets the nodes of the last line of the page.</summary>
    /// <value>The nodes; null when the page has no text.</value>
    internal FixedNode[]? LastLine => _lineResults.Length > 0 ? _lineResults[^1].Nodes : null;

    /// <summary>Sets the flow nodes of the page after they were put in the flow order.</summary>
    /// <param name="flowStart">The first node.</param>
    /// <param name="flowEnd">The last node.</param>
    internal void SetFlowBoundary(FlowNode flowStart, FlowNode flowEnd)
    {
        FlowStart = flowStart;
        FlowEnd = flowEnd;
    }

    /// <summary>Sets the lines of the page and the flow nodes of its text runs.</summary>
    /// <param name="lineResults">The lines in reading order.</param>
    /// <param name="runNodes">The flow node of each text run.</param>
    internal void SetupLineResults(FixedLineResult[] lineResults, FlowNode[] runNodes)
    {
        _lineResults = lineResults;
        _runNodes = runNodes;
    }

    /// <summary>Sets how the text runs of the page are measured, so that the lines know their layout boxes.</summary>
    /// <param name="runBounds">Gives the bounds of a run by its index, in the coordinates of the page.</param>
    internal void SetRunBounds(Func<int, Rect> runBounds) => _runBounds = runBounds;

    /// <summary>Gets the bounds of a text run.</summary>
    /// <param name="index">The run index.</param>
    /// <returns>The bounds in the coordinates of the page; empty when the page cannot be measured.</returns>
    internal Rect GetRunBounds(int index) => _runBounds is { } measure ? measure(index) : Rect.Empty;

    /// <summary>Finds the line of the page that is nearest to a point.</summary>
    /// <param name="point">The point in the coordinates of the page.</param>
    /// <returns>The nodes of the line; null when the page has no text.</returns>
    internal FixedNode[]? FindSnapToLine(Point point)
    {
        var search = new SnapSearch();
        for (var index = 0; index < _lineResults.Length; index++)
        {
            if (search.Consider(_lineResults[index], point))
            {
                return _lineResults[index].Nodes;
            }
        }

        return search.Choose()?.Nodes;
    }

    /// <summary>Makes the page one virtual node again, so that it is read again.</summary>
    /// <param name="virtualNode">The virtual node that is in the flow order in place of the nodes of the page.</param>
    internal void Unload(FlowNode virtualNode)
    {
        FlowStart = virtualNode;
        FlowEnd = virtualNode;
        _lineResults = NoLines;
        _runNodes = [];
    }

    /// <summary>Gets the nodes of the line that lies some lines away from a line of the page.</summary>
    /// <param name="line">The index of the line to start from.</param>
    /// <param name="forward">Whether to go to the lines behind the line.</param>
    /// <param name="count">The number of lines to go; receives the number that the page has no line for.</param>
    /// <returns>The nodes of the line; null when the page has not enough lines, and then <paramref name="count"/> is positive.</returns>
    internal FixedNode[]? GetNextLine(int line, bool forward, ref int count)
    {
        if (forward)
        {
            while (line < _lineResults.Length - 1 && count > 0)
            {
                line++;
                count--;
            }
        }
        else
        {
            while (line > 0 && count > 0)
            {
                line--;
                count--;
            }
        }

        if (count <= 0)
        {
            line = Math.Max(0, Math.Min(line, _lineResults.Length - 1));
            return _lineResults[line].Nodes;
        }

        return null;
    }

    /// <summary>The search for the line that is nearest to a point, which looks at the lines one by one.</summary>
    private struct SnapSearch
    {
        /// <summary>The weight of the vertical distance against the horizontal distance when snapping a point to a line.</summary>
        private const double ManhattanVerticalWeight = 5;

        /// <summary>The line with the least vertical distance, then horizontal distance.</summary>
        private FixedLineResult? _closestLine;

        /// <summary>The line with the least weighted distance among the lines that the point is vertically within.</summary>
        private FixedLineResult? _closestManhattan;

        /// <summary>The least vertical distance so far.</summary>
        private double _minVertical;

        /// <summary>The horizontal distance of the nearest line.</summary>
        private double _minHorizontal;

        /// <summary>The least weighted distance so far.</summary>
        private double _minManhattan;

        /// <summary>Initializes a new instance of the <see cref="SnapSearch"/> struct that has seen no line.</summary>
        public SnapSearch()
        {
            _minVertical = double.MaxValue;
            _minHorizontal = double.MaxValue;
            _minManhattan = double.MaxValue;
        }

        /// <summary>Looks at a line.</summary>
        /// <param name="line">The line.</param>
        /// <param name="point">The point in the coordinates of the page.</param>
        /// <returns>True when the point is in the box of the line, which then is the answer.</returns>
        internal bool Consider(FixedLineResult line, Point point)
        {
            var box = line.LayoutBox;
            var vertical = Math.Max(0, point.Y > box.Y ? point.Y - box.Bottom : box.Y - point.Y);
            var horizontal = Math.Max(0, point.X > box.X ? point.X - box.Right : box.X - point.X);
            if (vertical <= 0 && horizontal <= 0)
            {
                return true;
            }

            if (vertical < _minVertical || (vertical <= _minVertical && horizontal < _minHorizontal))
            {
                _minVertical = vertical;
                _minHorizontal = horizontal;
                _closestLine = line;
            }

            var manhattan = (ManhattanVerticalWeight * vertical) + horizontal;
            if (manhattan < _minManhattan && vertical < box.Height)
            {
                _minManhattan = manhattan;
                _closestManhattan = line;
            }

            return false;
        }

        /// <summary>Chooses between the line nearest by distance and the line nearest by weighted distance.</summary>
        /// <returns>The weighted-distance line when it lies fully to one side of the nearest line, otherwise the nearest line; null when there were no lines.</returns>
        internal readonly FixedLineResult? Choose()
        {
            if (_closestLine is null || _closestManhattan is null)
            {
                return _closestLine;
            }

            var near = _closestLine.LayoutBox;
            var weighted = _closestManhattan.LayoutBox;
            return weighted.Left > near.Right || near.Left > weighted.Right ? _closestManhattan : _closestLine;
        }
    }
}
