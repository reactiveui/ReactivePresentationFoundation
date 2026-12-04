// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/Lasso.cs.
using System.Windows;
using System.Windows.Ink;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Finds where the lasso crosses a stroke, to cut the stroke at fractional indices.</summary>
internal partial class Lasso
{
    /// <summary>Finds which parts of a stroke lie inside the lasso, and which parts the outline of the lasso crosses.</summary>
    /// <param name="iterator">The nodes of the stroke.</param>
    /// <returns>The intersections in the order of the stroke: none when the stroke lies outside the lasso, one that covers everything when it lies inside.</returns>
    internal StrokeIntersection[] HitTest(StrokeNodeIterator iterator)
    {
        // It takes at least three points to enclose an area.
        if (_points.Count < MinimumPointCount)
        {
            return [];
        }

        var lastNodePosition = default(Point);
        var currentStrokeSegmentBounds = Rect.Empty;
        var currentCrossing = LassoCrossing.EmptyCrossing;
        var crossingList = new List<LassoCrossing>();
        for (var i = 0; i < iterator.Count; i++)
        {
            var strokeNode = iterator[i];
            var nodeBounds = strokeNode.GetBounds();
            currentStrokeSegmentBounds.Union(nodeBounds);

            // A segment of the stroke that lies outside the bounds of the lasso cannot cross it.
            if (currentStrokeSegmentBounds.IntersectsWith(_bounds))
            {
                AddCrossings(strokeNode, currentStrokeSegmentBounds, ref currentCrossing, crossingList);
            }

            currentStrokeSegmentBounds = nodeBounds;
            lastNodePosition = strokeNode.Position;
        }

        if (!currentCrossing.IsEmpty)
        {
            crossingList.Add(currentCrossing);
        }

        if (crossingList.Count == 0)
        {
            // The stroke lies completely inside the lasso, or completely outside.
            return Contains(lastNodePosition) ? [StrokeIntersection.Full] : [];
        }

        crossingList = SortAndMerge(crossingList);
        var strokeIntersectionList = new List<StrokeIntersection>();
        ProduceHitTestResults(crossingList, strokeIntersectionList);
        return [.. strokeIntersectionList];
    }

    /// <summary>Sorts crossings by where they begin and merges the ones that overlap.</summary>
    /// <param name="crossingList">The crossings.</param>
    /// <returns>The merged crossings.</returns>
    private static List<LassoCrossing> SortAndMerge(List<LassoCrossing> crossingList)
    {
        crossingList.Sort();
        var mergedList = new List<LassoCrossing>();
        var mergedCrossing = LassoCrossing.EmptyCrossing;
        for (var i = 0; i < crossingList.Count; i++)
        {
            var crossing = crossingList[i];
            if (mergedCrossing.TryMerge(crossing, out var merged))
            {
                mergedCrossing = merged;
                continue;
            }

            mergedList.Add(mergedCrossing);
            mergedCrossing = crossing;
        }

        if (!mergedCrossing.IsEmpty)
        {
            mergedList.Add(mergedCrossing);
        }

        return mergedList;
    }

    /// <summary>Adds an intersection to a list, or joins it with the last intersection.</summary>
    /// <param name="strokeIntersections">The list.</param>
    /// <param name="si">The intersection.</param>
    /// <param name="mergeWithPrevious">Whether the intersection continues the last one in the list.</param>
    private static void AddIntersection(List<StrokeIntersection> strokeIntersections, StrokeIntersection si, bool mergeWithPrevious)
    {
        if (!mergeWithPrevious)
        {
            strokeIntersections.Add(si);
            return;
        }

        var previousIntersection = strokeIntersections[^1];

        // For example: previous = [BeforeFirst, AfterLast, BeforeFirst, 0.0027], current = [BeforeFirst, 0.0027, 0.049, 0.063].
        if (previousIntersection.InSegment.IsEmpty)
        {
            previousIntersection.InBegin = si.InBegin;
        }

        previousIntersection.InEnd = si.InEnd;
        previousIntersection.HitEnd = si.HitEnd;
        strokeIntersections[^1] = previousIntersection;
    }

