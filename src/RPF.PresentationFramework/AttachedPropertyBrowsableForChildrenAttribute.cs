// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.

namespace System.Windows;

#nullable disable annotations

/// <summary>Exposes an attached property on children of its registered owner type.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class AttachedPropertyBrowsableForChildrenAttribute : AttachedPropertyBrowsableAttribute
{
    /// <summary>Stores the native mutable descendant selection.</summary>
    private bool _includeDescendants;

    /// <summary>Gets or sets a value indicating whether all framework ancestors are considered.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST1420",
        Justification = "Exact WPF reflection parity requires explicit accessors without CompilerGeneratedAttribute.")]
    public bool IncludeDescendants
    {
        get => _includeDescendants;
        set => _includeDescendants = value;
    }

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is AttachedPropertyBrowsableForChildrenAttribute other && IncludeDescendants == other.IncludeDescendants;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST1482",
        Justification = "Exact WPF parity requires hashing mutable IncludeDescendants; native controls verify the hash before and after mutation.")]
    public override int GetHashCode() => IncludeDescendants.GetHashCode();

    /// <inheritdoc/>
    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);
        var parent = FrameworkElement.GetFrameworkParent(d);
        while (parent is not null)
        {
            if (dp.OwnerType.IsInstanceOfType(parent))
            {
                return true;
            }

            if (!IncludeDescendants)
            {
                return false;
            }

            parent = FrameworkElement.GetFrameworkParent(parent);
        }

        return false;
    }
}
