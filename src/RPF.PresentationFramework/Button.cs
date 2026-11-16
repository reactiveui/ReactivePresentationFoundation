// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides button behavior.</summary>
public partial class Button : Primitives.ButtonBase
{
    /// <summary>Selects the theme style of the button by its type, as WPF does.</summary>
    static Button() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Button), new FrameworkPropertyMetadata(typeof(Button)));

    /// <summary>Creates the automation peer for this button.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ButtonAutomationPeer(this);
}
