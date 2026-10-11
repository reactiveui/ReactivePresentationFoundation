// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Displays a horizontal desktop menu with retained nested submenu containers.</summary>
public partial class Menu : Primitives.MenuBase
{
    /// <summary>Initializes static members of the <see cref="Menu"/> class.</summary>
    static Menu()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Menu), new FrameworkPropertyMetadata(typeof(Menu)));

        // As in WPF, the items of a menu wrap to further rows when they do not fit in one.
        var template = new ItemsPanelTemplate { StandaloneFactory = static () => new WrapPanel() };
        template.Seal();
        ItemsPanelProperty.OverrideMetadata(typeof(Menu), new FrameworkPropertyMetadata(template));
        EventManager.RegisterClassHandler(typeof(Menu), AccessKeyManager.AccessKeyPressedEvent, new AccessKeyPressedEventHandler(OnAccessKeyPressed));
    }

    /// <summary>Initializes a new instance of the <see cref="Menu"/> class.</summary>
    public Menu() => ItemPresentation.Orientation = Orientation.Horizontal;

    /// <summary>Creates the automation peer for this menu.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.MenuAutomationPeer(this);
}
