// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>A live typeface view over an anonymous composite family.</summary>
/// <param name="family">The family used for constructed typefaces.</param>
/// <param name="faces">The live family typeface list.</param>
[SuppressMessage("Performance", "PSH1005", Justification = "WPF's boxed typeface collection retains ValueType equality behavior.")]
internal readonly struct CompositeTypefaceCollection(FontFamily family, FamilyTypefaceCollection faces) : ICollection<Typeface>
{
    /// <summary>The family for constructed typefaces.</summary>
    private readonly FontFamily _family = family;

    /// <summary>The live family typeface list.</summary>
    private readonly FamilyTypefaceCollection _faces = faces;

    /// <inheritdoc/>
    public int Count => _faces.Count;

    /// <inheritdoc/>
    public bool IsReadOnly => true;

    /// <inheritdoc/>
    public void Add(Typeface item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Clear() => throw new NotSupportedException();

    /// <inheritdoc/>
    public bool Contains(Typeface item)
    {
        foreach (var typeface in this)
        {
            if (typeface.Equals(item))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST2015", Justification = "WPF's collection increments the destination index as each face is copied.")]
    public void CopyTo(Typeface[] array, int arrayIndex)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentOutOfRangeException.ThrowIfNegative(arrayIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(arrayIndex, array.Length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(arrayIndex, array.Length - Count);
        foreach (var typeface in this)
        {
            array[arrayIndex++] = typeface;
        }
    }

    /// <inheritdoc/>
    public bool Remove(Typeface item) => throw new NotSupportedException();

    /// <inheritdoc/>
    public IEnumerator<Typeface> GetEnumerator() => new Enumerator(_family, _faces);

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Creates typefaces from a live family-typeface enumerator.</summary>
    [SuppressMessage("Performance", "SST1460", Justification = "WPF uses a mutable enumerator struct for this live view.")]
    private struct Enumerator : IEnumerator<Typeface>
    {
        /// <summary>The family used for constructed typefaces.</summary>
        private readonly FontFamily _family;

        /// <summary>The live family typeface list.</summary>
        private readonly FamilyTypefaceCollection _faces;

        /// <summary>The current family-typeface enumerator.</summary>
        private IEnumerator<FamilyTypeface> _enumerator;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="family">The family used for constructed typefaces.</param>
        /// <param name="faces">The live family typeface list.</param>
        internal Enumerator(FontFamily family, FamilyTypefaceCollection faces)
        {
            _family = family;
            _faces = faces;
            _enumerator = faces.GetEnumerator();
        }

        /// <inheritdoc/>
        public Typeface Current
        {
            get
            {
                var face = _enumerator.Current;
                return new(_family, face.Style, face.Weight, face.Stretch);
            }
        }

        /// <inheritdoc/>
        object IEnumerator.Current => Current;

        /// <inheritdoc/>
        public bool MoveNext() => _enumerator.MoveNext();

        /// <inheritdoc/>
        public void Reset() => _enumerator = _faces.GetEnumerator();

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
