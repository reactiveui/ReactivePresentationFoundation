// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf FrameworkElement.FindResourceInTree at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
namespace System.Windows;

/// <summary>Provides shared resource lookup through actual framework ownership.</summary>
public partial class FrameworkElement
{
    /// <summary>Prevents resource hooks from recursively selecting the same implicit style.</summary>
    private bool _selectingResourceStyle;

    /// <summary>Prevents implicit refresh from retiring a pending local resource-style admission.</summary>
    private bool _admittingResourceStyle;

    /// <summary>Resolves local, style, ancestor and application scopes in their lookup order.</summary>
    /// <param name="owner">The starting framework owner.</param>
    /// <param name="resourceKey">The resource key.</param>
    /// <param name="canCache">Whether the value can be cached.</param>
    /// <param name="found">Whether a scope contains the key.</param>
    /// <param name="property">The consuming property, when available.</param>
    /// <returns>The resolved resource or null.</returns>
    internal static object? TryFindResource(DependencyObject owner, object resourceKey, out bool canCache, out bool found, DependencyProperty? property = null)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        owner.VerifyAccess();
        for (DependencyObject? ancestor = owner; ancestor is not null; ancestor = GetResourceParent(ancestor))
        {
            var resources = ancestor switch
            {
                FrameworkElement element => element.Resources,
                FrameworkContentElement content => content.Resources,
                _ => null,
            };
            if (resources is not null && resources.TryGetValue(resourceKey, out var value, out canCache))
            {
                found = true;
                return value;
            }

            var style = GetResourceLookupStyle(owner, ancestor, property);
            if (style is not null && style.TryFindResource(resourceKey, out var styledValue, out canCache))
            {
                found = true;
                return styledValue;
            }
        }

        canCache = true;
        object? applicationValue = null;
        found = Application.CurrentOrNull?.Resources.TryGetValue(resourceKey, out applicationValue, out canCache) == true;
        return found ? applicationValue : null;
    }

    /// <summary>Selects an applicable style while excluding a starting owner's Style dependency.</summary>
    /// <param name="owner">The starting resource owner.</param>
    /// <param name="scope">The current resource owner.</param>
    /// <param name="property">The consuming property.</param>
    /// <returns>The applicable style, or null.</returns>
    internal static Style? GetResourceLookupStyle(DependencyObject owner, DependencyObject scope, DependencyProperty? property) =>
        ReferenceEquals(owner, scope) && ReferenceEquals(property, StyleProperty) ? null : scope switch
        {
            FrameworkElement element => element.ReadResourceLookupStyle(),
            FrameworkContentElement content => content.ReadResourceLookupStyle(),
            _ => null,
        };

    /// <summary>Gets the next resource scope without changing public logical ownership.</summary>
    /// <param name="owner">The current resource owner.</param>
    /// <returns>The next resource context.</returns>
    internal static DependencyObject? GetResourceParent(DependencyObject owner) =>
        owner is FrameworkContentElement content
            ? content.GetContentContextParent()
            : Media.Visual.GetParentContext(owner);

    /// <summary>Reads explicit styles without triggering the framework resource refresh override.</summary>
    /// <param name="canCache">Whether implicit style selection permits caching.</param>
    /// <returns>The explicit or implicit style.</returns>
    private Style? ReadResourceLookupStyle(out bool canCache)
    {
        canCache = true;
        if (HasLocalValue(StyleProperty))
        {
            return ReadExplicitResourceStyle();
        }

        if (_selectingResourceStyle)
        {
            return null;
        }

        _selectingResourceStyle = true;
        try
        {
            return TryFindResource(this, GetType(), out canCache, out _, StyleProperty) as Style;
        }
        finally
        {
            _selectingResourceStyle = false;
        }
    }

    /// <summary>Reads a style for resource scope enumeration without refreshing unrelated values.</summary>
    /// <returns>The explicit or implicit style.</returns>
    private Style? ReadResourceLookupStyle() => ReadResourceLookupStyle(out _);
}
