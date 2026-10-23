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

    /// <summary>Caches implicit selection while its resource and ownership scopes remain current.</summary>
    private ResourceStyleSelectionCache? _resourceStyleSelection;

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
        var scopesCanCache = true;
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
                canCache &= scopesCanCache;
                found = true;
                return value;
            }

            var style = GetResourceLookupStyle(owner, ancestor, property, out var styleCanCache);
            scopesCanCache &= styleCanCache;
            if (style is not null && style.TryFindResource(resourceKey, out var styledValue, out canCache))
            {
                canCache &= scopesCanCache;
                found = true;
                return styledValue;
            }
        }

        canCache = true;
        object? applicationValue = null;
        found = Application.CurrentOrNull?.Resources.TryGetValue(resourceKey, out applicationValue, out canCache) == true;
        canCache &= scopesCanCache;
        return found ? applicationValue : null;
    }

    /// <summary>Selects an applicable style while excluding a starting owner's Style dependency.</summary>
    /// <param name="owner">The starting resource owner.</param>
    /// <param name="scope">The current resource owner.</param>
    /// <param name="property">The consuming property.</param>
    /// <returns>The applicable style, or null.</returns>
    internal static Style? GetResourceLookupStyle(DependencyObject owner, DependencyObject scope, DependencyProperty? property) =>
        GetResourceLookupStyle(owner, scope, property, out _);

    /// <summary>Gets the next resource scope without changing public logical ownership.</summary>
    /// <param name="owner">The current resource owner.</param>
    /// <returns>The next resource context.</returns>
    internal static DependencyObject? GetResourceParent(DependencyObject owner) =>
        owner is FrameworkContentElement content
            ? content.GetContentContextParent()
            : Media.Visual.GetParentContext(owner);

    /// <summary>Reads a scope and preserves any implicit selection's cache permission.</summary>
    /// <param name="owner">The consuming owner.</param>
    /// <param name="scope">The current resource scope.</param>
    /// <param name="property">The consuming property.</param>
    /// <param name="canCache">Whether selection permits caching.</param>
    /// <returns>The selected scope style.</returns>
    private static Style? GetResourceLookupStyle(DependencyObject owner, DependencyObject scope, DependencyProperty? property, out bool canCache)
    {
        canCache = true;
        return ReferenceEquals(owner, scope) && ReferenceEquals(property, StyleProperty) ? null : scope switch
        {
            FrameworkElement element => element.ReadResourceLookupStyle(out canCache),
            FrameworkContentElement content => content.ReadResourceLookupStyle(out canCache),
            _ => null,
        };
    }

    /// <summary>Reads explicit styles without triggering the framework resource refresh override.</summary>
    /// <param name="canCache">Whether implicit style selection permits caching.</param>
    /// <returns>The explicit or implicit style.</returns>
    private Style? ReadResourceLookupStyle(out bool canCache)
    {
        canCache = true;
        if (HasLocalValue(StyleProperty))
        {
            canCache = GetLocalExpression(StyleProperty) is null;
            return ReadExplicitResourceStyle();
        }

        if (_selectingResourceStyle)
        {
            canCache = false;
            return null;
        }

        if (_resourceStyleSelection is { } cached && cached.IsCurrent())
        {
            return cached.Value as Style;
        }

        _resourceStyleSelection = null;
        var context = new ResourceStyleSelectionCache(this);
        _selectingResourceStyle = true;
        try
        {
            var value = TryFindResource(this, GetType(), out canCache, out var found, StyleProperty) as Style;
            canCache &= context.IsCurrent();
            if (canCache)
            {
                context.Value = value;
                context.Found = found;
                _resourceStyleSelection = context;
            }

            return value;
        }
        finally
        {
            _selectingResourceStyle = false;
        }
    }

    /// <summary>Reads a style for resource scope enumeration without refreshing unrelated values.</summary>
    /// <returns>The explicit or implicit style.</returns>
    private Style? ReadResourceLookupStyle() => ReadResourceLookupStyle(out _);

    /// <summary>Validates implicit selections without resolving ancestor styles recursively.</summary>
    internal sealed class ResourceStyleSelectionCache
    {
        /// <summary>The dictionary generation at capture time.</summary>
        private readonly long _resourceVersion = ResourceDictionary.GetVersion();

        /// <summary>Weak scopes avoid retaining detached owners through a resource miss.</summary>
        private readonly List<(WeakReference<DependencyObject> Owner, ulong Version, WeakReference<object>? LocalStyle)> _scopes = [];

        /// <summary>Initializes a new instance of the <see cref="ResourceStyleSelectionCache"/> class.</summary>
        /// <param name="owner">The implicit style consumer.</param>
        internal ResourceStyleSelectionCache(DependencyObject owner)
        {
            for (DependencyObject? current = owner; current is not null; current = GetResourceParent(current))
            {
                var local = current.ReadLocalValue(StyleProperty);
                _scopes.Add((new(current), GetParentVersion(current), local is null ? null : new(local)));
            }
        }

        /// <summary>Gets or sets the selected resource or metadata fallback.</summary>
        internal object? Value { get; set; }

        /// <summary>Gets or sets whether selection found a key, including a null resource.</summary>
        internal bool Found { get; set; }

        /// <summary>Checks every captured scope without invoking dependency property value hooks.</summary>
        /// <param name="allowExpressions">Whether this is a transient callback check rather than a reusable cache check.</param>
        /// <returns>Whether resources, ownership and explicit style identities are unchanged.</returns>
        internal bool IsCurrent(bool allowExpressions = false)
        {
            if (_resourceVersion != ResourceDictionary.GetVersion())
            {
                return false;
            }

            for (var index = 0; index < _scopes.Count; index++)
            {
                if (!IsScopeCurrent(index, allowExpressions))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Reads existing framework ownership revisions without allocating parent state.</summary>
        /// <param name="owner">The captured framework owner.</param>
        /// <returns>The existing ownership revision.</returns>
        private static ulong GetParentVersion(DependencyObject owner) => owner switch
        {
            FrameworkContentElement content => content.LogicalParentVersion,
            IVisualParentContext visual => visual.ContextVersion,
            _ => 0,
        };

        /// <summary>Checks one scope's existing ownership and raw style storage.</summary>
        /// <param name="index">The captured scope index.</param>
        /// <param name="allowExpressions">Whether reusable expression caching is unnecessary.</param>
        /// <returns>Whether this scope remains unchanged.</returns>
        private bool IsScopeCurrent(int index, bool allowExpressions)
        {
            var entry = _scopes[index];
            if (!entry.Owner.TryGetTarget(out var owner) || entry.Version != GetParentVersion(owner) || (!allowExpressions && owner.GetLocalExpression(StyleProperty) is not null))
            {
                return false;
            }

            object? local = null;
            if ((entry.LocalStyle is not null && !entry.LocalStyle.TryGetTarget(out local)) || !ReferenceEquals(local, owner.ReadLocalValue(StyleProperty)))
            {
                return false;
            }

            return IsParentCurrent(index, GetResourceParent(owner));
        }

        /// <summary>Checks an ownership edge against the next weak captured scope.</summary>
        /// <param name="index">The captured scope index.</param>
        /// <param name="parent">The current actual resource parent.</param>
        /// <returns>Whether the same edge or root remains current.</returns>
        private bool IsParentCurrent(int index, DependencyObject? parent) =>
            index + 1 < _scopes.Count
                ? _scopes[index + 1].Owner.TryGetTarget(out var expected) && ReferenceEquals(parent, expected)
                : parent is null;
    }
}
