// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices.ComTypes;

namespace System.Windows;

/// <summary>Enumerates the format descriptions a <see cref="DataObject"/> can supply.</summary>
internal sealed class DataObjectFormatEnumerator : IEnumFORMATETC
{
    /// <summary>The snapshot of format descriptions.</summary>
    private readonly FORMATETC[] _formats;

    /// <summary>The index of the next description.</summary>
    private int _position;

    /// <summary>Initializes a new instance of the <see cref="DataObjectFormatEnumerator"/> class.</summary>
    /// <param name="formats">The snapshot of format descriptions.</param>
    /// <param name="position">The index of the next description.</param>
    internal DataObjectFormatEnumerator(FORMATETC[] formats, int position = 0)
    {
        _formats = formats;
        _position = position;
    }

    /// <inheritdoc/>
    public int Next(int celt, FORMATETC[] rgelt, int[] pceltFetched)
    {
        ArgumentNullException.ThrowIfNull(rgelt);
        var count = Math.Clamp(Math.Min(celt, rgelt.Length), 0, _formats.Length - _position);
        Array.Copy(_formats, _position, rgelt, 0, count);
        _position += count;
        if (pceltFetched is { Length: > 0 })
        {
            pceltFetched[0] = count;
        }

        return count == celt ? DataObjectOle.SOk : DataObjectOle.SFalse;
    }

    /// <inheritdoc/>
    public int Skip(int celt)
    {
        var target = (long)_position + celt;
        if (celt < 0 || target > _formats.Length)
        {
            _position = _formats.Length;
            return DataObjectOle.SFalse;
        }

        _position = (int)target;
        return DataObjectOle.SOk;
    }

    /// <inheritdoc/>
    public int Reset()
    {
        _position = 0;
        return DataObjectOle.SOk;
    }

    /// <inheritdoc/>
    public void Clone(out IEnumFORMATETC newEnum) => newEnum = new DataObjectFormatEnumerator(_formats, _position);
}
