// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows;

#nullable disable annotations

/// <summary>Runs its actions when a routed event reaches the element that the trigger applies to.</summary>
[ContentProperty("Actions")]
public class EventTrigger : TriggerBase, IAddChild
{
    /// <summary>The canonical diagnostic for a child that is not a trigger action.</summary>
    private const string InvalidChildMessage = "Only TriggerAction objects can be children of an EventTrigger.";

    /// <summary>The canonical diagnostic for text content, which an event trigger does not accept.</summary>
    private const string TextMessage = "An EventTrigger does not accept text content.";

    /// <summary>Stores the actions that run when the event occurs.</summary>
    private readonly TriggerActionCollection _actions = new();

    /// <summary>Initializes a new instance of the <see cref="EventTrigger"/> class.</summary>
    public EventTrigger()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EventTrigger"/> class for a routed event.</summary>
    /// <param name="routedEvent">The routed event that starts the actions.</param>
    public EventTrigger(RoutedEvent routedEvent) => RoutedEvent = routedEvent;

    /// <summary>Gets the actions that run when the event occurs.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TriggerActionCollection Actions => _actions;

    /// <summary>Gets or sets the routed event that starts the actions.</summary>
    public RoutedEvent RoutedEvent
    {
        get;
        set
        {
            CheckMutable();
            field = value;
        }
    }

    /// <summary>Gets or sets the name of the element that raises the event, or null for the trigger's own element.</summary>
    [DefaultValue(null)]
    public string SourceName
    {
        get;
        set
        {
            CheckMutable();
            field = value;
        }
    }

    /// <summary>Determines whether the actions should be serialized.</summary>
    /// <returns>Whether at least one action is present.</returns>
    public bool ShouldSerializeActions() => _actions.Count > 0;

    /// <summary>Runs every action in order against the element that owns the trigger.</summary>
    /// <param name="owner">The element that owns the trigger.</param>
    internal void InvokeActions(DependencyObject owner)
    {
        for (var index = 0; index < _actions.Count; index++)
        {
            if (owner is FrameworkContentElement content)
            {
                _actions[index].InvokeForContent(content);
            }
            else if (owner is FrameworkElement element)
            {
                _actions[index].Invoke(element);
            }
        }
    }

    /// <summary>Adds a child element from markup.</summary>
    /// <param name="value">The child, which must be a trigger action.</param>
    protected virtual void AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not TriggerAction action)
        {
            throw new ArgumentException(InvalidChildMessage, nameof(value));
        }

        Actions.Add(action);
    }

    /// <summary>Adds text from markup, which only whitespace is allowed to be.</summary>
    /// <param name="text">The text.</param>
    protected virtual void AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new InvalidOperationException(TextMessage);
    }

    /// <summary>Adds a child element from markup.</summary>
    /// <param name="value">The child.</param>
    void IAddChild.AddChild(object value) => AddChild(value);

    /// <summary>Adds text from markup.</summary>
    /// <param name="text">The text.</param>
    void IAddChild.AddText(string text) => AddText(text);
}

#nullable restore annotations
