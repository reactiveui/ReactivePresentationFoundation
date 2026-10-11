// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace MS.Internal.ComponentModel;

/// <summary>Compares dependency-property cache keys using WPF's type equality operator.</summary>
internal sealed class PropertyKeyComparer : IEqualityComparer<(DependencyProperty Property, Type Target)>
{
    /// <summary>Gets the shared comparer.</summary>
    internal static PropertyKeyComparer Instance { get; } = new();

    // WPF's key compares the requested type to the stored type; custom Type equality can be asymmetric.
    /// <inheritdoc/>
    public bool Equals((DependencyProperty Property, Type Target) x, (DependencyProperty Property, Type Target) y) =>
        y.Target == x.Target && y.Property == x.Property;

    /// <inheritdoc/>
    public int GetHashCode((DependencyProperty Property, Type Target) obj) => obj.Target.GetHashCode() ^ obj.Property.GetHashCode();
}
