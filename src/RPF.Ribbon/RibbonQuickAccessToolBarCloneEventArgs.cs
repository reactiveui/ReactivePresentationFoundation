// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonQuickAccessToolBarCloneEventArgs.cs.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Provides the data of the event that asks for the copy of a control that is added to the quick access toolbar.</summary>
public class RibbonQuickAccessToolBarCloneEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="RibbonQuickAccessToolBarCloneEventArgs"/> class.</summary>
    /// <param name="targetElement">The control to copy.</param>
    public RibbonQuickAccessToolBarCloneEventArgs(UIElement targetElement)
    {
        InstanceToBeCloned = targetElement;
        RoutedEvent = RibbonQuickAccessToolBar.CloneEvent;
    }

    /// <summary>Gets the control to copy.</summary>
    public UIElement InstanceToBeCloned { get; }

    /// <summary>Gets or sets the copy a handler made.</summary>
    public UIElement CloneInstance { get; set; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) =>
        ((RibbonQuickAccessToolBarCloneEventHandler)genericHandler)(genericTarget, this);
}
