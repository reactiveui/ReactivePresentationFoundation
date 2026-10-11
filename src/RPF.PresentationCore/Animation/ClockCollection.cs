// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Media.Animation;

/// <summary>Provides a read-only view of a clock group's immutable children.</summary>
public class ClockCollection : ICollection<Clock>
{
    /// <summary>The canonical read-only mutation failure.</summary>
    private const string ReadOnlyMessage = "Clock collections are read-only.";

    /// <summary>Identifies the owning group for view equality.</summary>
    private readonly ClockGroup _owner;

    /// <summary>Retains null for an empty group, matching WPF's enumeration distinction.</summary>
    private readonly List<Clock>? _items;

    /// <summary>Initializes a new instance of the <see cref="ClockCollection"/> class.</summary>
    /// <param name="owner">The owning clock group.</param>
    /// <param name="items">The allocated children, or null for an empty group.</param>
    internal ClockCollection(ClockGroup owner, List<Clock>? items)
    {
        _owner = owner;
        _items = items;
    }

    /// <summary>Gets the number of child clocks.</summary>
    public int Count => _items?.Count ?? 0;

    /// <summary>Gets whether modifications through this view are prohibited.</summary>
    public bool IsReadOnly => true;

    /// <summary>Gets the child at the requested index.</summary>
    /// <param name="index">The zero-based child index.</param>
    /// <returns>The child clock.</returns>
    public Clock this[int index] => _items is null ? throw new ArgumentOutOfRangeException(nameof(index)) : _items[index];

    /// <summary>Compares views by owning group, including null views.</summary>
    /// <param name="objA">The first view.</param>
    /// <param name="objB">The second view.</param>
    /// <returns>Whether the views identify the same owner.</returns>
    public static bool Equals(ClockCollection? objA, ClockCollection? objB) =>
        ReferenceEquals(objA, objB) || (objA is not null && objB is not null && ReferenceEquals(objA._owner, objB._owner));

    /// <summary>Compares two child views.</summary>
    /// <param name="objA">The first view.</param>
    /// <param name="objB">The second view.</param>
    /// <returns>Whether the views identify the same owner.</returns>
    public static bool operator ==(ClockCollection? objA, ClockCollection? objB) => Equals(objA, objB);

    /// <summary>Compares two child views for inequality.</summary>
    /// <param name="objA">The first view.</param>
    /// <param name="objB">The second view.</param>
    /// <returns>Whether the views identify different owners.</returns>
    public static bool operator !=(ClockCollection? objA, ClockCollection? objB) => !Equals(objA, objB);

    /// <summary>Rejects addition through this read-only view.</summary>
    /// <param name="item">The requested item.</param>
    public void Add(Clock item) => throw new NotSupportedException(ReadOnlyMessage);

    /// <summary>Rejects clearing this read-only view.</summary>
    public void Clear() => throw new NotSupportedException(ReadOnlyMessage);

    /// <summary>Checks whether this group contains the supplied clock.</summary>
    /// <param name="item">The clock to locate.</param>
    /// <returns>Whether the clock belongs to this view.</returns>
    public bool Contains(Clock item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return _items?.Contains(item) ?? false;
    }

    /// <summary>Copies allocated children to the requested array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting destination index.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF declares the public parameter as index.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "WPF declares the public parameter as index.")]
    public void CopyTo(Clock[] array, int index) => _items?.CopyTo(array, index);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is ClockCollection collection && Equals(this, collection);

    /// <inheritdoc/>
    public override int GetHashCode() => _owner.GetHashCode();

    /// <summary>Rejects removal through this read-only view.</summary>
    /// <param name="item">The requested item.</param>
    /// <returns>No value; the operation always throws.</returns>
    public bool Remove(Clock item) => throw new NotSupportedException(ReadOnlyMessage);

    /// <inheritdoc/>
    IEnumerator<Clock> IEnumerable<Clock>.GetEnumerator() => _items is null ? new EmptyEnumerator(this) : _items.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => new EmptyEnumerator(this);

    /// <summary>Preserves WPF's empty/nongeneric enumerator behavior.</summary>
    /// <param name="owner">The collection view being enumerated.</param>
    private sealed class EmptyEnumerator(ClockCollection owner) : IEnumerator<Clock>
    {
        /// <inheritdoc/>
        public Clock Current => throw new InvalidOperationException("The enumerator has no current item.");

        /// <inheritdoc/>
        object IEnumerator.Current => Current;

        /// <inheritdoc/>
        public bool MoveNext()
        {
            if (owner._items is null)
            {
                return false;
            }

            throw new InvalidOperationException("The collection changed during enumeration.");
        }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1079", Justification = "WPF ClockEnumerator.Reset deliberately throws NotImplementedException.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2485", Justification = "WPF ClockEnumerator.Reset deliberately throws NotImplementedException.")]
        public void Reset() => throw new NotImplementedException();

        /// <inheritdoc/>
        public void Dispose()
        {
        }
    }
}
