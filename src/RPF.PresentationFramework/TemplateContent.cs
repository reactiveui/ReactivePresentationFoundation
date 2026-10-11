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
    internal DependencyObject? LoadContent() => LoadOwnedContent(null);

    /// <summary>Constructs a dependency-object tree with optional template ownership.</summary>
    /// <param name="initialize">Optional initialization for nodes in this template's own scope.</param>
    /// <returns>The constructed root, or null for an empty or null node stream.</returns>
    internal DependencyObject? LoadOwnedContent(Action<DependencyObject>? initialize)
    {
        var settings = new XamlObjectWriterSettings(_parentSettings)
        {
            RootObjectInstance = null,
            ExternalNameScope = null,
            RegisterNamesOnExternalNamescope = false,
        };

        // A nested deferred template may have captured the enclosing replay's settings.
        // Its own load must not reuse the enclosing template's owner callback.
        var previous = settings.AfterBeginInitHandler;
        if (previous?.Target is ReplayInitialization enclosing)
        {
            previous = enclosing.Previous;
        }

        var previousSetValue = settings.XamlSetValueHandler;
        if (previousSetValue?.Target is ReplayInitialization enclosingValues)
        {
            previousSetValue = enclosingValues.PreviousSetValue;
        }

        var replay = initialize is null ? null : new ReplayInitialization(initialize, previous, previousSetValue);
        settings.AfterBeginInitHandler = replay is null ? previous : replay.OnAfterBeginInit;
        settings.XamlSetValueHandler = replay is null ? previousSetValue : replay.OnSetValue;
        using var reader = _nodes.GetReader();

        // Transform closes the writer on success. A failed writer must not retry
        // incomplete initialization callbacks during disposal and replace the cause.
        var writer = _factory.GetXamlObjectWriter(settings);

        try
        {
            if (replay is null)
            {
                XamlServices.Transform(reader, writer);
            }
            else
            {
                TransformOwnedContent(reader, writer, replay);
            }

            return (DependencyObject?)writer.Result;
        }
        catch (Exception exception) when (PresentationXamlErrors.IsCritical(exception) || !PresentationXamlErrors.ShouldRewrap(exception, null))
        {
            throw;
        }
        catch (Exception exception)
        {
            throw PresentationXamlErrors.Wrap(exception, reader as IXamlLineInfo, null);
        }
    }

    /// <summary>Copies owned content while retaining line information and lexical scope.</summary>
    /// <param name="reader">The retained node reader.</param>
    /// <param name="writer">The instance writer.</param>
    /// <param name="replay">The owner initialization tracker.</param>
    private static void TransformOwnedContent(System.Xaml.XamlReader reader, XamlObjectWriter writer, ReplayInitialization replay)
    {
        var lineInfo = reader as IXamlLineInfo;
        var passLineInfo = lineInfo?.HasLineInfo == true && writer.ShouldProvideLineInfo;
        while (reader.Read())
        {
            if (passLineInfo && lineInfo!.LineNumber != 0)
            {
                writer.SetLineInfo(lineInfo.LineNumber, lineInfo.LinePosition);
            }

            replay.WriteNode(reader, writer);
        }

        writer.Close();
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

#nullable enable annotations

    /// <summary>Tracks lexical name scopes while replaying an owned template instance.</summary>
    /// <param name="initialize">The owner callback.</param>
    /// <param name="previous">The callback inherited from the enclosing writer.</param>
    /// <param name="previousSetValue">The assignment callback inherited from the enclosing writer.</param>
    private sealed class ReplayInitialization(
        Action<DependencyObject> initialize,
        EventHandler<XamlObjectEventArgs>? previous,
        EventHandler<XamlSetValueEventArgs>? previousSetValue)
    {
        /// <summary>The active object frames, including existing collection objects.</summary>
        private readonly Stack<NameFrame> _frames = new();

        /// <summary>Gets the callback that preceded owner initialization.</summary>
        internal EventHandler<XamlObjectEventArgs>? Previous { get; } = previous;

        /// <summary>Gets the assignment callback preceding this owned replay.</summary>
        internal EventHandler<XamlSetValueEventArgs>? PreviousSetValue { get; } = previousSetValue;

        /// <summary>Initializes only elements in this template's own name scope.</summary>
        /// <param name="sender">The writer raising the callback.</param>
        /// <param name="args">The instance beginning initialization.</param>
        internal void OnAfterBeginInit(object? sender, XamlObjectEventArgs args)
        {
            Previous?.Invoke(sender, args);
            if (_frames.Count == 0 || _frames.Peek().Excluded || args.Instance is not DependencyObject instance)
            {
                return;
            }

            initialize(instance);
        }

        /// <summary>Preserves template-defined data context beneath later local assignments.</summary>
        /// <param name="sender">The actual object receiving the member.</param>
        /// <param name="args">The converted member assignment.</param>
        internal void OnSetValue(object? sender, XamlSetValueEventArgs args)
        {
            PreviousSetValue?.Invoke(sender, args);
            if (args.Handled || _frames.Count == 0 || _frames.Peek().Excluded ||
                sender is not FrameworkElement { RawTemplatedParent: not null } element ||
                args.Member is not Baml2006.WpfXamlMember { DependencyProperty: { } property } || property != FrameworkElement.DataContextProperty)
            {
                return;
            }

            if (args.Value is Data.BindingBase binding)
            {
                _ = element.SetTemplateBinding(property, binding);
            }
            else
            {
                element.SetTemplateValue(property, args.Value);
            }

            args.Handled = true;
        }

        /// <summary>Forwards one node while keeping the lexical scope visible to callbacks.</summary>
        /// <param name="reader">The retained node reader.</param>
        /// <param name="writer">The instance writer.</param>
        internal void WriteNode(System.Xaml.XamlReader reader, XamlObjectWriter writer)
        {
            if (reader.NodeType == XamlNodeType.StartMember)
            {
                _frames.Peek().Member = reader.Member;
            }

            writer.WriteNode(reader);
            if (reader.NodeType == XamlNodeType.StartObject)
            {
                _frames.Push(new(reader.Type, _frames.Count > 0 && _frames.Peek().ExcludesChildren));
            }
            else if (reader.NodeType == XamlNodeType.GetObject)
            {
                _frames.Push(new(_frames.Peek().Member?.Type, _frames.Peek().ExcludesChildren));
            }
            else if (reader.NodeType == XamlNodeType.EndObject)
            {
                _ = _frames.Pop();
            }
            else if (reader.NodeType == XamlNodeType.EndMember)
            {
                _frames.Peek().Member = null;
            }
        }
    }
}
