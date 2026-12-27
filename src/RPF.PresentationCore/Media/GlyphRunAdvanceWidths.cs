// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Stores fixed-size glyph advances using WPF's thousandths-of-an-em precision.</summary>
internal sealed class GlyphRunAdvanceWidths : IList<double>
{
    /// <summary>The largest rendering size using the compact representation.</summary>
    private const double CompactSizeLimit = 48;

    /// <summary>The number of compact units per em.</summary>
    private const double UnitsPerEm = 1000.0;

    /// <summary>The fixed-size collection diagnostic.</summary>
    private const string FixedSizeMessage = "This collection is fixed size.";

    /// <summary>The size of one em.</summary>
    private readonly double _renderingSize;

    /// <summary>The compact representation, when all values can be represented.</summary>
    private short[]? _scaled;

    /// <summary>The fallback representation.</summary>
    private double[]? _values;

    /// <summary>Initializes a new instance of the <see cref="GlyphRunAdvanceWidths"/> class.</summary>
    /// <param name="renderingSize">The rendering em size.</param>
    /// <param name="values">The source advances.</param>
    internal GlyphRunAdvanceWidths(double renderingSize, IList<double> values)
    {
        _renderingSize = renderingSize;
        if (renderingSize > CompactSizeLimit)
        {
            _values = new double[values.Count];
        }
        else
        {
            _scaled = new short[values.Count];
        }

        for (var i = 0; i < Count; i++)
        {
            this[i] = values[i];
        }
    }

    /// <inheritdoc/>
    public int Count => _scaled?.Length ?? _values!.Length;

    /// <inheritdoc/>
    public bool IsReadOnly => false;

    /// <inheritdoc/>
    public double this[int index]
    {
        get => _scaled is null ? _values![index] : ToReal(_scaled[index]);
        set => SetValue(index, value);
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1473", Justification = "WPF uses exact floating-point equality for this collection.")]
    public int IndexOf(double item)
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
    public bool Contains(double item) => IndexOf(item) >= 0;

    /// <inheritdoc/>
    public void Clear()
    {
        if (_scaled is not null)
        {
            Array.Clear(_scaled);
        }
        else
        {
            Array.Clear(_values!);
        }
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "RCS1268", Justification = "WPF evaluates the subtraction in this order, including integer overflow behavior.")]
    [SuppressMessage("Style", "SST2447", Justification = "WPF evaluates the subtraction in this order, including integer overflow behavior.")]
    public void CopyTo(double[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        if (arrayIndex >= array.Length)
        {
            throw new ArgumentException("'arrayIndex' parameter value is equal to or greater than the length of the 'array' parameter value.", nameof(arrayIndex));
        }

        if (array.Length - Count - arrayIndex < 0)
        {
            throw new ArgumentException("The number of elements in this collection is greater than the available space from 'arrayIndex' to the end of destination 'array'.");
        }

        for (var i = 0; i < Count; i++)
        {
            array[arrayIndex + i] = this[i];
        }
    }

    /// <inheritdoc/>
    public IEnumerator<double> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return this[i];
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    public void Add(double item) => throw new NotSupportedException(FixedSizeMessage);

    /// <inheritdoc/>
    public void Insert(int index, double item) => throw new NotSupportedException(FixedSizeMessage);

    /// <inheritdoc/>
    public bool Remove(double item) => throw new NotSupportedException(FixedSizeMessage);

    /// <inheritdoc/>
    public void RemoveAt(int index) => throw new NotSupportedException(FixedSizeMessage);

    /// <summary>Applies the compact glyph precision to a formatter-owned buffer before publication.</summary>
    /// <param name="size">The rendering em size.</param>
    /// <param name="advances">The glyph advances, separate from the line's ideal cluster widths.</param>
    internal static void RoundAdvances(double size, Span<double> advances)
    {
        if (size > CompactSizeLimit || size <= 0)
        {
            return;
        }

        var scale = UnitsPerEm / size;
        foreach (var advance in advances)
        {
            if (advance * scale is > short.MaxValue or < short.MinValue)
            {
                return;
            }
        }

        for (var i = 0; i < advances.Length; i++)
        {
            advances[i] = Math.Round((advances[i] / size) * UnitsPerEm) * (1.0 / UnitsPerEm) * size;
        }
    }

    /// <summary>Converts a stored value back to drawing units.</summary>
    /// <param name="value">The compact value.</param>
    /// <returns>The value in drawing units.</returns>
    private double ToReal(short value) => value * (1.0 / UnitsPerEm) * _renderingSize;

    /// <summary>Stores a value, expanding the representation when necessary.</summary>
    /// <param name="index">The index to update.</param>
    /// <param name="value">The value to store.</param>
    private void SetValue(int index, double value)
    {
        if (_scaled is null)
        {
            _values![index] = value;
            return;
        }

        var scaled = (value / _renderingSize) * UnitsPerEm;
        if (!(scaled > short.MaxValue || scaled < short.MinValue))
        {
            _scaled[index] = (short)Math.Round(scaled);
            return;
        }

        var values = new double[_scaled.Length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = ToReal(_scaled[i]);
        }

        values[index] = value;
        _values = values;
        _scaled = null;
    }
}