    /// <summary>Finds the end of the intersection that begins at the end of a crossing, and where the stroke lies inside the lasso around it.</summary>
    /// <param name="range">The range of the crossing that follows the intersection.</param>
    /// <param name="startNode">The node where the crossing begins.</param>
    /// <param name="endNode">The node where the crossing ends.</param>
    /// <param name="si">The intersection, with its begin set.</param>
    /// <param name="canMerge">Receives whether the intersection can be merged with the previous one.</param>
    /// <returns>Whether the stroke lies inside the lasso at the end of the intersection.</returns>
    private bool CompleteIntersection(StrokeFIndices range, in StrokeNode startNode, in StrokeNode endNode, ref StrokeIntersection si, out bool canMerge)
    {
        canMerge = true;
        si.InEnd = range.BeginFIndex;

        // The first crossing begins before the first point, for example (BeforeFirst, 0.67), so the first inside range is empty.
        if (DoubleUtil.AreClose(si.InEnd, StrokeFIndices.BeforeFirst))
        {
            si.InBegin = StrokeFIndices.AfterLast;
        }

        si.HitEnd = range.EndFIndex;
        var withinLasso = SegmentWithinLasso(startNode, si.InEnd);

        // When the crossing starts and ends outside the lasso, it only hits the stroke, and the inside range is empty.
        if (!withinLasso && !SegmentWithinLasso(endNode, si.HitEnd))
        {
            withinLasso = true;
            si.HitBegin = range.BeginFIndex;
            si.InBegin = StrokeFIndices.AfterLast;
            si.InEnd = StrokeFIndices.BeforeFirst;
            canMerge = false;
        }

        return withinLasso;
    }

    /// <summary>Finds the crossings of the outline of the lasso with a segment of the stroke, and merges them into the current crossing or the list.</summary>
    /// <param name="strokeNode">The node that ends the segment.</param>
    /// <param name="segmentBounds">The bounds of the segment.</param>
    /// <param name="currentCrossing">The crossing that is being built, which is replaced by a crossing that does not merge with it.</param>
    /// <param name="crossingList">The list that receives finished crossings.</param>
    private void AddCrossings(in StrokeNode strokeNode, Rect segmentBounds, ref LassoCrossing currentCrossing, List<LassoCrossing> crossingList)
    {
        var lastPoint = _points[^1];
        for (var i = 0; i < _points.Count; i++)
        {
            var point = _points[i];
            var lassoSegmentBounds = new Rect(lastPoint, point);
            if (!segmentBounds.IntersectsWith(lassoSegmentBounds))
            {
                lastPoint = point;
                continue;
            }

            // The segment of the lasso is near the segment of the stroke, so find out precisely where they cross.
            var strokeFIndices = strokeNode.CutTest(lastPoint, point);
            lastPoint = point;
            if (strokeFIndices.IsEmpty)
            {
                continue;
            }

            var potentialNewCrossing = new LassoCrossing(strokeFIndices, strokeNode, strokeNode);
            if (currentCrossing.TryMerge(potentialNewCrossing, out var merged))
            {
                currentCrossing = merged;
                continue;
            }

            crossingList.Add(currentCrossing);
            currentCrossing = potentialNewCrossing;
        }
    }

    /// <summary>Determines whether the stroke lies inside the lasso at a fractional index.</summary>
    /// <param name="strokeNode">The node that ends the segment of the index.</param>
    /// <param name="position">The index.</param>
    /// <returns>Whether the point of the stroke at the index is inside the lasso.</returns>
    private bool SegmentWithinLasso(in StrokeNode strokeNode, double position)
    {
        if (DoubleUtil.AreClose(position, StrokeFIndices.BeforeFirst))
        {
            return Contains(strokeNode.GetPointAt(0));
        }

        return DoubleUtil.AreClose(position, StrokeFIndices.AfterLast) ? Contains(strokeNode.Position) : Contains(strokeNode.GetPointAt(position));
    }

    /// <summary>Turns the sorted crossings into the intersections of the stroke: the ranges that were hit and the ranges inside the lasso.</summary>
    /// <param name="crossingList">The sorted crossings.</param>
    /// <param name="strokeIntersections">The list that receives the intersections.</param>
    private void ProduceHitTestResults(List<LassoCrossing> crossingList, List<StrokeIntersection> strokeIntersections)
    {
        var previousSegmentInsideLasso = false;
        for (var x = 0; x <= crossingList.Count; x++)
        {
            var canMerge = true;
            var si = default(StrokeIntersection);
            var currentSegmentWithinLasso = BeginIntersection(crossingList, x, ref si);
            if (x == crossingList.Count)
            {
                // A last crossing such as (1.2, AfterLast) leaves an empty last inside range.
                si.InEnd = DoubleUtil.AreClose(si.InBegin, StrokeFIndices.AfterLast) ? StrokeFIndices.BeforeFirst : StrokeFIndices.AfterLast;
                si.HitEnd = StrokeFIndices.AfterLast;
            }
            else
            {
                var crossing = crossingList[x];
                currentSegmentWithinLasso = CompleteIntersection(crossing.FIndices, crossing.StartNode, crossing.EndNode, ref si, out canMerge);
            }

            if (currentSegmentWithinLasso)
            {
                AddIntersection(strokeIntersections, si, x > 0 && previousSegmentInsideLasso && canMerge);
                if (DoubleUtil.AreClose(si.HitEnd, StrokeFIndices.AfterLast))
                {
                    // The intersections reach the end of the stroke already.
                    return;
                }
            }

            previousSegmentInsideLasso = currentSegmentWithinLasso;
        }
    }

