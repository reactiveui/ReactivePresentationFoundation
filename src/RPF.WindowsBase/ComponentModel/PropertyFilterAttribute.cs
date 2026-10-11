// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable

namespace System.ComponentModel;

/// <summary>Specifies the property categories included by a property query.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method)]
public sealed class PropertyFilterAttribute : Attribute
{
    /// <summary>Includes all property categories.</summary>
    public static readonly PropertyFilterAttribute Default = new(PropertyFilterOptions.All);

    /// <summary>The categories selected by this attribute.</summary>
    private readonly PropertyFilterOptions _filter;

    /// <summary>Initializes a new instance of the <see cref="PropertyFilterAttribute"/> class.</summary>
    /// <param name="filter">The property categories to include.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit constructor preserves canonical public metadata without synthesized member attributes.")]
    public PropertyFilterAttribute(PropertyFilterOptions filter)
    {
        _filter = filter;
    }

    /// <summary>Gets the selected property categories.</summary>
    public PropertyFilterOptions Filter => _filter;

    /// <summary>Determines whether another attribute selects the same property categories.</summary>
    /// <param name="value">The object to compare.</param>
    /// <returns>Whether the other attribute selects the same categories.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WindowsBase public contract names this parameter value.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical WindowsBase public contract names this parameter value.")]
    public override bool Equals(object value) => value is PropertyFilterAttribute other && _filter == other._filter;

    /// <summary>Returns the hash code of the selected property categories.</summary>
    /// <returns>The selected categories' hash code.</returns>
    public override int GetHashCode() => _filter.GetHashCode();

    /// <summary>Determines whether another attribute includes all selected property categories.</summary>
    /// <param name="value">The object to match.</param>
    /// <returns>Whether the other attribute includes every category selected by this attribute.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WindowsBase public contract names this parameter value.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical WindowsBase public contract names this parameter value.")]
    public override bool Match(object value) => value is PropertyFilterAttribute other && (_filter & other._filter) == _filter;
}
