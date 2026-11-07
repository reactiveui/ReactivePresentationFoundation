// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Dictionary behavior follows dotnet/wpf v10.0.13 GlyphTypeface.GlyphIndexer,
// licensed to the .NET Foundation under the MIT license.

using System.Collections;

namespace System.Windows.Media;

/// <summary>Provides a read-only, on-demand view of the metrics of numbered glyphs.</summary>
/// <param name="count">The number of glyph indices in the font.</param>
/// <param name="accessor">The font's metric lookup, including its glyph-index validation.</param>
internal sealed class GlyphMetricDictionary(ushort count, Func<ushort, double> accessor) : IDictionary<ushort, double>
{
    /// <inheritdoc />
    public int Count => count;

    /// <inheritdoc />
    public bool IsReadOnly => true;

    /// <inheritdoc />
    public ICollection<ushort> Keys => new KeyCollection(count);

    /// <inheritdoc />
    public ICollection<double> Values => new ValueCollection(this);

    /// <inheritdoc />
    public double this[ushort key]
    {
        get => accessor(key);
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public void Add(ushort key, double value) => throw new NotSupportedException();

    /// <inheritdoc />
    public void Add(KeyValuePair<ushort, double> item) => throw new NotSupportedException();

    /// <inheritdoc />
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc />
    public bool Contains(KeyValuePair<ushort, double> item) => ContainsKey(item.Key);

    /// <inheritdoc />
    public bool ContainsKey(ushort key) => key < count;

    /// <inheritdoc />
    public void CopyTo(KeyValuePair<ushort, double>[] array, int arrayIndex)
    {
        ValidateCopy(array, arrayIndex, Count);
        for (var index = 0; index < count; index++)
        {
            var key = (ushort)index;
            array[arrayIndex + index] = new(key, accessor(key));
        }
    }

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<ushort, double>> GetEnumerator()
    {
        for (var index = 0; index < count; index++)
        {
            var key = (ushort)index;
            yield return new(key, accessor(key));
        }
    }

    /// <inheritdoc />
    public bool Remove(ushort key) => throw new NotSupportedException();

    /// <inheritdoc />
    public bool Remove(KeyValuePair<ushort, double> item) => throw new NotSupportedException();

    /// <inheritdoc />
    public bool TryGetValue(ushort key, out double value)
    {
        if (ContainsKey(key))
        {
            value = accessor(key);
            return true;
        }

        value = default;
        return false;
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Validates the copy range using WPF's collection rules.</summary>
    /// <typeparam name="T">The array element type.</typeparam>
    /// <param name="array">The destination array.</param>
    /// <param name="arrayIndex">The initial destination index.</param>
    /// <param name="itemCount">The number of items to copy.</param>
    private static void ValidateCopy<T>(T[] array, int arrayIndex, int itemCount)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - itemCount);
    }

    /// <summary>Provides the sequential glyph indices exposed by the metric view.</summary>
    /// <param name="count">The number of glyphs.</param>
    private sealed class KeyCollection(ushort count) : ICollection<ushort>
    {
        /// <inheritdoc />
        public int Count => count;

        /// <inheritdoc />
        public bool IsReadOnly => true;

        /// <inheritdoc />
        public void Add(ushort item) => throw new NotSupportedException();

        /// <inheritdoc />
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc />
        public bool Contains(ushort item) => item < count;

        /// <inheritdoc />
        public void CopyTo(ushort[] array, int arrayIndex)
        {
            ValidateCopy(array, arrayIndex, Count);
            for (var index = 0; index < count; index++)
            {
                array[arrayIndex + index] = (ushort)index;
            }
        }

        /// <inheritdoc />
        public IEnumerator<ushort> GetEnumerator()
        {
            for (var index = 0; index < count; index++)
            {
                yield return (ushort)index;
            }
        }

        /// <inheritdoc />
        public bool Remove(ushort item) => throw new NotSupportedException();

        /// <inheritdoc />
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>Provides the lazily retrieved values exposed by the metric view.</summary>
    /// <param name="owner">The source metric view.</param>
    private sealed class ValueCollection(GlyphMetricDictionary owner) : ICollection<double>
    {
        /// <inheritdoc />
        public int Count => owner.Count;

        /// <inheritdoc />
        public bool IsReadOnly => true;

        /// <inheritdoc />
        public void Add(double item) => throw new NotSupportedException();

        /// <inheritdoc />
        public void Clear() => throw new NotSupportedException();

        /// <inheritdoc />
        public bool Contains(double item)
        {
            var targetBits = BitConverter.DoubleToInt64Bits(item);
            foreach (var value in this)
            {
                // WPF's operator comparison treats signed zeros as equal and NaN as unequal.
                var valueBits = BitConverter.DoubleToInt64Bits(value);
                if (!double.IsNaN(item) && (valueBits == targetBits || ((valueBits | targetBits) & long.MaxValue) == 0))
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc />
        public void CopyTo(double[] array, int arrayIndex)
        {
            ValidateCopy(array, arrayIndex, Count);
            for (var index = 0; index < Count; index++)
            {
                array[arrayIndex + index] = owner[(ushort)index];
            }
        }

        /// <inheritdoc />
        public IEnumerator<double> GetEnumerator()
        {
            for (var index = 0; index < Count; index++)
            {
                yield return owner[(ushort)index];
            }
        }

        /// <inheritdoc />
        public bool Remove(double item) => throw new NotSupportedException();

        /// <inheritdoc />
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
