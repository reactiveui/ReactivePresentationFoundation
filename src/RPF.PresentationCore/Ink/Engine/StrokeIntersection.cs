// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeIntersection.cs.
using MS.Internal.Ink;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Holds where an eraser or a lasso meets a stroke: the part that was hit and, inside it, the part that lies inside a lasso.</summary>
internal struct StrokeIntersection : IEquatable<StrokeIntersection>
{
    /// <summary>Initializes a new instance of the <see cref="StrokeIntersection"/> struct.</summary>
    /// <param name="hitBegin">The index where the hit range begins.</param>
    /// <param name="innerBegin">The index where the range inside the lasso begins.</param>
    /// <param name="innerEnd">The index where the range inside the lasso ends.</param>
    /// <param name="hitEnd">The index where the hit range ends.</param>
    internal StrokeIntersection(double hitBegin, double innerBegin, double innerEnd, double hitEnd)
    {
        HitSegment = new(hitBegin, hitEnd);
        InSegment = new(innerBegin, innerEnd);
    }

    /// <summary>Gets the index that lies before the first point of a stroke.</summary>
    internal static double BeforeFirst => StrokeFIndices.BeforeFirst;

    /// <summary>Gets the index that lies after the last point of a stroke.</summary>
    internal static double AfterLast => StrokeFIndices.AfterLast;

    /// <summary>Gets the intersection that covers the whole stroke.</summary>
    internal static StrokeIntersection Full => new(BeforeFirst, BeforeFirst, AfterLast, AfterLast);

    /// <summary>Gets the intersection that covers nothing.</summary>
    internal static StrokeIntersection Empty => new(AfterLast, AfterLast, BeforeFirst, BeforeFirst);

    /// <summary>Gets the range that was hit.</summary>
    internal StrokeFIndices HitSegment { get; private set; }

    /// <summary>Gets the range that lies inside the lasso.</summary>
    internal StrokeFIndices InSegment { get; private set; }

    /// <summary>Gets or sets the index where the hit range begins.</summary>
    internal double HitBegin
    {
        get => HitSegment.BeginFIndex;
        set => HitSegment = new(value, HitSegment.EndFIndex);
    }

    /// <summary>Gets or sets the index where the hit range ends.</summary>
    internal double HitEnd
    {
        get => HitSegment.EndFIndex;
        set => HitSegment = new(HitSegment.BeginFIndex, value);
    }

    /// <summary>Gets or sets the index where the range inside the lasso begins.</summary>
    internal double InBegin
    {
        get => InSegment.BeginFIndex;
        set => InSegment = new(value, InSegment.EndFIndex);
    }

    /// <summary>Gets or sets the index where the range inside the lasso ends.</summary>
    internal double InEnd
    {
        get => InSegment.EndFIndex;
        set => InSegment = new(InSegment.BeginFIndex, value);
    }

    /// <summary>Gets a value indicating whether the intersection covers nothing.</summary>
    internal readonly bool IsEmpty => HitSegment.IsEmpty;

    /// <summary>Determines whether another intersection has close ranges.</summary>
    /// <param name="other">The other intersection.</param>
    /// <returns>Whether both ranges are close.</returns>
    public readonly bool Equals(StrokeIntersection other) => HitSegment.Equals(other.HitSegment) && InSegment.Equals(other.InSegment);

    /// <summary>Determines whether an object is an intersection with close ranges.</summary>
    /// <param name="obj">The object.</param>
    /// <returns>Whether the object is an equal intersection.</returns>
    public override readonly bool Equals(object obj) => obj is StrokeIntersection other && Equals(other);

    /// <summary>Gets the hash code, which is the same for every intersection, because its ranges are equal when their indices are only close.</summary>
    /// <returns>The hash code.</returns>
    public override readonly int GetHashCode() => 0;

    /// <summary>Gets the text of the intersection.</summary>
    /// <returns>The text.</returns>
    public override readonly string ToString()
    {
        var hitBegin = StrokeFIndices.GetStringRepresentation(HitSegment.BeginFIndex);
        var innerBegin = StrokeFIndices.GetStringRepresentation(InSegment.BeginFIndex);
        var innerEnd = StrokeFIndices.GetStringRepresentation(InSegment.EndFIndex);
        var hitEnd = StrokeFIndices.GetStringRepresentation(HitSegment.EndFIndex);
        return $"{{{hitBegin},{innerBegin},{innerEnd},{hitEnd}}}";
    }

    /// <summary>Gets the ranges inside the lasso of intersections, with the ranges that touch or overlap merged.</summary>
    /// <param name="intersections">The intersections, sorted, of which there is at least one.</param>
    /// <returns>The ranges.</returns>
    internal static StrokeFIndices[] GetInSegments(StrokeIntersection[] intersections)
    {
        var innerRanges = new List<StrokeFIndices>(intersections.Length);
        for (var j = 0; j < intersections.Length; j++)
        {
            AddMerged(innerRanges, intersections[j].InSegment);
        }

        return [.. innerRanges];
    }

    /// <summary>Gets the ranges that were hit of intersections, with the ranges that touch or overlap merged.</summary>
    /// <param name="intersections">The intersections, sorted, of which there is at least one.</param>
    /// <returns>The ranges.</returns>
    internal static StrokeFIndices[] GetHitSegments(StrokeIntersection[] intersections)
    {
        var hitRanges = new List<StrokeFIndices>(intersections.Length);
        for (var j = 0; j < intersections.Length; j++)
        {
            AddMerged(hitRanges, intersections[j].HitSegment);
        }

        return [.. hitRanges];
    }

    /// <summary>Adds a range to a list, merging it with the last range when they touch or overlap, and ignoring an empty range.</summary>
    /// <param name="list">The list of ranges.</param>
    /// <param name="segment">The range to add.</param>
    private static void AddMerged(List<StrokeFIndices> list, StrokeFIndices segment)
    {
        if (segment.IsEmpty)
        {
            return;
        }

        if (list.Count > 0 && list[^1].EndFIndex >= segment.BeginFIndex)
        {
            var previous = list[^1];
            previous.EndFIndex = segment.EndFIndex;
            list[^1] = previous;
            return;
        }

        list.Add(segment);
    }
}

#nullable restore annotations
