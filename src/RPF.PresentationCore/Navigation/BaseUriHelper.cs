// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
#nullable disable annotations
using System.IO.Packaging;
using System.Reflection;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace System.Windows.Navigation;

/// <summary>Provides the base URI attached property and tree lookup behavior.</summary>
public static class BaseUriHelper
{
    /// <summary>Identifies the base URI attached property.</summary>
    public static readonly DependencyProperty BaseUriProperty = DependencyProperty.RegisterAttached(nameof(BaseUri), typeof(Uri), typeof(BaseUriHelper), new(null));

    /// <summary>The assembly that owns application resources, when explicitly supplied by the host.</summary>
    private static Assembly _resourceAssembly;

    /// <summary>Gets the application package root.</summary>
    internal static Uri PackAppBaseUri { get; } = PackUriHelper.Create(new("application://"));

    /// <summary>Gets the site-of-origin package root.</summary>
    internal static Uri SiteOfOriginBaseUri { get; } = PackUriHelper.Create(new("SiteOfOrigin://"));

    /// <summary>Gets or sets the current application base URI.</summary>
    internal static Uri BaseUri { get; set; } = PackAppBaseUri;

    /// <summary>Gets or sets the application resource assembly shared with the framework.</summary>
    internal static Assembly ResourceAssembly
    {
        get => _resourceAssembly ??= Assembly.GetEntryAssembly();
        set => _resourceAssembly = value;
    }

    /// <summary>Gets the effective base URI for an element in a dependency-object tree.</summary>
    /// <param name="element">The element whose base URI is requested.</param>
    /// <returns>The effective absolute base URI.</returns>
    public static Uri GetBaseUri(DependencyObject element)
    {
        Uri baseUri = GetBaseUriCore(element);
        if (baseUri is null)
        {
            return BaseUri;
        }

        return baseUri.IsAbsoluteUri ? baseUri : new(BaseUri, baseUri);
    }

    /// <summary>Finds the nearest base URI attached value or URI context in the element tree.</summary>
    /// <param name="element">The element whose tree is searched.</param>
    /// <returns>The nearest base URI, or null when the tree has none.</returns>
    internal static Uri GetBaseUriCore(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        for (DependencyObject current = element; current is not null; current = GetLookupParent(current))
        {
            if (current.GetValue(BaseUriProperty) is Uri attached)
            {
                return attached;
            }

            if (current is IUriContext { BaseUri: { } contextUri })
            {
                return contextUri;
            }
        }

        return null;
    }

    /// <summary>Selects the source-defined ancestry branch for the current node.</summary>
    /// <param name="current">The current node.</param>
    /// <returns>The next node, or null at the end of the branch.</returns>
    private static DependencyObject GetLookupParent(DependencyObject current) => current switch
    {
        UIElement element => GetUIParent(element),
        ContentElement content => content.ContentParent,
        Visual visual => VisualTreeHelper.GetParent(visual),
        _ => null,
    };

    /// <summary>Finds the nearest visual UI element before falling back to logical input ancestry.</summary>
    /// <param name="element">The UI element whose parent is requested.</param>
    /// <returns>The nearest visual or logical input parent, or null.</returns>
    private static DependencyObject GetUIParent(UIElement element)
    {
        for (DependencyObject parent = VisualTreeHelper.GetParent(element); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is UIElement)
            {
                return parent;
            }
        }

        return GetContainingInputElement(element.GetUIParentCore());
    }

    /// <summary>Finds an input element in a logical context, following visual parents when needed.</summary>
    /// <param name="context">The logical context to inspect.</param>
    /// <returns>The first input element, or null when none exists.</returns>
    private static DependencyObject GetContainingInputElement(DependencyObject context)
    {
        while (context is not null)
        {
            if (context is UIElement or ContentElement)
            {
                return context;
            }

            context = context is Visual or Visual3D ? VisualTreeHelper.GetParent(context) : null;
        }

        return null;
    }
}
