// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Ribbon.Primitives;

#nullable disable annotations

/// <summary>Represents the ribbon contextual tab groups panel.</summary>
public class RibbonContextualTabGroupsPanel : Panel
{
    /// <summary>Identifies the ribbon dependency property.</summary>
    public static readonly DependencyProperty RibbonProperty;

    /// <summary>Stores the key that writes the ribbon dependency property.</summary>
    private static readonly DependencyPropertyKey RibbonPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Ribbon), typeof(Ribbon), typeof(RibbonContextualTabGroupsPanel), new(default(Ribbon)));

    /// <summary>Initializes static members of the <see cref="RibbonContextualTabGroupsPanel"/> class.</summary>
    static RibbonContextualTabGroupsPanel()
    {
        RibbonProperty = RibbonPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the ribbon.</summary>
    public Ribbon Ribbon
    {
        get => (Ribbon)GetValue(RibbonProperty);
    }

    /// <summary>Gets or sets a value indicating whether the panel of the tab headers waits for this panel to be measured. Its owner is not ported yet.</summary>
    internal bool WaitingForMeasure { get; set; }
}
