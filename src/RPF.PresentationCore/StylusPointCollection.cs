// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Windows.Ink.Serialization;
using System.Windows.Media;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Stores stylus points that share one stylus point description.</summary>
public class StylusPointCollection : Collection<StylusPoint>
{
    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class with the default description.</summary>
    public StylusPointCollection()
        : this(new StylusPointDescription(), 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class from stylus points.</summary>
    /// <param name="stylusPoints">The points, all of which must share one description.</param>
    public StylusPointCollection(IEnumerable<StylusPoint> stylusPoints)
        : this(DescriptionOf(stylusPoints), 0)
    {
        foreach (var point in stylusPoints)
        {
            Add(point);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class from positions with the default description.</summary>
    /// <param name="points">The positions to store.</param>
    public StylusPointCollection(IEnumerable<Point> points)
        : this(new StylusPointDescription(), 0)
    {
        ArgumentNullException.ThrowIfNull(points);
        foreach (var point in points)
        {
            Add(new StylusPoint(point.X, point.Y));
        }
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class with the default description and capacity.</summary>
    /// <param name="initialCapacity">The initial capacity.</param>
    public StylusPointCollection(int initialCapacity)
        : this(new StylusPointDescription(), initialCapacity)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class for a description.</summary>
    /// <param name="stylusPointDescription">The description every point must follow.</param>
    public StylusPointCollection(StylusPointDescription stylusPointDescription)
        : this(stylusPointDescription, 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class for a description and capacity.</summary>
    /// <param name="stylusPointDescription">The description every point must follow.</param>
    /// <param name="initialCapacity">The initial capacity.</param>
    public StylusPointCollection(StylusPointDescription stylusPointDescription, int initialCapacity)
        : base(new List<StylusPoint>(initialCapacity))
    {
        ArgumentNullException.ThrowIfNull(stylusPointDescription);
        Description = stylusPointDescription;
    }

    /// <summary>Initializes a new instance of the <see cref="StylusPointCollection"/> class from raw packet data and a transform.</summary>
    /// <param name="stylusPointDescription">The description of the points.</param>
    /// <param name="rawPacketData">The values of all points, one group of values after the other.</param>
    /// <param name="tabletToViewMatrix">The transform that is applied to the positions.</param>
    internal StylusPointCollection(StylusPointDescription stylusPointDescription, int[] rawPacketData, Matrix tabletToViewMatrix)
        : this(stylusPointDescription, rawPacketData.Length / stylusPointDescription.GetInputArrayLengthPerPoint())
    {
        var lengthPerPoint = stylusPointDescription.GetInputArrayLengthPerPoint();
        var logicalPointCount = rawPacketData.Length / lengthPerPoint;
        var containsTruePressure = stylusPointDescription.ContainsTruePressure;
        var startIndex = containsTruePressure ? StylusPointDescription.RequiredCountOfProperties : StylusPointDescription.RequiredPressureIndex;
        for (int count = 0, offset = 0; count < logicalPointCount; count++, offset += lengthPerPoint)
        {
            var position = tabletToViewMatrix.Transform(new Point(rawPacketData[offset], rawPacketData[offset + 1]));
            var dataLength = lengthPerPoint - startIndex;
            var data = dataLength > 0 ? rawPacketData.AsSpan(offset + startIndex, dataLength).ToArray() : null;
            var newPoint = new StylusPoint(position.X, position.Y, StylusPoint.DefaultPressure, stylusPointDescription, data, false, false);
            if (containsTruePressure)
            {
                newPoint.SetPropertyValue(StylusPointProperties.NormalPressure, rawPacketData[offset + StylusPointDescription.RequiredPressureIndex]);
            }

            Items.Add(newPoint);
        }
    }

    /// <summary>Occurs when the collection changes.</summary>
    public event EventHandler Changed;

    /// <summary>Gets the description every point in this collection follows.</summary>
    public StylusPointDescription Description { get; }

    /// <summary>Converts the collection to an array of points.</summary>
    /// <param name="stylusPoints">The collection to convert.</param>
    /// <returns>The points, or null when the collection is null.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF declares this explicit operator without a named alternate.")]
    public static explicit operator Point[](StylusPointCollection stylusPoints)
    {
        if (stylusPoints is null)
        {
            return null;
        }

        var points = new Point[stylusPoints.Count];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new(stylusPoints[i].X, stylusPoints[i].Y);
        }

        return points;
    }

    /// <summary>Appends every point from another collection that follows a compatible description.</summary>
    /// <param name="stylusPoints">The points to append.</param>
    public void Add(StylusPointCollection stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        foreach (var point in stylusPoints)
        {
            Add(point);
        }
    }

    /// <summary>Creates a copy of this collection with the same description.</summary>
    /// <returns>The copy.</returns>
    public StylusPointCollection Clone()
    {
        StylusPointCollection clone = new(Description, Count);
        foreach (var point in this)
        {
            clone.Add(point);
        }

        return clone;
    }

    /// <summary>Creates a copy of this collection that follows a subset of its description.</summary>
    /// <param name="subsetToReformatTo">The subset description to convert to.</param>
    /// <returns>The reformatted collection.</returns>
    public StylusPointCollection Reformat(StylusPointDescription subsetToReformatTo)
    {
        ArgumentNullException.ThrowIfNull(subsetToReformatTo);
        if (!subsetToReformatTo.IsSubsetOf(Description))
        {
            throw new ArgumentException("The description to reformat to must be a subset of this collection's description.", nameof(subsetToReformatTo));
        }

        StylusPointCollection reformatted = new(subsetToReformatTo, Count);
        foreach (var point in this)
        {
            reformatted.Add(ReformatPoint(point, subsetToReformatTo));
        }

        return reformatted;
    }

    /// <summary>Converts the packet data of every point into one array.</summary>
    /// <returns>The packet values for each point in order.</returns>
    public int[] ToHiMetricArray()
    {
        var values = new List<int>();
        foreach (var point in this)
        {
            values.AddRange(point.GetPacketData());
        }

        return values.ToArray();
    }

    /// <summary>Converts the points into the arrays of values that the Ink Serialized Format writes, one array for each property.</summary>
    /// <param name="output">Receives the X values, the Y values, the pressure values and the values of the other properties, in HIMETRIC units for the positions.</param>
    /// <param name="shouldPersistPressure">Receives whether the pressure is written, which is when its metrics or any of its values are not the defaults.</param>
    internal void ToISFReadyArrays(out int[][] output, out bool shouldPersistPressure)
    {
        var lengthPerPoint = Description.GetOutputArrayLengthPerPoint();
        if (Description.ButtonCount > 0)
        {
            lengthPerPoint--;
        }

        output = new int[lengthPerPoint][];
        for (var index = 0; index < lengthPerPoint; index++)
        {
            output[index] = new int[Count];
        }

        var pressureInfo = Description.GetPropertyInfo(StylusPointPropertyIds.NormalPressure);
        shouldPersistPressure = !StylusPointPropertyInfo.AreCompatible(pressureInfo, StylusPointPropertyInfoDefaults.NormalPressure);
        for (var point = 0; point < Count; point++)
        {
            var stylusPoint = this[point];
            output[0][point] = (int)Math.Round(stylusPoint.X * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            output[1][point] = (int)Math.Round(stylusPoint.Y * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            output[StylusPointDescription.RequiredPressureIndex][point] = stylusPoint.GetPropertyValue(StylusPointProperties.NormalPressure);
            shouldPersistPressure |= !stylusPoint.HasDefaultPressure;
            CopyAdditionalData(stylusPoint, output, point, lengthPerPoint);
        }
    }

    /// <summary>Transforms the position of every point, keeping its pressure and additional data, and raises the change notification once.</summary>
    /// <param name="transform">The transform to apply to the positions.</param>
    internal void Transform(Matrix transform)
    {
        for (var index = 0; index < Items.Count; index++)
        {
            var point = Items[index];
            var moved = transform.Transform(new Point(point.X, point.Y));
            point.X = moved.X;
            point.Y = moved.Y;
            Items[index] = point;
        }

        OnChanged(EventArgs.Empty);
    }

    /// <summary>Inserts a point after validating its description.</summary>
    /// <param name="index">The insertion index.</param>
    /// <param name="item">The point to insert.</param>
    protected sealed override void InsertItem(int index, StylusPoint item)
    {
        ValidatePoint(item);
        base.InsertItem(index, item);
        OnChanged(EventArgs.Empty);
    }

    /// <summary>Replaces a point after validating its description.</summary>
    /// <param name="index">The index to replace.</param>
    /// <param name="item">The replacement point.</param>
    protected sealed override void SetItem(int index, StylusPoint item)
    {
        ValidatePoint(item);
        base.SetItem(index, item);
        OnChanged(EventArgs.Empty);
    }

    /// <summary>Removes a point and raises the change notification.</summary>
    /// <param name="index">The index to remove.</param>
    protected sealed override void RemoveItem(int index)
    {
        base.RemoveItem(index);
        OnChanged(EventArgs.Empty);
    }

    /// <summary>Removes every point and raises the change notification.</summary>
    protected sealed override void ClearItems()
    {
        base.ClearItems();
        OnChanged(EventArgs.Empty);
    }

    /// <summary>Raises the change notification.</summary>
    /// <param name="e">The change event data.</param>
    protected virtual void OnChanged(EventArgs e) => Changed?.Invoke(this, e);

    /// <summary>Copies the values of the properties after X, Y and pressure of a point into the arrays of values.</summary>
    /// <param name="stylusPoint">The point.</param>
    /// <param name="output">Receives the values.</param>
    /// <param name="point">The index of the point.</param>
    /// <param name="lengthPerPoint">The number of arrays.</param>
    private static void CopyAdditionalData(StylusPoint stylusPoint, int[][] output, int point, int lengthPerPoint)
    {
        if (lengthPerPoint <= StylusPointDescription.RequiredCountOfProperties)
        {
            return;
        }

        var additionalData = stylusPoint.GetAdditionalData();
        var countToCopy = lengthPerPoint - StylusPointDescription.RequiredCountOfProperties;
        for (var index = 0; index < countToCopy; index++)
        {
            output[index + StylusPointDescription.RequiredCountOfProperties][point] = additionalData[index];
        }
    }

    /// <summary>Takes the description of the first point, or the default when there are no points.</summary>
    /// <param name="stylusPoints">The source points.</param>
    /// <returns>The description to use.</returns>
    private static StylusPointDescription DescriptionOf(IEnumerable<StylusPoint> stylusPoints)
    {
        ArgumentNullException.ThrowIfNull(stylusPoints);
        using var enumerator = stylusPoints.GetEnumerator();
        return enumerator.MoveNext() ? enumerator.Current.Description : new StylusPointDescription();
    }

    /// <summary>Rebuilds a point with the properties of a subset description.</summary>
    /// <param name="point">The point to reformat.</param>
    /// <param name="subset">The subset description.</param>
    /// <returns>The reformatted point.</returns>
    private static StylusPoint ReformatPoint(StylusPoint point, StylusPointDescription subset)
    {
        var properties = subset.GetStylusPointProperties();
        var additional = new int[Math.Max(0, properties.Count - StylusPointDescription.RequiredCountOfProperties)];
        for (var index = StylusPointDescription.RequiredCountOfProperties; index < properties.Count; index++)
        {
            additional[index - StylusPointDescription.RequiredCountOfProperties] = point.GetPropertyValue(properties[index]);
        }

        return new(point.X, point.Y, point.PressureFactor, subset, additional.Length == 0 ? null : additional);
    }

    /// <summary>Rejects a point whose description differs from this collection's description.</summary>
    /// <param name="item">The point to validate.</param>
    private void ValidatePoint(StylusPoint item)
    {
        var description = item.Description;
        if (ReferenceEquals(description, Description) || (description.IsSubsetOf(Description) && Description.IsSubsetOf(description)))
        {
            return;
        }

        throw new ArgumentException("The stylus point description does not match this collection.", nameof(item));
    }
}

#nullable restore annotations
