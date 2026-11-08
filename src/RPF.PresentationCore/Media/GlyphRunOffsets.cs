// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;

namespace System.Windows.Media;

/// <summary>Stores glyph offsets using independent thousandths-of-an-em coordinate lists.</summary>
internal sealed class GlyphRunOffsets : IList<Point>
{
    /// <summary>The fixed-size collection diagnostic.</summary>
    private const string FixedSizeMessage = "This collection is fixed size.";

    /// <summary>The horizontal coordinates.</summary>
    private readonly GlyphRunAdvanceWidths _x;

    /// <summary>The vertical coordinates.</summary>
    private readonly GlyphRunAdvanceWidths _y;

    /// <summary>Initializes a new instance of the <see cref="GlyphRunOffsets"/> class.</summary>
    /// <param name="renderingSize">The rendering em size.</param>
    /// <param name="values">The source offsets.</param>
    internal GlyphRunOffsets(double renderingSize, IList<Point> values)
    {
        var count = values.Count;
        var x = new double[count];
        var y = new double[count];
        _x = new(renderingSize, x);
        _y = new(renderingSize, y);
        for (var i = 0; i < Count; i++)
        {
            _x[i] = values[i].X;
            _y[i] = values[i].Y;
        }
    }

    /// <inheritdoc/>
    public int Count => _x.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public Point this[int index]
    {
        get => new(_x[index], _y[index]);
        set
        {
            _x[index] = value.X;
            _y[index] = value.Y;
        }
    }

    /// <inheritdoc/>
    public int IndexOf(Point item)
    {
        for (var i = 0; i < Count; i++)
        {
            if (this[i] == item)
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc/>
    public bool Contains(Point item) => IndexOf(item) >= 0;

    /// <inheritdoc/>
    public void Clear()
    {
        _x.Clear();
        _y.Clear();
    }

    /// <inheritdoc/>
    public void CopyTo(Point[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        if (arrayIndex >= array.Length)
        {
            throw new ArgumentException("'arrayIndex' parameter value is equal to or greater than the length of the 'array' parameter value.", nameof(arrayIndex));
        }

        if (array.Length - arrayIndex < Count)
        {
            throw new ArgumentException("The number of elements in this collection is greater than the available space from 'arrayIndex' to the end of destination 'array'.");
        }

        for (var i = 0; i < Count; i++)
        {
            array[arrayIndex + i] = this[i];
        }
    }

    /// <inheritdoc/>
    public IEnumerator<Point> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return this[i];
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    public void Add(Point item) => throw new NotSupportedException(FixedSizeMessage);

    /// <inheritdoc/>
    public void Insert(int index, Point item) => throw new NotSupportedException(FixedSizeMessage);

    /// <inheritdoc/>
    public bool Remove(Point item) => throw new NotSupportedException(FixedSizeMessage);

    /// <inheritdoc/>
    public void RemoveAt(int index) => throw new NotSupportedException(FixedSizeMessage);
}
