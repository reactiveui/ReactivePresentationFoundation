// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/Shared/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws a data grid header in the style of the theme, or as a plain border when a background or border brush is set.</summary>
public sealed partial class DataGridHeaderBorder : Border
{
    /// <summary>Identifies the is hovered dependency property.</summary>
    public static readonly DependencyProperty IsHoveredProperty = DependencyProperty.Register(
        nameof(IsHovered),
        typeof(bool),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the is pressed dependency property.</summary>
    public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
        nameof(IsPressed),
        typeof(bool),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the is clickable dependency property.</summary>
    public static readonly DependencyProperty IsClickableProperty = DependencyProperty.Register(
        nameof(IsClickable),
        typeof(bool),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsArrange));

    /// <summary>Identifies the sort direction dependency property.</summary>
    public static readonly DependencyProperty SortDirectionProperty = DependencyProperty.Register(
        nameof(SortDirection),
        typeof(ListSortDirection?),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the is selected dependency property.</summary>
    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the orientation dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(Orientation.Vertical, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the separator brush dependency property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty = DependencyProperty.Register(
        nameof(SeparatorBrush),
        typeof(Brush),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(null));

    /// <summary>Identifies the separator visibility dependency property.</summary>
    public static readonly DependencyProperty SeparatorVisibilityProperty = DependencyProperty.Register(
        nameof(SeparatorVisibility),
        typeof(Visibility),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(Visibility.Visible));

    /// <summary>The default padding on every side.</summary>
    private const double DefaultPaddingSize = 3;

    /// <summary>The default right padding of a column header, which leaves room for the sort arrow.</summary>
    private const double DefaultColumnRightPadding = 15;

    /// <summary>Initializes static members of the <see cref="DataGridHeaderBorder"/> class.</summary>
    static DataGridHeaderBorder() =>
        SnapsToDevicePixelsProperty.OverrideMetadata(typeof(DataGridHeaderBorder), new FrameworkPropertyMetadata(true));

    /// <summary>Gets or sets a value indicating whether the pointer is over the header.</summary>
    public bool IsHovered
    {
        get => (bool)GetValue(IsHoveredProperty);
        set => SetValue(IsHoveredProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the header is pressed.</summary>
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        set => SetValue(IsPressedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the header responds to hovering and pressing.</summary>
    public bool IsClickable
    {
        get => (bool)GetValue(IsClickableProperty);
        set => SetValue(IsClickableProperty, value);
    }

    /// <summary>Gets or sets the direction the column is sorted in, or null when it is not sorted.</summary>
    public ListSortDirection? SortDirection
    {
        get => (ListSortDirection?)GetValue(SortDirectionProperty);
        set => SetValue(SortDirectionProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the header is selected.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>Gets or sets whether the header is a column header (vertical) or a row header (horizontal).</summary>
    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Gets or sets the brush of the separators between headers.</summary>
    public Brush SeparatorBrush
    {
        get => (Brush)GetValue(SeparatorBrushProperty);
        set => SetValue(SeparatorBrushProperty, value);
    }

    /// <summary>Gets or sets whether the separators between headers are drawn.</summary>
    public Visibility SeparatorVisibility
    {
        get => (Visibility)GetValue(SeparatorVisibilityProperty);
        set => SetValue(SeparatorVisibilityProperty, value);
    }

    /// <summary>Gets a value indicating whether the header is drawn as a plain border because a brush is set.</summary>
    private bool UsesBorderImplementation => Background is not null || BorderBrush is not null;

    /// <summary>Gets the padding the theme uses when none is set, shifted while the header is pressed.</summary>
    private Thickness DefaultPadding
    {
        get
        {
            var padding = ThemeDefaultPadding
                ?? new Thickness(DefaultPaddingSize, DefaultPaddingSize, Orientation == Orientation.Vertical ? DefaultColumnRightPadding : DefaultPaddingSize, DefaultPaddingSize);
            return IsPressed && IsClickable
                ? new(padding.Left + 1, padding.Top + 1, padding.Right - 1, padding.Bottom - 1)
                : padding;
        }
    }

    /// <summary>Gets the padding in effect: the set padding, or the theme default when none is set.</summary>
    private Thickness EffectivePadding => Padding.Equals(default(Thickness)) ? DefaultPadding : Padding;

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        if (UsesBorderImplementation)
        {
            return base.MeasureOverride(constraint);
        }

        if (Child is not { } child)
        {
            return default;
        }

        var padding = EffectivePadding;
        var horizontal = padding.Left + padding.Right;
        var vertical = padding.Top + padding.Bottom;
        child.Measure(new(
            double.IsInfinity(constraint.Width) ? constraint.Width : Math.Max(0, constraint.Width - horizontal),
            double.IsInfinity(constraint.Height) ? constraint.Height : Math.Max(0, constraint.Height - vertical)));
        var desired = child.DesiredSize;
        return new(desired.Width + horizontal, desired.Height + vertical);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (UsesBorderImplementation)
        {
            return base.ArrangeOverride(finalSize);
        }

        if (Child is not { } child)
        {
            return finalSize;
        }

        var padding = EffectivePadding;
        child.Arrange(new(
            padding.Left,
            padding.Top,
            Math.Max(0, finalSize.Width - padding.Left - padding.Right),
            Math.Max(0, finalSize.Height - padding.Top - padding.Bottom)));
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (UsesBorderImplementation)
        {
            base.OnRender(drawingContext);
            return;
        }

        RenderTheme(drawingContext);
    }
}
