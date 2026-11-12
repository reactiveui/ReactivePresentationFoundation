// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Represents the data grid header border.</summary>
public sealed class DataGridHeaderBorder : Border
{
    /// <summary>Identifies the is clickable dependency property.</summary>
    public static readonly DependencyProperty IsClickableProperty = DependencyProperty.Register(nameof(IsClickable), typeof(bool), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the is hovered dependency property.</summary>
    public static readonly DependencyProperty IsHoveredProperty = DependencyProperty.Register(nameof(IsHovered), typeof(bool), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the is pressed dependency property.</summary>
    public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(nameof(IsPressed), typeof(bool), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the is selected dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the orientation dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the separator brush dependency property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty = DependencyProperty.Register(nameof(SeparatorBrush), typeof(Brush), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the separator visibility dependency property.</summary>
    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register(nameof(SeparatorVisibility), typeof(Visibility), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the sort direction dependency property.</summary>
    public static readonly DependencyProperty SortDirectionProperty = DependencyProperty.Register(nameof(SortDirection), typeof(ListSortDirection?), typeof(DataGridHeaderBorder));

    /// <summary>Identifies the theme color dependency property.</summary>
    public static readonly DependencyProperty ThemeColorProperty = DependencyProperty.Register(nameof(ThemeColor), typeof(ThemeColor), typeof(DataGridHeaderBorder));

    /// <summary>Gets or sets a value indicating whether is clickable applies.</summary>
    public bool IsClickable
    {
        get => (bool)GetValue(IsClickableProperty);
        set => SetValue(IsClickableProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is hovered applies.</summary>
    public bool IsHovered
    {
        get => (bool)GetValue(IsHoveredProperty);
        set => SetValue(IsHoveredProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is pressed applies.</summary>
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        set => SetValue(IsPressedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is selected applies.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>Gets or sets the orientation.</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the separator brush.</summary>
    public Brush SeparatorBrush
    {
        get => (Brush)GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    /// <summary>Gets or sets the separator visibility.</summary>
    public Visibility SeparatorVisibility
    {
        get => (Visibility)GetValue(SeparatorVisibilityProperty);
        set => SetValue(SeparatorVisibilityProperty, value);
    }

    /// <summary>Gets or sets the sort direction.</summary>
    public ListSortDirection? SortDirection
    {
        get => (ListSortDirection?)GetValue(SortDirectionProperty);
        set => SetValue(SortDirectionProperty, value);
    }

    /// <summary>Gets or sets the theme color.</summary>
    public ThemeColor ThemeColor
    {
        get => (ThemeColor)GetValue(ThemeColorProperty);
        set => SetValue(ThemeColorProperty, value);
    }
}
