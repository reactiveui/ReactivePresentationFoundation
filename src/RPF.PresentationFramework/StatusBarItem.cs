// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

/// <summary>Hosts one content item inside a status bar.</summary>
public class StatusBarItem : ContentControl
{
    /// <summary>Initializes status bar item defaults.</summary>
    static StatusBarItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(StatusBarItem), new FrameworkPropertyMetadata(typeof(StatusBarItem)));
        FocusableProperty.OverrideMetadata(typeof(StatusBarItem), new FrameworkPropertyMetadata(false));
    }

    /// <summary>Creates the automation peer for the status bar item.</summary>
    /// <returns>The automation peer, or null when none is supplied.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new StatusBarItemAutomationPeer(this);
}
