// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <summary>Represents the ribbon application split menu item.</summary>
[SuppressMessage("Design", "SST2318", Justification = "Each method raises the routed event carried by its own event data.")]
public class RibbonApplicationSplitMenuItem : RibbonSplitMenuItem
{
    /// <summary>Identifies the level dependency property.</summary>
    public static readonly DependencyProperty LevelProperty;

    /// <summary>Stores the key that writes the level dependency property.</summary>
    private static readonly DependencyPropertyKey LevelPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(Level), typeof(RibbonApplicationMenuItemLevel), typeof(RibbonApplicationSplitMenuItem), new(default(RibbonApplicationMenuItemLevel)));

    /// <summary>Initializes static members of the <see cref="RibbonApplicationSplitMenuItem"/> class.</summary>
    static RibbonApplicationSplitMenuItem()
    {
        LevelProperty = LevelPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the level.</summary>
    public RibbonApplicationMenuItemLevel Level
    {
        get => (RibbonApplicationMenuItemLevel)GetValue(LevelProperty);
    }
}
