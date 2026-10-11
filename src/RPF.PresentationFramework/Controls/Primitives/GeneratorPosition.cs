// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

#nullable disable annotations

/// <summary>Describes a position relative to realized and unrealized items.</summary>
[SuppressMessage("Design", "CA1066", Justification = "The canonical WPF value type overrides object equality without implementing IEquatable<T>.")]
public struct GeneratorPosition
{
    /// <summary>Stores the index relative to realized elements.</summary>
    private int _index;

    /// <summary>Stores the offset relative to unrealized items.</summary>
    private int _offset;

    /// <summary>Initializes a new instance of the <see cref="GeneratorPosition"/> struct.</summary>
    /// <param name="index">The index relative to realized elements.</param>
    /// <param name="offset">The offset relative to unrealized items.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserve canonical constructor metadata without synthesized attributes.")]
    public GeneratorPosition(int index, int offset)
    {
        _index = index;
        _offset = offset;
    }

    /// <summary>Gets or sets the index relative to realized elements.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserve explicit canonical accessors without synthesized attributes.")]
    [SuppressMessage("Style", "SST1460", Justification = "Preserve mutable canonical accessor metadata without IsReadOnlyAttribute.")]
    public int Index
    {
        get => _index;
        set => _index = value;
    }

    /// <summary>Gets or sets the offset relative to unrealized items.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserve explicit canonical accessors without synthesized attributes.")]
    [SuppressMessage("Style", "SST1460", Justification = "Preserve mutable canonical accessor metadata without IsReadOnlyAttribute.")]
    public int Offset
    {
        get => _offset;
        set => _offset = value;
    }

    /// <summary>Tests whether two positions have equal indices and offsets.</summary>
    /// <param name="gp1">The first position.</param>
    /// <param name="gp2">The second position.</param>
    /// <returns>Whether both components are equal.</returns>
    public static bool operator ==(GeneratorPosition gp1, GeneratorPosition gp2)
    {
        return gp1._index == gp2._index && gp1._offset == gp2._offset;
    }

    /// <summary>Tests whether two positions differ.</summary>
    /// <param name="gp1">The first position.</param>
    /// <param name="gp2">The second position.</param>
    /// <returns>Whether either component differs.</returns>
    [SuppressMessage("Style", "SST1172", Justification = "Negating equality implements inequality; calling this inequality operator here would recurse indefinitely.")]
    public static bool operator !=(GeneratorPosition gp1, GeneratorPosition gp2)
    {
        return !(gp1 == gp2);
    }

    /// <summary>Returns the sum of the component hash codes.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    [SuppressMessage("Style", "SST1482", Justification = "The canonical mutable WPF value type hashes its index and offset components.")]
    public override int GetHashCode()
    {
        return unchecked(_index.GetHashCode() + _offset.GetHashCode());
    }

    /// <summary>Returns an invariant string representation of this position.</summary>
    /// <returns>The position formatted as GeneratorPosition (index,offset).</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    public override string ToString()
    {
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"GeneratorPosition ({_index},{_offset})");
    }

    /// <summary>Tests whether an object represents the same position.</summary>
    /// <param name="o">The object to compare.</param>
    /// <returns>Whether the object is a position with equal components.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve canonical method metadata without IsReadOnlyAttribute.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve canonical parameter name o.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserve canonical parameter name o.")]
    public override bool Equals(object o)
    {
        return o is GeneratorPosition that && _index == that._index && _offset == that._offset;
    }
}
