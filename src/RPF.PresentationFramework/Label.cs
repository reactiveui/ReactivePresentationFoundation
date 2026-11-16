// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Displays descriptive content.</summary>
public partial class Label : ContentControl
{
    /// <summary>Initializes the default label text brush.</summary>
    static Label()
    {
        FocusableProperty.OverrideMetadata(typeof(Label), new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(typeof(Label), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));
        DefaultControlStyle.Register(typeof(Label), Brushes.Black);
    }

    /// <summary>Creates the automation peer for this label.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.LabelAutomationPeer(this);
}
