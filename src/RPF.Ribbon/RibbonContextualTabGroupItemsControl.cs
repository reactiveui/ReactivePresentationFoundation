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

    /// <summary>Gets or sets the panel that hosts the group headers. Its owner is not ported yet.</summary>
    internal Panel InternalItemsHost { get; set; }

    /// <summary>Gets or sets a value indicating whether the group headers are collapsed. Its owner is not ported yet.</summary>
    internal bool ForceCollapse { get; set; }

    /// <summary>Finds the group with a header. Its owner is not ported yet.</summary>
    /// <param name="header">The header.</param>
    /// <returns>The group; null when there is none.</returns>
    internal RibbonContextualTabGroup FindHeader(object header)
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(i) is RibbonContextualTabGroup group && Equals(group.Header, header))
            {
                return group;
            }
        }

        return null;
    }

    /// <summary>Responds to the create automation peer notification.</summary>
    /// <returns>The automation peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new RibbonContextualTabGroupItemsControlAutomationPeer(this);
}
