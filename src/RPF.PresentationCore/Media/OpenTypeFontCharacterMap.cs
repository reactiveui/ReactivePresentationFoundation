// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Dictionary behavior follows dotnet/wpf v10.0.13 FontFaceLayoutInfo.IntMap,
// licensed to the .NET Foundation under the MIT license.

using System.Collections;

namespace System.Windows.Media;

/// <summary>Exposes nominal font character mappings using WPF's read-only dictionary contract.</summary>
/// <param name="metrics">The parsed, immutable font metrics.</param>
internal sealed class OpenTypeFontCharacterMap(OpenTypeFontMetrics metrics) : IDictionary<int, ushort>
{
    /// <summary>The last Unicode code point enumerated by WPF.</summary>
    private const int LastUnicodeScalar = 0x10FFFF;

    /// <summary>The lazily enumerated mappings, in ascending code point order.</summary>
    private readonly Lazy<Dictionary<int, ushort>> _snapshot = new(() => CreateSnapshot(metrics));

    /// <inheritdoc />
    public int Count => _snapshot.Value.Count;

    /// <inheritdoc />
    public bool IsReadOnly => true;

    /// <inheritdoc />
    public ICollection<int> Keys => _snapshot.Value.Keys;

    /// <inheritdoc />
    public ICollection<ushort> Values => _snapshot.Value.Values;

    /// <inheritdoc />
    public ushort this[int key]
    {
        get => TryGetValue(key, out var value) ? value : throw new KeyNotFoundException();
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public void Add(int key, ushort value) => throw new NotSupportedException();

    /// <inheritdoc />
    public void Add(KeyValuePair<int, ushort> item) => throw new NotSupportedException();

    /// <inheritdoc />
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc />
    public bool Contains(KeyValuePair<int, ushort> item) => ContainsKey(item.Key);

    /// <inheritdoc />
    public bool ContainsKey(int key) => TryGetValue(key, out _);

    /// <inheritdoc />
    public void CopyTo(KeyValuePair<int, ushort>[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);
        foreach (var pair in this)
        {
            array[arrayIndex] = pair;
            arrayIndex++;
        }
    }

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<int, ushort>> GetEnumerator() => _snapshot.Value.GetEnumerator();

    /// <inheritdoc />
    public bool Remove(int key) => throw new NotSupportedException();

    /// <inheritdoc />
    public bool Remove(KeyValuePair<int, ushort> item) => throw new NotSupportedException();

    /// <inheritdoc />
    public bool TryGetValue(int key, out ushort value)
    {
        _ = checked((uint)key);
        value = metrics.MapCharacter(key);
        return value != 0;
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Enumerates nonzero mappings in the same Unicode order as WPF.</summary>
    /// <param name="metrics">The parsed font metrics.</param>
    /// <returns>An independent dictionary containing the nonzero mappings.</returns>
    private static Dictionary<int, ushort> CreateSnapshot(OpenTypeFontMetrics metrics)
    {
        var result = new Dictionary<int, ushort>();
        for (var scalar = 0; scalar <= LastUnicodeScalar; scalar++)
        {
            var glyph = metrics.MapCharacter(scalar);
            if (glyph != 0)
            {
                result.Add(scalar, glyph);
            }
        }

        return result;
    }
}
