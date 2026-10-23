// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Public contract adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Windows.Markup;
using System.Xaml;

namespace System.Windows;

#nullable disable annotations

/// <summary>Retains deferred XAML and its construction context for template instances.</summary>
[XamlDeferLoad(typeof(TemplateContentLoader), typeof(FrameworkElement))]
public class TemplateContent
{
    /// <summary>The immutable completed node stream shared by independent readers.</summary>
    private readonly XamlNodeList _nodes;

    /// <summary>The factory retaining the enclosing writer's ambient context.</summary>
    private readonly IXamlObjectWriterFactory _factory;

    /// <summary>The parent settings captured before the enclosing writer advances.</summary>
    private readonly XamlObjectWriterSettings _parentSettings;

    /// <summary>Initializes a new instance of the <see cref="TemplateContent"/> class.</summary>
    /// <param name="reader">The reader supplying the deferred object subtree.</param>
    /// <param name="factory">The factory retaining the enclosing construction context.</param>
    internal TemplateContent(System.Xaml.XamlReader reader, IXamlObjectWriterFactory factory)
    {
        _factory = factory;
        _parentSettings = new(factory.GetParentSettings());
        _nodes = new(reader.SchemaContext);
        XamlServices.Transform(reader, _nodes.Writer);
    }

#nullable enable annotations

    /// <summary>Constructs an independent dependency-object tree from the retained nodes.</summary>
    /// <returns>The constructed root, or null for an empty or null node stream.</returns>
    internal DependencyObject? LoadContent()
    {
        var settings = new XamlObjectWriterSettings(_parentSettings)
        {
            RootObjectInstance = null,
            ExternalNameScope = null,
            RegisterNamesOnExternalNamescope = false,
        };
        using var reader = _nodes.GetReader();
        using var writer = _factory.GetXamlObjectWriter(settings);
        XamlServices.Transform(reader, writer);
        return (DependencyObject?)writer.Result;
    }
}
