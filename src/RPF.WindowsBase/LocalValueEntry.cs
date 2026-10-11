// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace System.Windows;

/// <summary>Identifies a dependency property and its captured local assignment.</summary>
public readonly struct LocalValueEntry : IEquatable<LocalValueEntry>
{
    /// <summary>Initializes a new instance of the <see cref="LocalValueEntry"/> struct.</summary>
    /// <param name="property">The local property identity.</param>
    /// <param name="value">The local assignment, including null.</param>
    internal LocalValueEntry(DependencyProperty property, object? value)
    {
        Property = property;
        Value = value;
    }

    /// <summary>Gets the property identified by this entry.</summary>
    public DependencyProperty Property { get; }

    /// <summary>Gets the local assignment without evaluating the effective value.</summary>
    public object? Value { get; }

    /// <summary>Compares property and assignment identities.</summary>
    /// <param name="obj1">The first entry.</param>
    /// <param name="obj2">The second entry.</param>
    /// <returns>Whether both captured identities are the same.</returns>
    public static bool operator ==(LocalValueEntry obj1, LocalValueEntry obj2) =>
        ReferenceEquals(obj1.Property, obj2.Property) && ReferenceEquals(obj1.Value, obj2.Value);

    /// <summary>Compares property and assignment identities for inequality.</summary>
    /// <param name="obj1">The first entry.</param>
    /// <param name="obj2">The second entry.</param>
    /// <returns>Whether either captured identity differs.</returns>
    public static bool operator !=(LocalValueEntry obj1, LocalValueEntry obj2) =>
        !ReferenceEquals(obj1.Property, obj2.Property) || !ReferenceEquals(obj1.Value, obj2.Value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is LocalValueEntry entry && this == entry;

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(
        Property is null ? 0 : RuntimeHelpers.GetHashCode(Property),
        Value is null ? 0 : RuntimeHelpers.GetHashCode(Value));

    /// <inheritdoc/>
    bool IEquatable<LocalValueEntry>.Equals(LocalValueEntry other) => this == other;
}
