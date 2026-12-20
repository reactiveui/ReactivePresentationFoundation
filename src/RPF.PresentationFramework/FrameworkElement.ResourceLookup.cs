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

    /// <summary>The reusable weak identity for resource walks through this element.</summary>
    private WeakReference<DependencyObject>? _resourceScopeIdentity;

    /// <summary>Prevents implicit refresh from retiring a pending local resource-style admission.</summary>
    private bool _admittingResourceStyle;

    /// <summary>Resolves local, style, ancestor and application scopes in their lookup order.</summary>
    /// <param name="owner">The starting framework owner.</param>
    /// <param name="resourceKey">The resource key.</param>
    /// <param name="canCache">Whether the value can be cached.</param>
    /// <param name="found">Whether a scope contains the key.</param>
    /// <param name="property">The consuming property, when available.</param>
    /// <param name="isImplicitStyleLookup">Whether the lookup selects the implicit style of an element, which stops at the application resources.</param>
    /// <returns>The resolved resource or null.</returns>
    internal static object? TryFindResource(DependencyObject owner, object resourceKey, out bool canCache, out bool found, DependencyProperty? property = null, bool isImplicitStyleLookup = false)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        owner.VerifyAccess();
        var scopesCanCache = true;
        var boundary = InheritanceBehavior.Default;
        for (DependencyObject? ancestor = owner; ancestor is not null; ancestor = InheritanceBoundary.GetNextResourceScope(ancestor, out boundary))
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

            if (Controls.DefaultControlStyle.TryFindResource(ancestor, resourceKey, out var themeValue, out canCache))
            {
                canCache &= scopesCanCache;
                found = true;
                return themeValue;
            }

            if (GetResourceLookupTemplate(owner, ancestor, property) is { } template
                && template.TryFindResource(resourceKey, out var templateValue, out canCache))
            {
                canCache &= scopesCanCache;
                found = true;
                return templateValue;
            }
        }

        return FindBeyondTree(resourceKey, InheritanceBoundary.IncludesApplicationResources(boundary), isImplicitStyleLookup, scopesCanCache, out canCache, out found);
    }

    /// <summary>Selects an applicable style while excluding a starting owner's Style dependency.</summary>
    /// <param name="owner">The starting resource owner.</param>
    /// <param name="scope">The current resource owner.</param>
    /// <param name="property">The consuming property.</param>
    /// <returns>The applicable style, or null.</returns>
    internal static Style? GetResourceLookupStyle(DependencyObject owner, DependencyObject scope, DependencyProperty? property) =>
        GetResourceLookupStyle(owner, scope, property, out _);

    /// <summary>Reads the template belonging to an actual resource scope without refreshing properties.</summary>
    /// <param name="owner">The consuming owner.</param>
    /// <param name="scope">The current resource scope.</param>
    /// <param name="property">The consuming property.</param>
    /// <returns>The current control or admitted content template.</returns>
    internal static FrameworkTemplate? GetResourceLookupTemplate(DependencyObject owner, DependencyObject scope, DependencyProperty? property) =>
        ReferenceEquals(owner, scope) && (ReferenceEquals(property, StyleProperty) || ReferenceEquals(property, Control.TemplateProperty))
            ? null
            : scope switch
            {
                Control control => control.ReadEffectiveValue(Control.TemplateProperty) as FrameworkTemplate ?? (control as ContentControl)?.AppliedContentTemplate,
                ContentPresenter presenter => presenter.AppliedContentTemplate,
                _ => null,
            };

    /// <summary>Gets the next resource scope without changing public logical ownership.</summary>
    /// <param name="owner">The current resource owner.</param>
    /// <returns>The next resource context.</returns>
    internal static DependencyObject? GetResourceParent(DependencyObject owner) =>
        owner switch
        {
            FrameworkContentElement content => content.GetContentContextParent(),
            FrameworkElement element => GetFrameworkParent(element),
            _ => Media.Visual.GetParentContext(owner),
        };

    /// <summary>
    /// Checks whether a style that an expression supplies can be cached. A resolved resource reference, as a
    /// <c>DynamicResource</c> style in a theme template, changes only through a new resolution, which the selection cache detects
    /// by its revision; other expressions can change at any time.
    /// </summary>
    /// <param name="expression">The local expression of the style, if any.</param>
    /// <returns>Whether a lookup through the style may be cached.</returns>
    internal static bool IsCacheableStyleExpression(Expression? expression) => expression is null or ResourceReferenceExpression { SettledRevision: not null };

    /// <summary>Finds a resource past the element tree: in the resources of the application, when those count, and last among the values of the system.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <param name="includeApplication">Whether the resources of the application are searched.</param>
    /// <param name="isImplicitStyleLookup">Whether the lookup selects an implicit style, which never reaches the system and theme resources.</param>
    /// <param name="scopesCanCache">Whether preceding scopes permit caching.</param>
    /// <param name="canCache">Whether the result may be cached.</param>
    /// <param name="found">Whether the key was found.</param>
    /// <returns>The value, including a stored null.</returns>
    private static object? FindBeyondTree(object resourceKey, bool includeApplication, bool isImplicitStyleLookup, bool scopesCanCache, out bool canCache, out bool found)
    {
        if (includeApplication)
        {
            var resource = FindApplicationResource(resourceKey, scopesCanCache, out canCache, out found);
            if (found)
            {
                return resource;
            }
        }

        canCache = scopesCanCache;
        if (isImplicitStyleLookup)
        {
            // As in WPF an implicit style lookup stops at the application, so that the theme style is not taken for an implicit style.
            found = false;
            return null;
        }

        // As in WPF the values of the system and of the theme come last, whatever boundary ended the walk through the tree.
        if (ThemeResources.TryFind(resourceKey, out var themeResource))
        {
            found = true;
            return themeResource;
        }

        found = resourceKey is ISystemResourceKey;
        return (resourceKey as ISystemResourceKey)?.Resource;
    }

    /// <summary>Finds a resource in the resources of the application.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <param name="scopesCanCache">Whether preceding scopes permit caching.</param>
    /// <param name="canCache">Whether the result may be cached.</param>
    /// <param name="found">Whether application resources contain the key.</param>
    /// <returns>The application value, including a stored null.</returns>
    private static object? FindApplicationResource(object resourceKey, bool scopesCanCache, out bool canCache, out bool found)
    {
        canCache = true;
        object? value = null;
        found = Application.CurrentOrNull?.Resources.TryGetValue(resourceKey, out value, out canCache) == true;
        canCache &= scopesCanCache;
        return found ? value : null;
    }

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
            canCache = IsCacheableStyleExpression(GetLocalExpression(StyleProperty));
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
            var value = TryFindResource(this, GetType(), out canCache, out var found, StyleProperty, isImplicitStyleLookup: true) as Style;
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
        /// <summary>Marks a scope whose style comes from an expression that can change without a new resolution.</summary>
        private const ulong UncacheableStyleExpression = ulong.MaxValue;

        /// <summary>The absent local value is a permanent identity shared by all unset style scopes.</summary>
        private static readonly WeakReference<object> UnsetStyle = new(DependencyProperty.UnsetValue);

        /// <summary>The dictionary generation at capture time.</summary>
        private readonly long _resourceVersion = ResourceDictionary.GetVersion();

        /// <summary>Weak scopes avoid retaining detached owners through a resource miss.</summary>
        private readonly (WeakReference<DependencyObject> Owner, ulong Version, WeakReference<object>? LocalStyle, WeakReference<FrameworkTemplate>? Template, ulong StyleExpression)[] _scopes;

        /// <summary>The behavior governing fallback after the last captured scope.</summary>
        private readonly InheritanceBehavior _boundary;

        /// <summary>Initializes a new instance of the <see cref="ResourceStyleSelectionCache"/> class.</summary>
        /// <param name="owner">The implicit style consumer.</param>
        internal ResourceStyleSelectionCache(DependencyObject owner)
        {
            var boundary = InheritanceBehavior.Default;
            var count = 0;
            for (DependencyObject? current = owner; current is not null; current = InheritanceBoundary.GetNextResourceScope(current, out boundary))
            {
                count++;
            }

            _scopes = new (WeakReference<DependencyObject>, ulong, WeakReference<object>?, WeakReference<FrameworkTemplate>?, ulong)[count];
            var index = 0;
            for (DependencyObject? current = owner; current is not null; current = InheritanceBoundary.GetNextResourceScope(current, out boundary))
            {
                var local = current.ReadLocalStorageValue(StyleProperty);
                var template = GetResourceLookupTemplate(owner, current, StyleProperty);
                _scopes[index] = (ScopeIdentity(current), GetParentVersion(current), StyleIdentity(local), template is null ? null : new(template), ReadStyleExpressionRevision(current));
                index++;
            }

            _boundary = boundary;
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

            for (var index = 0; index < _scopes.Length; index++)
            {
                if (!IsScopeCurrent(index, allowExpressions))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Captures a scope without extending its lifetime.</summary>
        /// <param name="owner">The resource scope.</param>
        /// <returns>The reusable weak identity when the owner supports it.</returns>
        private static WeakReference<DependencyObject> ScopeIdentity(DependencyObject owner) => owner switch
        {
            FrameworkElement element => element._resourceScopeIdentity ??= new(owner),
            FrameworkContentElement content => content.ResourceScopeIdentity,
            _ => new(owner),
        };

        /// <summary>Captures the raw local identity, including the distinct null and unset states.</summary>
        /// <param name="style">The raw local style value.</param>
        /// <returns>The weak style identity, or null for an explicit null value.</returns>
        private static WeakReference<object>? StyleIdentity(object? style)
        {
            if (style is null)
            {
                return null;
            }

            return ReferenceEquals(style, DependencyProperty.UnsetValue) ? UnsetStyle : new(style);
        }

        /// <summary>
        /// Reads which resolution supplies the style of a scope: 0 without an expression, the revision of a resolved resource reference,
        /// or <see cref="UncacheableStyleExpression"/>.
        /// </summary>
        /// <param name="owner">The resource scope.</param>
        /// <returns>The revision.</returns>
        private static ulong ReadStyleExpressionRevision(DependencyObject owner) => owner.GetLocalExpression(StyleProperty) switch
        {
            null => 0,
            ResourceReferenceExpression { SettledRevision: { } revision } => revision,
            _ => UncacheableStyleExpression,
        };

        /// <summary>Checks that the expression that supplies the style of a scope, if any, still supplies the captured resolution.</summary>
        /// <param name="recorded">The captured revision.</param>
        /// <param name="owner">The resource scope.</param>
        /// <param name="allowExpressions">Whether reusable expression caching is unnecessary.</param>
        /// <returns>Whether the style expression is unchanged.</returns>
        private static bool IsStyleExpressionCurrent(ulong recorded, DependencyObject owner, bool allowExpressions) =>
            allowExpressions || (recorded != UncacheableStyleExpression && recorded == ReadStyleExpressionRevision(owner));

        /// <summary>Reads existing framework ownership revisions without allocating parent state.</summary>
        /// <param name="owner">The captured framework owner.</param>
        /// <returns>The existing ownership revision.</returns>
        private static ulong GetParentVersion(DependencyObject owner) => owner switch
        {
            FrameworkContentElement content => content.LogicalParentVersion,
            IVisualParentContext visual => visual.ContextVersion,
            _ => 0,
        };

        /// <summary>Checks a weak template identity without resolving effective value hooks.</summary>
        /// <param name="recorded">The captured template identity.</param>
        /// <param name="owner">The current resource scope.</param>
        /// <param name="property">The excluded starting property, when applicable.</param>
        /// <returns>Whether the same template still contributes resources.</returns>
        private static bool IsTemplateCurrent(WeakReference<FrameworkTemplate>? recorded, DependencyObject owner, DependencyProperty? property)
        {
            FrameworkTemplate? value = null;
            return (recorded is null || recorded.TryGetTarget(out value)) && ReferenceEquals(value, GetResourceLookupTemplate(owner, owner, property));
        }

        /// <summary>Checks a captured raw style identity without resolving property value hooks.</summary>
        /// <param name="recorded">The captured local style identity.</param>
        /// <param name="owner">The resource scope.</param>
        /// <returns>Whether the local style identity is unchanged.</returns>
        private static bool IsLocalStyleCurrent(WeakReference<object>? recorded, DependencyObject owner)
        {
            object? value = null;
            return (recorded is null || recorded.TryGetTarget(out value)) && ReferenceEquals(value, owner.ReadLocalStorageValue(StyleProperty));
        }

        /// <summary>Checks one scope's existing ownership and raw style storage.</summary>
        /// <param name="index">The captured scope index.</param>
        /// <param name="allowExpressions">Whether reusable expression caching is unnecessary.</param>
        /// <returns>Whether this scope remains unchanged.</returns>
        private bool IsScopeCurrent(int index, bool allowExpressions)
        {
            var entry = _scopes[index];
            if (!entry.Owner.TryGetTarget(out var owner) || entry.Version != GetParentVersion(owner) || !IsStyleExpressionCurrent(entry.StyleExpression, owner, allowExpressions))
            {
                return false;
            }

            if (!IsLocalStyleCurrent(entry.LocalStyle, owner))
            {
                return false;
            }

            if (!IsTemplateCurrent(entry.Template, owner, index == 0 ? StyleProperty : null))
            {
                return false;
            }

            var parent = InheritanceBoundary.GetNextResourceScope(owner, out var boundary);
            return IsParentCurrent(index, parent) && (index + 1 < _scopes.Length || boundary == _boundary);
        }

        /// <summary>Checks an ownership edge against the next weak captured scope.</summary>
        /// <param name="index">The captured scope index.</param>
        /// <param name="parent">The current actual resource parent.</param>
        /// <returns>Whether the same edge or root remains current.</returns>
        private bool IsParentCurrent(int index, DependencyObject? parent) =>
            index + 1 < _scopes.Length
                ? _scopes[index + 1].Owner.TryGetTarget(out var expected) && ReferenceEquals(parent, expected)
                : parent is null;
    }
}
