// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Media.Media3D;

namespace System.Windows;

#nullable disable annotations

/// <summary>Exposes an attached property on children of its registered owner type.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class AttachedPropertyBrowsableForChildrenAttribute : AttachedPropertyBrowsableAttribute
{
    /// <summary>Gets or sets a value indicating whether all framework ancestors are considered.</summary>
    public bool IncludeDescendants { get; set; }

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is AttachedPropertyBrowsableForChildrenAttribute other && IncludeDescendants == other.IncludeDescendants;

    /// <inheritdoc/>
    public override int GetHashCode() => IncludeDescendants.GetHashCode();

    /// <inheritdoc/>
    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);
        var parent = GetFrameworkParent(d);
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

            parent = GetFrameworkParent(parent);
        }

        return false;
    }

    /// <summary>Resolves logical ownership before visual containment, UI overrides and inheritance mentors.</summary>
    /// <param name="value">The current object.</param>
    /// <returns>The nearest framework parent, or null.</returns>
    private static DependencyObject GetFrameworkParent(DependencyObject value)
    {
        DependencyObject parent;
        switch (value)
        {
            case FrameworkElement element:
            {
                if (element.Parent is { } logical)
                {
                    return logical;
                }

                parent = GetVisualOrUiParent(element);
                break;
            }

            case FrameworkContentElement content:
            {
                if (content.Parent is { } logicalContent)
                {
                    return logicalContent;
                }

                parent = FindContainingFrameworkElement(ContentOperations.GetParent(content));
                break;
            }

            default:
                return FindContainingFrameworkElement(value);
        }

        if (parent is not null)
        {
            return parent;
        }

        for (var mentor = value.InheritanceContext; mentor is not null; mentor = mentor.InheritanceContext)
        {
            if (mentor is FrameworkElement or FrameworkContentElement)
            {
                return mentor;
            }
        }

        return null;
    }

    /// <summary>Resolves visual containment before calling the UI parent override once.</summary>
    /// <param name="element">The framework element without logical ownership.</param>
    /// <returns>The visual or valid UI framework parent, or null.</returns>
    private static DependencyObject GetVisualOrUiParent(FrameworkElement element)
    {
        if (FindContainingFrameworkElement(VisualTreeHelper.GetParent(element)) is { } parent)
        {
            return parent;
        }

        var candidate = element.GetUIParentCore();
        return candidate is FrameworkElement or FrameworkContentElement ? candidate : null;
    }

    /// <summary>Skips core tree nodes until reaching the nearest framework object.</summary>
    /// <param name="value">The first core node to inspect.</param>
    /// <returns>The containing framework object, or null.</returns>
    private static DependencyObject FindContainingFrameworkElement(DependencyObject value)
    {
        while (value is not null && value is not FrameworkElement and not FrameworkContentElement)
        {
            value = value switch
            {
                Visual or Visual3D => VisualTreeHelper.GetParent(value),
                ContentElement content => ContentOperations.GetParent(content),
                _ => null,
            };
        }

        return value;
    }
}