    /// <summary>Sets the begin of the intersection that follows the crossing before an index.</summary>
    /// <param name="crossingList">The sorted crossings.</param>
    /// <param name="x">The index of the intersection, which is the index of the crossing that ends it.</param>
    /// <param name="si">The intersection, whose begin is set.</param>
    /// <returns>Whether the stroke lies inside the lasso at the begin, which is false for the first intersection.</returns>
    private bool BeginIntersection(List<LassoCrossing> crossingList, int x, ref StrokeIntersection si)
    {
        if (x == 0)
        {
            si.HitBegin = StrokeFIndices.BeforeFirst;
            si.InBegin = StrokeFIndices.BeforeFirst;
            return false;
        }

        var previous = crossingList[x - 1];
        si.InBegin = previous.FIndices.EndFIndex;
        si.HitBegin = previous.FIndices.BeginFIndex;
        return SegmentWithinLasso(previous.EndNode, si.InBegin);
    }

    /// <summary>Holds a range of a stroke where the outline of the lasso crosses it, with the nodes where the range begins and ends.</summary>
    private readonly struct LassoCrossing : IComparable<LassoCrossing>
    {
        /// <summary>Initializes a new instance of the <see cref="LassoCrossing"/> struct.</summary>
        /// <param name="range">The range of the crossing.</param>
        /// <param name="startNode">The node that ends the segment where the crossing begins.</param>
        /// <param name="endNode">The node that ends the segment where the crossing ends.</param>
        internal LassoCrossing(StrokeFIndices range, in StrokeNode startNode, in StrokeNode endNode)
        {
            FIndices = range;
            StartNode = startNode;
            EndNode = endNode;
        }

        /// <summary>Gets a crossing that holds nothing.</summary>
        internal static LassoCrossing EmptyCrossing => new(StrokeFIndices.Empty, default, default);

        /// <summary>Gets the range of the crossing.</summary>
        internal StrokeFIndices FIndices { get; }

        /// <summary>Gets the node that ends the segment where the crossing begins.</summary>
        internal StrokeNode StartNode { get; }

        /// <summary>Gets the node that ends the segment where the crossing ends.</summary>
        internal StrokeNode EndNode { get; }

        /// <summary>Gets a value indicating whether the crossing holds nothing.</summary>
        internal bool IsEmpty => FIndices.IsEmpty;

        /// <summary>Compares the begin of this crossing with the begin of another, where an empty crossing comes first.</summary>
        /// <param name="other">The other crossing.</param>
        /// <returns>Zero when they begin at the same index, a positive number when this crossing begins later.</returns>
        public int CompareTo(LassoCrossing other)
        {
            if (other.IsEmpty && IsEmpty)
            {
                return 0;
            }

            if (other.IsEmpty)
            {
                return 1;
            }

            return IsEmpty ? -1 : FIndices.CompareTo(other.FIndices);
        }

        /// <summary>Merges another crossing into this one when they overlap or touch, or takes it over when this one is empty.</summary>
        /// <param name="crossing">The other crossing.</param>
        /// <param name="merged">Receives the merged crossing when the crossings were merged.</param>
        /// <returns>Whether the crossing was merged.</returns>
        internal bool TryMerge(in LassoCrossing crossing, out LassoCrossing merged)
        {
            merged = this;
            if (crossing.IsEmpty)
            {
                return false;
            }

            if (FIndices.IsEmpty)
            {
                merged = crossing;
                return true;
            }

            if (!DoubleUtil.GreaterThanOrClose(crossing.FIndices.EndFIndex, FIndices.BeginFIndex)
                || !DoubleUtil.GreaterThanOrClose(FIndices.EndFIndex, crossing.FIndices.BeginFIndex))
            {
                return false;
            }

            var range = FIndices;
            var startNode = StartNode;
            var endNode = EndNode;
            if (DoubleUtil.LessThan(crossing.FIndices.BeginFIndex, range.BeginFIndex))
            {
                range.BeginFIndex = crossing.FIndices.BeginFIndex;
                startNode = crossing.StartNode;
            }

            if (DoubleUtil.GreaterThan(crossing.FIndices.EndFIndex, range.EndFIndex))
            {
                range.EndFIndex = crossing.FIndices.EndFIndex;
                endNode = crossing.EndNode;
            }

            merged = new(range, startNode, endNode);
            return true;
        }
    }
}

#nullable restore annotations
