// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays a checked indicator beside toggleable content; the indicator comes from the theme template.</summary>
public partial class CheckBox : Primitives.ToggleButton
{
    /// <summary>Selects the theme style of the check box by its type, as WPF does.</summary>
    static CheckBox() => DefaultStyleKeyProperty.OverrideMetadata(typeof(CheckBox), new FrameworkPropertyMetadata(typeof(CheckBox)));

    /// <summary>Creates the automation peer for this check box.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.CheckBoxAutomationPeer(this);
}
