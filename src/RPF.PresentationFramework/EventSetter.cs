// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Attaches an event handler to a styled element for as long as the style is applied.</summary>
public class EventSetter : SetterBase
{
    /// <summary>Initializes a new instance of the <see cref="EventSetter"/> class.</summary>
    public EventSetter()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EventSetter"/> class.</summary>
    /// <param name="routedEvent">The routed event to handle.</param>
    /// <param name="handler">The handler attached for the routed event.</param>
    public EventSetter(RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(routedEvent);
        ArgumentNullException.ThrowIfNull(handler);
        Event = routedEvent;
        Handler = handler;
    }

    /// <summary>Gets or sets the routed event handled by the setter.</summary>
    [DefaultValue(null)]
    public RoutedEvent Event
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = null!;

    /// <summary>Gets or sets the handler attached to the styled element.</summary>
    [DefaultValue(null)]
    [TypeConverter(typeof(Markup.EventSetterHandlerConverter))]
    public Delegate Handler
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    } = null!;

    /// <summary>Gets or sets whether the handler also receives events that were already handled.</summary>
    public bool HandledEventsToo
    {
        get;
        set
        {
            CheckSealed();
            field = value;
            ResourceDictionary.AdvanceVersion();
        }
    }

    /// <summary>Validates the routed event and handler before the setter becomes immutable.</summary>
    internal override void ValidateSeal()
    {
        var routedEvent = Event ?? throw new ArgumentException("Must have non-null value for 'EventSetter.Event'.");
        var handler = Handler ?? throw new ArgumentException("Must have non-null value for 'EventSetter.Handler'.");
        ValidateHandlerType(routedEvent, handler);
    }

    /// <summary>Rejects a handler whose delegate type cannot be attached for the routed event.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to attach.</param>
    private static void ValidateHandlerType(RoutedEvent routedEvent, Delegate handler)
    {
        if (routedEvent.HandlerType.IsInstanceOfType(handler))
        {
            return;
        }

        throw new ArgumentException("The EventSetter handler type does not match the routed event.");
    }
}
