// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Parity members for group styles.</summary>
public partial class GroupStyle
{
    /// <summary>Gets the panel template used to lay out group containers by default.</summary>
    public static readonly ItemsPanelTemplate DefaultGroupPanel = new(new FrameworkElementFactory(typeof(StackPanel)));

    /// <summary>Gets or sets the number of alternating group containers.</summary>
    [DefaultValue(0)]
    public int AlternationCount
    {
        get;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(AlternationCount)));
        }
    }

    /// <summary>Gets or sets the panel template that lays out the items of a group.</summary>
    public ItemsPanelTemplate? Panel
    {
        get => field ?? DefaultGroupPanel;
        set
        {
            field = value;
            OnPropertyChanged(new(nameof(Panel)));
        }
    }
}
