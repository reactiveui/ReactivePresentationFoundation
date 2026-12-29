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
    /// <summary>The physical trait and its simulated variant.</summary>
    private const int WithSimulation = 2;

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

            var styles = _face.Style == FontStyles.Normal ? WithSimulation : 1;
            var weights = SystemFontCatalog.SupportsBoldSimulation(_face.Weight) ? WithSimulation : 1;
            return styles * weights;
        }
    }

    /// <inheritdoc/>
    public bool IsReadOnly => true;

    /// <inheritdoc/>
    public void Add(Typeface item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool Contains(Typeface item) => _face is not null && item is not null
        && item.Stretch == _face.Stretch
        && (item.Style == _face.Style || (_face.Style == FontStyles.Normal && item.Style == FontStyles.Oblique))
        && IncludesWeight(item.Weight)
        && _family!.Equals(item.FontFamily) && item.HasDefaultFallback();

    /// <inheritdoc/>
    public void CopyTo(Typeface[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
        var count = Count;
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - count);
        for (var i = 0; i < count; i++)
        {
            array[arrayIndex + i] = CreateTypeface(i);
        }
    }

    /// <inheritdoc/>
    public bool Remove(Typeface item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public IEnumerator<Typeface> GetEnumerator()
    {
        var count = Count;
        for (var i = 0; i < count; i++)
        {
            yield return CreateTypeface(i);
        }
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Checks the available physical and synthetic weights.</summary>
    /// <param name="weight">The requested weight.</param>
    /// <returns>Whether the weight belongs to this collection.</returns>
    private bool IncludesWeight(FontWeight weight) =>
        weight == _face!.Weight || (weight == FontWeights.Bold && SystemFontCatalog.SupportsBoldSimulation(_face.Weight));

    /// <summary>Enumerates style within weight, starting with the physical face.</summary>
    /// <param name="index">The zero-based index in the available styles and weights.</param>
    /// <returns>The physical or simulated typeface.</returns>
    private Typeface CreateTypeface(int index)
    {
        var style = _face!.Style;
        var weight = _face.Weight;
        if (style == FontStyles.Normal)
        {
            if ((index & 1) != 0)
            {
                style = FontStyles.Oblique;
            }

            index >>= 1;
        }

        return new(_family!, style, index == 0 ? weight : FontWeights.Bold, _face.Stretch);
    }
}
