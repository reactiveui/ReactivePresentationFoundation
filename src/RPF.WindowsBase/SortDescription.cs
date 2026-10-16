// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.ComponentModel;

/// <summary>Describes the property and direction used to sort a collection.</summary>
[SuppressMessage("Design", "CA1066", Justification = "The canonical value type exposes object equality and operators without an IEquatable interface.")]
#nullable disable annotations
public struct SortDescription
#nullable restore annotations
{
    /// <summary>The property name, which can be null for the default value.</summary>
    private string? _propertyName;

    /// <summary>The requested sort direction.</summary>
    private ListSortDirection _direction;

    /// <summary>Whether a collection has sealed this stored copy.</summary>
    private bool _isSealed;

    /// <summary>Initializes a new instance of the <see cref="SortDescription"/> struct.</summary>
    /// <param name="propertyName">The property name to sort by.</param>
    /// <param name="direction">The sort direction.</param>
    /// <exception cref="InvalidEnumArgumentException">The direction is not ascending or descending.</exception>
#nullable disable annotations
    public SortDescription(string propertyName, ListSortDirection direction)
#nullable restore annotations
    {
        ValidateDirection(direction, nameof(direction));
        _propertyName = propertyName;
        _direction = direction;
        _isSealed = false;
    }

    /// <summary>Gets whether this descriptor copy is immutable.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "A readonly public accessor would add an IsReadOnly attribute absent from the canonical contract.")]
    public bool IsSealed => _isSealed;

    /// <summary>Gets or sets the property name used for sorting.</summary>
    /// <exception cref="InvalidOperationException">This descriptor copy is sealed.</exception>
    [SuppressMessage("Style", "SST2200", Justification = "Preserves canonical manual accessors without synthesized accessor attributes.")]
#nullable disable annotations
    public string PropertyName
#nullable restore annotations
    {
        get => _propertyName;
        set
        {
            CheckSealed();
            _propertyName = value;
        }
    }

    /// <summary>Gets or sets whether to sort in ascending or descending order.</summary>
    /// <exception cref="InvalidOperationException">This descriptor copy is sealed.</exception>
    /// <exception cref="InvalidEnumArgumentException">The direction is not ascending or descending.</exception>
    public ListSortDirection Direction
    {
        get => _direction;
        set
        {
            CheckSealed();
            ValidateDirection(value, nameof(value));
            _direction = value;
        }
    }

    /// <summary>Compares the property name and direction of two descriptors.</summary>
    /// <param name="sd1">The first descriptor.</param>
    /// <param name="sd2">The second descriptor.</param>
    /// <returns>Whether both sorting criteria are equal.</returns>
    public static bool operator ==(SortDescription sd1, SortDescription sd2) =>
        string.Equals(sd1._propertyName, sd2._propertyName, StringComparison.Ordinal) && sd1._direction == sd2._direction;

    /// <summary>Compares the property name and direction of two descriptors.</summary>
    /// <param name="sd1">The first descriptor.</param>
    /// <param name="sd2">The second descriptor.</param>
    /// <returns>Whether the sorting criteria differ.</returns>
    [SuppressMessage("Style", "SST1172", Justification = "Negating equality avoids recursively invoking this inequality operator.")]
    public static bool operator !=(SortDescription sd1, SortDescription sd2) => !(sd1 == sd2);

    /// <summary>Compares the sorting criteria with another descriptor.</summary>
    /// <param name="obj">The value to compare.</param>
    /// <returns>Whether the value is a descriptor with equal sorting criteria.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "A readonly public override would add an IsReadOnly attribute absent from the canonical contract.")]
#nullable disable annotations
    public override bool Equals(object obj)
#nullable restore annotations
        => obj is SortDescription other && this == other;

    /// <summary>Returns a hash code for the property name and direction.</summary>
    /// <returns>The hash code for these sorting criteria.</returns>
    [SuppressMessage("Style", "SST1482", Justification = "The canonical mutable value type hashes its current criteria; collection storage seals its own copy.")]
    public override int GetHashCode() => HashCode.Combine(_propertyName, _direction);

    /// <summary>Seals the local descriptor copy stored by a collection.</summary>
    internal void Seal() => _isSealed = true;

    /// <summary>Validates the two supported sort directions.</summary>
    /// <param name="direction">The proposed direction.</param>
    /// <param name="parameterName">The public argument name.</param>
    private static void ValidateDirection(ListSortDirection direction, string parameterName)
    {
        if (direction is ListSortDirection.Ascending or ListSortDirection.Descending)
        {
            return;
        }

        throw new InvalidEnumArgumentException(parameterName, (int)direction, typeof(ListSortDirection));
    }

    /// <summary>Rejects a mutation of a sealed stored copy.</summary>
    private readonly void CheckSealed()
    {
        if (!_isSealed)
        {
            return;
        }

        throw new InvalidOperationException("This sort description is sealed.");
    }
}
