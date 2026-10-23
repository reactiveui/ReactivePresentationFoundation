// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf FrameworkElementFactory.cs at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable
using System.Text;
using System.Windows.Data;
using System.Windows.Media.Media3D;

namespace System.Windows;

/// <summary>Describes an element or text node instantiated by a framework template.</summary>
[Localizability(LocalizationCategory.NeverLocalize)]
public partial class FrameworkElementFactory
{
    /// <summary>The diagnostic shared by all mutation entry points.</summary>
    private const string SealedMessage = "After a 'FrameworkElementFactory' is in use (sealed), it cannot be modified.";

    /// <summary>The diagnostic shared by incompatible text and child mutations.</summary>
    private const string TextMessage = "FrameworkElementFactory cannot contain both Text and object children.";

    /// <summary>The reserved prefix for framework-generated child identifiers.</summary>
    private const string GeneratedNamePrefix = "~ChildID";

    /// <summary>The source-compatible missing content receiver diagnostic.</summary>
    private static readonly CompositeFormat ContentMessage = CompositeFormat.Parse("'{0}' type must implement IAddChild to be used in FrameworkElementFactory AppendChild.");

    /// <summary>The last assignment retained for each dependency property.</summary>
    private readonly List<KeyValuePair<DependencyProperty, FactoryValue>> _values = new();

    /// <summary>Synchronizes live property occurrence updates and sealing callbacks.</summary>
    private readonly object _synchronized = new();

    /// <summary>The ordered routed-event handler occurrences.</summary>
    private readonly List<FactoryHandler> _handlers = new();

    /// <summary>The type constructed for an element node.</summary>
    private Type _type;

    /// <summary>The optional text consumed by the parent content receiver.</summary>
    private string _text;

    /// <summary>The explicit name registered in each instantiated template scope.</summary>
    private string _name;

    /// <summary>The parent in the immutable-after-sealing definition graph.</summary>
    private FrameworkElementFactory _parent;

    /// <summary>The first child in insertion order.</summary>
    private FrameworkElementFactory _firstChild;

    /// <summary>The last child used to append without traversing siblings.</summary>
    private FrameworkElementFactory _lastChild;

    /// <summary>The next factory owned by the same parent.</summary>
    private FrameworkElementFactory _nextSibling;

    /// <summary>Whether this definition has completed graph sealing.</summary>
    private bool _sealed;

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactory"/> class.</summary>
    public FrameworkElementFactory()
        : this(null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactory"/> class.</summary>
    /// <param name="type">The element, content element, or three-dimensional visual type.</param>
    public FrameworkElementFactory(Type type)
        : this(type, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactory"/> class.</summary>
    /// <param name="text">The text supplied to the content receiver.</param>
    public FrameworkElementFactory(string text)
        : this(null, null) => Text = text;

    /// <summary>Initializes a new instance of the <see cref="FrameworkElementFactory"/> class.</summary>
    /// <param name="type">The type to instantiate.</param>
    /// <param name="name">The template child identifier.</param>
    public FrameworkElementFactory(Type type, string name)
    {
        Type = type;
        Name = name;
    }

    /// <summary>Gets or sets the type instantiated by this factory.</summary>
    public Type Type
    {
        get => _type;
        set
        {
            CheckMutable();
            if (_text is not null)
            {
                throw new InvalidOperationException(TextMessage);
            }

            if (value is not null && !typeof(FrameworkElement).IsAssignableFrom(value) &&
                !typeof(FrameworkContentElement).IsAssignableFrom(value) && !typeof(Visual3D).IsAssignableFrom(value))
            {
                throw new ArgumentException($"'{value.Name}' type must derive from FrameworkElement, FrameworkContentElement, or Visual3D.");
            }

            _type = value;
        }
    }

    /// <summary>Gets or sets the text supplied to the parent content receiver.</summary>
    public string Text
    {
        get => _text;
        set
        {
            CheckMutable();
            if (_firstChild is not null)
            {
                throw new InvalidOperationException(TextMessage);
            }

            ArgumentNullException.ThrowIfNull(value);
            _text = value;
        }
    }

    /// <summary>Gets or sets this factory's explicit template child name.</summary>
    public string Name
    {
        get => _name;
        set
        {
            CheckMutable();
            if (value is { Length: 0 })
            {
                throw new ArgumentException("Name cannot be an empty string.");
            }

            _name = value;
        }
    }

    /// <summary>Gets whether the factory graph has been sealed.</summary>
    public bool IsSealed => _sealed;

    /// <summary>Gets the parent factory.</summary>
    public FrameworkElementFactory Parent => _parent;

    /// <summary>Gets the first child factory.</summary>
    public FrameworkElementFactory FirstChild => _firstChild;

    /// <summary>Gets the next factory owned by the same parent.</summary>
    public FrameworkElementFactory NextSibling => _nextSibling;

    /// <summary>Appends one unparented factory to this definition.</summary>
    /// <param name="child">The child factory.</param>
    public void AppendChild(FrameworkElementFactory child)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(child);
        if (child._parent is not null)
        {
            throw new ArgumentException("FrameworkElementFactory is already parented.");
        }

        if (_text is not null)
        {
            throw new InvalidOperationException(TextMessage);
        }

        if (_lastChild is null)
        {
            _firstChild = child;
        }
        else
        {
            _lastChild._nextSibling = child;
        }

        _lastChild = child;
        child._parent = this;
    }

    /// <summary>Stores a value to assign to each new instance.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="value">The value or markup extension.</param>
    public void SetValue(DependencyProperty dp, object value)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(dp);
        ValidatePropertyValue(dp, value);
        UpdatePropertyValue(dp, value switch
        {
            ResourceReferenceExpression resource => new(resource.ResourceKey, true),
            DynamicResourceExtension { ResourceKey: not null } resource => new(resource.ResourceKey, true),
            _ => new(value, false),
        });
    }

