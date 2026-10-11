// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Primitives;

/// <summary>Hosts one content item inside a status bar.</summary>
public class StatusBarItem : ContentControl
{
    /// <summary>Initializes the default style key, the tab stop and the offscreen behavior of status bar items.</summary>
    static StatusBarItem()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(StatusBarItem), new FrameworkPropertyMetadata(typeof(StatusBarItem)));
        IsTabStopProperty.OverrideMetadata(typeof(StatusBarItem), new FrameworkPropertyMetadata(false));
        AutomationProperties.IsOffscreenBehaviorProperty.OverrideMetadata(typeof(StatusBarItem), new FrameworkPropertyMetadata(IsOffscreenBehavior.FromClip));
    }

    /// <summary>Creates the automation peer for the status bar item.</summary>
    /// <returns>The automation peer, or null when none is supplied.</returns>
    protected override AutomationPeer? OnCreateAutomationPeer() => new StatusBarItemAutomationPeer(this);
}
