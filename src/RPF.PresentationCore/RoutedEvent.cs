// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides routed event behavior.</summary>
/// <param name = "name">The name value.</param>
/// <param name="routingStrategy">The event routing strategy.</param>
[System.ComponentModel.TypeConverter("System.Windows.Markup.RoutedEventConverter, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
[System.Windows.Markup.ValueSerializer("System.Windows.Markup.RoutedEventValueSerializer, PresentationFramework, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35, Custom=null")]
public sealed class RoutedEvent(string name, RoutingStrategy routingStrategy = RoutingStrategy.Bubble)
{
    /// <summary>Initializes a new instance of the <see cref="RoutedEvent"/> class.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="routingStrategy">The routing strategy.</param>
    /// <param name="handlerType">The event's delegate type.</param>
    /// <param name="ownerType">The original registered owner type.</param>
    internal RoutedEvent(string name, RoutingStrategy routingStrategy, Type handlerType, Type ownerType)
        : this(name, routingStrategy)
    {
        HandlerType = handlerType;
        OwnerType = ownerType;
    }

    /// <summary>Gets the name.</summary>
#nullable disable annotations
    public string Name { get; } = name;
#nullable restore annotations

    /// <summary>Gets how this event is delivered through the visual tree.</summary>
    public RoutingStrategy RoutingStrategy { get; } = routingStrategy;

    /// <summary>Gets the registered handler type, or null for a synthetic event created directly.</summary>
#nullable disable annotations
    public Type HandlerType { get; }
#nullable restore annotations

    /// <summary>Gets the original registered owner type, or null for a synthetic event created directly.</summary>
#nullable disable annotations
    public Type OwnerType { get; }
#nullable restore annotations

    /// <summary>Associates an additional owner with this registered event.</summary>
    /// <param name="ownerType">The additional owner class type.</param>
    /// <returns>This event identifier.</returns>
#nullable disable annotations
    public RoutedEvent AddOwner(Type ownerType)
#nullable restore annotations
    {
        EventManager.AddOwner(this, ownerType);
        return this;
    }

    /// <summary>Returns the identifying name of this event.</summary>
    /// <returns>The event name.</returns>
#nullable disable annotations
    public override string ToString() => Name;
#nullable restore annotations
}
