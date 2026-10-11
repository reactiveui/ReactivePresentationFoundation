// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>A read-only collection for a supported single-face font.</summary>
/// <param name="family">The font family.</param>
/// <param name="face">The physical font face.</param>
[SuppressMessage("Performance", "PSH1005", Justification = "WPF's boxed typeface collection retains ValueType equality behavior.")]
internal readonly struct StandaloneTypefaceCollection(FontFamily? family, GlyphTypeface? face) : ICollection<Typeface>
{
    /// <summary>The family associated with the face.</summary>
    private readonly FontFamily? _family = family;

    /// <summary>The physical font face.</summary>
    private readonly GlyphTypeface? _face = face;

    /// <inheritdoc/>
    public int Count
    {
        get
        {
            if (_face is null)
            {
                return 0;
            }

            _ = CreateTypeface();
            return 1;
        }
    }

    /// <inheritdoc/>
    public bool IsReadOnly => true;

    /// <inheritdoc/>
    public void Add(Typeface item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool Contains(Typeface item) => _face is not null && CreateTypeface().Equals(item);

    /// <inheritdoc/>
    public void CopyTo(Typeface[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);
        if (_face is null)
        {
            return;
        }

        array[arrayIndex] = CreateTypeface();
    }

    /// <inheritdoc/>
    public bool Remove(Typeface item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public IEnumerator<Typeface> GetEnumerator()
    {
        if (_face is not null)
        {
            yield return CreateTypeface();
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Creates a typeface with the physical face's traits.</summary>
    /// <returns>The typeface.</returns>
    private Typeface CreateTypeface() => new(_family!, _face!.Style, _face.Weight, _face.Stretch);
}
