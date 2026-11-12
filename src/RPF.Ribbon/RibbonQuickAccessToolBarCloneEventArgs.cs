// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon quick access tool bar clone event args.</summary>
public class RibbonQuickAccessToolBarCloneEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="RibbonQuickAccessToolBarCloneEventArgs"/> class.</summary>
    /// <param name="targetElement">The target element.</param>
    public RibbonQuickAccessToolBarCloneEventArgs(UIElement targetElement)
    {
    }

    /// <summary>Gets or sets the clone instance.</summary>
    public UIElement CloneInstance { get; set; }

    /// <summary>Gets the instance to be cloned.</summary>
    public UIElement InstanceToBeCloned { get; } = new();
}
