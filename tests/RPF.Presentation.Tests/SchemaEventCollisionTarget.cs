// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exposes a routed event whose name collides with a CLR property.</summary>
public sealed class SchemaEventCollisionTarget : UIElement
{
    /// <summary>The routed event registered with the colliding member name.</summary>
    public static readonly RoutedEvent ClashEvent = EventManager.RegisterRoutedEvent(
        nameof(Clash),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(SchemaEventCollisionTarget));

    /// <summary>Gets or sets the CLR property under the routed event name.</summary>
    public string Clash { get; set; } = string.Empty;
}
