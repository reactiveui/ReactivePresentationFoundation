// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon contextual tab group items control.</summary>
public class RibbonContextualTabGroupItemsControl : ItemsControl
{
    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonContextualTabGroupItemsControl), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonContextualTabGroupItemsControl"/> class.</summary>
    static RibbonContextualTabGroupItemsControl()
    {
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextualTabGroupItemsControlAutomationPeer(this);
}
