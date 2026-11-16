// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Controls.Primitives;

/// <summary>Represents the header of one <see cref="DataGridColumn"/>.</summary>
/// <remarks>RPF has no XAML default theme, so the header draws its own background and separator in code. Header drag-reordering and resizing are not available.</remarks>
public class DataGridColumnHeader : ButtonBase
{
    /// <summary>Identifies the <see cref="CanUserSort"/> property.</summary>
    public static readonly DependencyProperty CanUserSortProperty;

    /// <summary>Identifies the <see cref="DisplayIndex"/> property.</summary>
    public static readonly DependencyProperty DisplayIndexProperty;

    /// <summary>Identifies the <see cref="IsFrozen"/> property.</summary>
    public static readonly DependencyProperty IsFrozenProperty;

    /// <summary>Identifies the <see cref="SeparatorBrush"/> property.</summary>
    public static readonly DependencyProperty SeparatorBrushProperty =
        DependencyProperty.Register(nameof(SeparatorBrush), typeof(Brush), typeof(DataGridColumnHeader), new(null));

    /// <summary>Identifies the <see cref="SeparatorVisibility"/> property.</summary>
    public static readonly DependencyProperty SeparatorVisibilityProperty =
        DependencyProperty.Register(nameof(SeparatorVisibility), typeof(Visibility), typeof(DataGridColumnHeader), new(Visibility.Visible));

    /// <summary>Identifies the <see cref="SortDirection"/> property.</summary>
    public static readonly DependencyProperty SortDirectionProperty;

    /// <summary>Stores the key of the <see cref="CanUserSort"/> property.</summary>
    private static readonly DependencyPropertyKey CanUserSortPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(CanUserSort), typeof(bool), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(true));

    /// <summary>Stores the key of the <see cref="DisplayIndex"/> property.</summary>
    private static readonly DependencyPropertyKey DisplayIndexPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(DisplayIndex), typeof(int), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(-1));

    /// <summary>Stores the key of the <see cref="IsFrozen"/> property.</summary>
    private static readonly DependencyPropertyKey IsFrozenPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(IsFrozen), typeof(bool), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(false));

    /// <summary>Stores the key of the <see cref="SortDirection"/> property.</summary>
    private static readonly DependencyPropertyKey SortDirectionPropertyKey =
        DependencyProperty.RegisterReadOnly(nameof(SortDirection), typeof(ListSortDirection?), typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(null));

    /// <summary>Stores the header background.</summary>
    private static readonly Brush HeaderBackground = FrozenBrushes.Create(Color.FromRgb(240, 240, 240));

    /// <summary>Stores the separator color.</summary>
    private static readonly Brush DefaultSeparator = FrozenBrushes.Create(Color.FromRgb(204, 204, 204));

    /// <summary>Initializes static members of the <see cref="DataGridColumnHeader"/> class.</summary>
    static DataGridColumnHeader()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DataGridColumnHeader), new FrameworkPropertyMetadata(typeof(DataGridColumnHeader)));
        CanUserSortProperty = CanUserSortPropertyKey.DependencyProperty;
        DisplayIndexProperty = DisplayIndexPropertyKey.DependencyProperty;
        IsFrozenProperty = IsFrozenPropertyKey.DependencyProperty;
        SortDirectionProperty = SortDirectionPropertyKey.DependencyProperty;
    }

    /// <summary>Gets the key of the style of the floating header shown while a header is dragged.</summary>
    public static ComponentResourceKey ColumnFloatingHeaderStyleKey { get; } = new(typeof(DataGrid), "ColumnFloatingHeaderStyleKey");

    /// <summary>Gets the key of the style of the drop separator shown while a header is dragged.</summary>
    public static ComponentResourceKey ColumnHeaderDropSeparatorStyleKey { get; } = new(typeof(DataGrid), "ColumnHeaderDropSeparatorStyleKey");

    /// <summary>Gets a value indicating whether the column can be sorted from this header.</summary>
    public bool CanUserSort => (bool)GetValue(CanUserSortProperty)!;

    /// <summary>Gets the column that this header represents.</summary>
    public DataGridColumn? Column { get; private set; }

    /// <summary>Gets the display index of the column.</summary>
    public int DisplayIndex => (int)GetValue(DisplayIndexProperty)!;

    /// <summary>Gets a value indicating whether the column is frozen.</summary>
    public bool IsFrozen => (bool)GetValue(IsFrozenProperty)!;

    /// <summary>Gets or sets the brush of the separator between headers.</summary>
    public Brush? SeparatorBrush { get => (Brush?)GetValue(SeparatorBrushProperty); set => SetValue(SeparatorBrushProperty, value); }

    /// <summary>Gets or sets the visibility of the separator between headers.</summary>
    public Visibility SeparatorVisibility { get => (Visibility)GetValue(SeparatorVisibilityProperty)!; set => SetValue(SeparatorVisibilityProperty, value); }

    /// <summary>Gets the sort direction of the column.</summary>
    public ListSortDirection? SortDirection => (ListSortDirection?)GetValue(SortDirectionProperty);

    /// <summary>Binds the header to a column.</summary>
    /// <param name="column">The column to represent.</param>
    internal void PrepareHeader(DataGridColumn column)
    {
        Column = column;
        Content = column.Header;
        ContentTemplate = column.HeaderTemplate;
        ContentTemplateSelector = column.HeaderTemplateSelector;
        ContentStringFormat = column.HeaderStringFormat;
        if (column.HeaderStyle is { } style)
        {
            Style = style;
        }

        SetValue(CanUserSortPropertyKey, column.CanUserSort);
        SetValue(DisplayIndexPropertyKey, column.DisplayIndex);
        SetValue(IsFrozenPropertyKey, column.IsFrozen);
        SetValue(SortDirectionPropertyKey, column.SortDirection);
        InvalidateMeasure();
    }

    /// <summary>Releases the column.</summary>
    internal void ClearHeader()
    {
        Column = null;
        Content = null;
    }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.DataGridColumnHeaderAutomationPeer(this);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var column = Column;
        if (column is null)
        {
            return base.MeasureOverride(constraint);
        }

        if (column.Width.IsAbsolute)
        {
            column.SetActualWidth(column.Width.Value);
        }

        var fixedWidth = column.Width.IsAbsolute || column.Width.IsStar;
        var desired = base.MeasureOverride(fixedWidth ? new(column.ActualWidth, constraint.Height) : constraint);
        if (column.Width.UnitType != DataGridLengthUnitType.SizeToCells)
        {
            column.ReportDesiredWidth(desired.Width);
        }

        return new(column.ActualWidth, desired.Height);
    }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        base.OnClick();
        Column?.Owner?.ColumnHeaderClicked(Column);
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Template is null)
        {
            var bounds = new Rect(0, 0, RenderSize.Width, RenderSize.Height);
            drawingContext.DrawRectangle(Background ?? HeaderBackground, null, bounds);
            if (SeparatorVisibility == Visibility.Visible)
            {
                drawingContext.DrawRectangle(SeparatorBrush ?? DefaultSeparator, null, new(Math.Max(0, bounds.Width - 1), 0, 1, bounds.Height));
            }
        }

        base.OnRender(drawingContext);
    }
}
