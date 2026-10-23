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

    /// <summary>The names and declared types in the template name scope.</summary>
    private readonly Dictionary<string, XamlType> _namedTypes = new();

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

    /// <summary>Gets or sets the definition owning this deferred content.</summary>
    internal FrameworkTemplate OwnerTemplate { get; set; }

    /// <summary>Builds the declared name map without constructing deferred objects.</summary>
    internal void ParseXaml()
    {
        _namedTypes.Clear();
        var frames = new Stack<NameFrame>();
        using var reader = _nodes.GetReader();
        while (reader.Read())
        {
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                frames.Push(new(reader.Type, frames.Count > 0 && frames.Peek().ExcludesChildren));
            }
            else if (reader.NodeType == XamlNodeType.GetObject)
            {
                frames.Push(new(frames.Peek().Member?.Type, frames.Peek().ExcludesChildren));
            }
            else if (reader.NodeType == XamlNodeType.EndObject)
            {
                _ = frames.Pop();
            }
            else if (reader.NodeType == XamlNodeType.StartMember)
            {
                frames.Peek().Member = reader.Member;
            }
            else if (reader.NodeType == XamlNodeType.EndMember)
            {
                frames.Peek().Member = null;
            }
            else if (reader.NodeType == XamlNodeType.Value)
            {
                RecordName(frames.Peek(), reader.Value);
            }
        }
    }

    /// <summary>Gets the declared type registered for a template name.</summary>
    /// <param name="name">The name to resolve.</param>
    /// <returns>The declared XAML type.</returns>
    internal XamlType GetTypeForName(string name) => _namedTypes[name];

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

#nullable disable annotations

    /// <summary>Records only named framework elements in the outer template scope.</summary>
    /// <param name="frame">The current node frame.</param>
    /// <param name="value">The member value.</param>
    private void RecordName(NameFrame frame, object value)
    {
        if (frame.Excluded || frame.Type is null ||
            (frame.Member != XamlLanguage.Name && frame.Member != frame.Type.GetAliasedProperty(XamlLanguage.Name)))
        {
            return;
        }

        var type = frame.Type.UnderlyingType;
        if (!typeof(FrameworkElement).IsAssignableFrom(type) && !typeof(FrameworkContentElement).IsAssignableFrom(type))
        {
            return;
        }

        _namedTypes.Add((string)value, frame.Type);
    }

    /// <summary>Tracks a declared object and its lexical name-scope boundary.</summary>
    /// <param name="type">The declared object type.</param>
    /// <param name="excluded">Whether an ancestor owns a separate name scope.</param>
    private sealed class NameFrame(XamlType type, bool excluded)
    {
        /// <summary>Gets the declared type.</summary>
        internal XamlType Type { get; } = type;

        /// <summary>Gets or sets the current member.</summary>
        internal XamlMember Member { get; set; }

        /// <summary>Gets whether names on this object are excluded.</summary>
        internal bool Excluded { get; } = excluded;

        /// <summary>Gets whether descendants belong to a separate scope.</summary>
        internal bool ExcludesChildren => Excluded || Type?.IsNameScope == true ||
            typeof(ResourceDictionary).IsAssignableFrom(Type?.UnderlyingType) ||
            typeof(Style).IsAssignableFrom(Type?.UnderlyingType) ||
            typeof(FrameworkTemplate).IsAssignableFrom(Type?.UnderlyingType);
    }
}
