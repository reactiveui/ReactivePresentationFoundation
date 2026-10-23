// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exposes a dependency property whose name collides with a CLR event.</summary>
public sealed class SchemaDpCollisionTarget : UIElement
{
    /// <summary>The dependency property registered with the colliding member name.</summary>
    public static readonly DependencyProperty ClashProperty = DependencyProperty.Register(
        nameof(Clash),
        typeof(string),
        typeof(SchemaDpCollisionTarget));

    /// <summary>Occurs under the dependency property's name; accessors must never be invoked.</summary>
    public event EventHandler Clash
    {
        add => throw new InvalidOperationException("The collision event accessor must not be invoked.");
        remove => throw new InvalidOperationException("The collision event accessor must not be invoked.");
    }
}
