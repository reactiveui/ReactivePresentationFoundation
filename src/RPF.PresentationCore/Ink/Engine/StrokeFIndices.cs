// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeFIndices.cs.
using System.Globalization;

namespace MS.Internal.Ink;

#nullable disable annotations

/// <summary>Holds a range of fractional indices on the spine of a stroke, where the whole numbers are the indices of the stylus points.</summary>
internal struct StrokeFIndices : IEquatable<StrokeFIndices>
{
    /// <summary>The index that lies before the first point of a stroke.</summary>
    internal const double BeforeFirst = double.MinValue;

    /// <summary>The index that lies after the last point of a stroke.</summary>
    internal const double AfterLast = double.MaxValue;

    /// <summary>The text that stands for the index before the first point.</summary>
    private const string BeforeFirstText = "BeforeFirst";

    /// <summary>The text that stands for the index after the last point.</summary>
    private const string AfterLastText = "AfterLast";

    /// <summary>Initializes a new instance of the <see cref="StrokeFIndices"/> struct.</summary>
    /// <param name="beginFIndex">The index where the range begins.</param>
    /// <param name="endFIndex">The index where the range ends.</param>
    internal StrokeFIndices(double beginFIndex, double endFIndex)
    {
        BeginFIndex = beginFIndex;
        EndFIndex = endFIndex;
    }

    /// <summary>Gets the range that holds nothing.</summary>
    internal static StrokeFIndices Empty => new(AfterLast, BeforeFirst);

    /// <summary>Gets the range that holds the whole stroke.</summary>
    internal static StrokeFIndices Full => new(BeforeFirst, AfterLast);

    /// <summary>Gets or sets the index where the range begins.</summary>
    internal double BeginFIndex { get; set; }

    /// <summary>Gets or sets the index where the range ends.</summary>
    internal double EndFIndex { get; set; }

    /// <summary>Gets a value indicating whether the range holds nothing.</summary>
    internal readonly bool IsEmpty => DoubleUtil.GreaterThanOrClose(BeginFIndex, EndFIndex);

    /// <summary>Gets a value indicating whether the range holds the whole stroke.</summary>
    internal readonly bool IsFull => DoubleUtil.AreClose(BeginFIndex, BeforeFirst) && DoubleUtil.AreClose(EndFIndex, AfterLast);

    /// <summary>Determines whether another range has indices that are close.</summary>
    /// <param name="other">The other range.</param>
    /// <returns>Whether both indices of the ranges are close.</returns>
    public readonly bool Equals(StrokeFIndices other) =>
        DoubleUtil.AreClose(BeginFIndex, other.BeginFIndex) && DoubleUtil.AreClose(EndFIndex, other.EndFIndex);

    /// <summary>Determines whether an object is a range with indices that are close.</summary>
    /// <param name="obj">The object.</param>
    /// <returns>Whether the object is an equal range.</returns>
    public override readonly bool Equals(object obj) => obj is StrokeFIndices other && Equals(other);

    /// <summary>Gets the hash code, which is the same for every range, because ranges are equal when their indices are only close.</summary>
    /// <returns>The hash code.</returns>
    public override readonly int GetHashCode() => 0;

    /// <summary>Gets the text of the range.</summary>
    /// <returns>The text.</returns>
    public override readonly string ToString() => $"{{{GetStringRepresentation(BeginFIndex)},{GetStringRepresentation(EndFIndex)}}}";

    /// <summary>Gets the text of an index, with names for the indices before the first and after the last point.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The text.</returns>
    internal static string GetStringRepresentation(double index)
    {
        if (DoubleUtil.AreClose(index, BeforeFirst))
        {
            return BeforeFirstText;
        }

        return DoubleUtil.AreClose(index, AfterLast) ? AfterLastText : index.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Compares the begin of this range with the begin of another range.</summary>
    /// <param name="other">The other range.</param>
    /// <returns>Zero when the begins are close, one when this begin is greater, minus one otherwise.</returns>
    internal readonly int CompareTo(StrokeFIndices other)
    {
        if (DoubleUtil.AreClose(BeginFIndex, other.BeginFIndex))
        {
            return 0;
        }

        return DoubleUtil.GreaterThan(BeginFIndex, other.BeginFIndex) ? 1 : -1;
    }
}

#nullable restore annotations