    /// <summary>Stores a binding definition used to create a separate expression per instance.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="binding">The binding definition.</param>
    public void SetBinding(DependencyProperty dp, BindingBase binding) => SetValue(dp, binding);

    /// <summary>Stores a resource key resolved separately for each new instance.</summary>
    /// <param name="dp">The dependency property.</param>
    /// <param name="name">The resource key.</param>
    public void SetResourceReference(DependencyProperty dp, object name)
    {
        CheckMutable();
        ArgumentNullException.ThrowIfNull(dp);
        UpdatePropertyValue(dp, new(name, true));
    }

    /// <summary>Stores an event handler that ignores already-handled routed events.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The event handler.</param>
    public void AddHandler(RoutedEvent routedEvent, Delegate handler) => AddHandler(routedEvent, handler, false);

    /// <summary>Stores one event handler occurrence for each new instance.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The event handler.</param>
    /// <param name="handledEventsToo">Whether to invoke the handler for handled events.</param>
    public void AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
    {
        CheckMutable();
        ValidateHandler(routedEvent, handler);
        _handlers.Add(new(routedEvent, handler, handledEventsToo));
    }

    /// <summary>Removes the first matching event handler occurrence.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The event handler.</param>
    public void RemoveHandler(RoutedEvent routedEvent, Delegate handler)
    {
        CheckMutable();
        ValidateHandler(routedEvent, handler);
        for (var index = 0; index < _handlers.Count; index++)
        {
            var item = _handlers[index];
            if (ReferenceEquals(item.Event, routedEvent) && item.Handler == handler)
            {
                _handlers.RemoveAt(index);
                return;
            }
        }
    }

    /// <summary>Validates canonical event arguments without requiring a target instance.</summary>
    /// <param name="routedEvent">The event definition.</param>
    /// <param name="handler">The proposed handler.</param>
    private static void ValidateHandler(RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        if (handler.GetType() == routedEvent.HandlerType)
        {
            return;
        }

        throw new ArgumentException("Handler type is not valid.");
    }

    /// <summary>Replaces a property's existing occurrence or appends a new one in source order.</summary>
    /// <param name="property">The assigned property.</param>
    /// <param name="value">The retained value definition.</param>
    private void UpdatePropertyValue(DependencyProperty property, FactoryValue value)
    {
        lock (_synchronized)
        {
            for (var index = 0; index < _values.Count; index++)
            {
                if (_values[index].Key == property)
                {
                    _values[index] = new(property, value);
                    return;
                }
            }

            _values.Add(new(property, value));
        }
    }

    /// <summary>Rejects definition mutations after this node is sealed.</summary>
    private void CheckMutable()
    {
        if (!_sealed)
        {
            return;
        }

        throw new InvalidOperationException(SealedMessage);
    }

    /// <summary>Retains a property value or a resource key without a target-owned expression.</summary>
    /// <param name="Value">The value or resource key.</param>
    /// <param name="IsResource">Whether the value is a resource key.</param>
    private readonly record struct FactoryValue(object Value, bool IsResource);

    /// <summary>Retains the event registration order and handled-event policy.</summary>
    /// <param name="Event">The event definition.</param>
    /// <param name="Handler">The handler occurrence.</param>
    /// <param name="HandledEventsToo">The handled-event policy.</param>
    private readonly record struct FactoryHandler(RoutedEvent Event, Delegate Handler, bool HandledEventsToo);
}
