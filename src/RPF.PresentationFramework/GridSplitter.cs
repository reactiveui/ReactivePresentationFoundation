// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Resizes neighboring grid tracks using pointer and keyboard input.</summary>
public class GridSplitter : Primitives.Thumb
{
    /// <summary>Identifies the axis selected for resizing.</summary>
    public static readonly DependencyProperty ResizeDirectionProperty = DependencyProperty.Register(
        nameof(ResizeDirection),
        typeof(GridResizeDirection),
        typeof(GridSplitter),
        new FrameworkPropertyMetadata(GridResizeDirection.Auto, static (d, _) => d.CoerceValue(CursorProperty)),
        static value => value is GridResizeDirection.Auto or GridResizeDirection.Columns or GridResizeDirection.Rows);

    /// <summary>Identifies the neighboring tracks selected for resizing.</summary>
    public static readonly DependencyProperty ResizeBehaviorProperty = DependencyProperty.Register(
        nameof(ResizeBehavior),
        typeof(GridResizeBehavior),
        typeof(GridSplitter),
        new(GridResizeBehavior.BasedOnAlignment),
        static value => value is GridResizeBehavior.BasedOnAlignment or GridResizeBehavior.CurrentAndNext or GridResizeBehavior.PreviousAndCurrent or GridResizeBehavior.PreviousAndNext);

    /// <summary>Identifies whether track changes are deferred until release.</summary>
    public static readonly DependencyProperty ShowsPreviewProperty = DependencyProperty.Register(nameof(ShowsPreview), typeof(bool), typeof(GridSplitter), new(false));

    /// <summary>Identifies the preview appearance.</summary>
    public static readonly DependencyProperty PreviewStyleProperty = DependencyProperty.Register(nameof(PreviewStyle), typeof(Style), typeof(GridSplitter));

    /// <summary>Identifies the distance moved by a directional key.</summary>
    public static readonly DependencyProperty KeyboardIncrementProperty = DependencyProperty.Register(nameof(KeyboardIncrement), typeof(double), typeof(GridSplitter), new(10D), IsIncrement);

    /// <summary>Identifies the distance between pointer resize steps.</summary>
    public static readonly DependencyProperty DragIncrementProperty = DependencyProperty.Register(nameof(DragIncrement), typeof(double), typeof(GridSplitter), new(1D), IsIncrement);

    /// <summary>Stores the active resize transaction.</summary>
    private GridResizeSession? _resize;

    /// <summary>Stores the accumulated unsnapped pointer distance.</summary>
    private double _distance;

    /// <summary>Stores whether the current gesture uses a preview.</summary>
    private bool _preview;

    /// <summary>Stores the preview control created once at gesture start.</summary>
    private GridSplitterPreview? _previewControl;

    /// <summary>Enables keyboard resizing of the default splitter and selects the theme style of the splitter by its type, as WPF does.</summary>
    static GridSplitter()
    {
        FocusableProperty.OverrideMetadata(typeof(GridSplitter), new FrameworkPropertyMetadata(true));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(GridSplitter), new FrameworkPropertyMetadata(typeof(GridSplitter)));
        CursorProperty.OverrideMetadata(typeof(GridSplitter), new FrameworkPropertyMetadata(null, 0, CursorQuery.OnChanged, CoerceCursor));
    }

    /// <summary>Initializes a new instance of the <see cref="GridSplitter"/> class.</summary>
    public GridSplitter()
    {
        DragStarted += StartResize;
        DragDelta += MoveResize;
        DragCompleted += CompleteResize;
    }

    /// <summary>Gets or sets the resize axis.</summary>
    public GridResizeDirection ResizeDirection { get => (GridResizeDirection)GetValue(ResizeDirectionProperty)!; set => SetValue(ResizeDirectionProperty, value); }

    /// <summary>Gets or sets the neighboring tracks to resize.</summary>
    public GridResizeBehavior ResizeBehavior { get => (GridResizeBehavior)GetValue(ResizeBehaviorProperty)!; set => SetValue(ResizeBehaviorProperty, value); }

    /// <summary>Gets or sets whether resizing is deferred until release.</summary>
    public bool ShowsPreview { get => (bool)GetValue(ShowsPreviewProperty)!; set => SetValue(ShowsPreviewProperty, value); }

    /// <summary>Gets or sets the preview style.</summary>
    public Style? PreviewStyle { get => (Style?)GetValue(PreviewStyleProperty); set => SetValue(PreviewStyleProperty, value); }

    /// <summary>Gets or sets the keyboard resize distance.</summary>
    public double KeyboardIncrement { get => (double)GetValue(KeyboardIncrementProperty)!; set => SetValue(KeyboardIncrementProperty, value); }

    /// <summary>Gets or sets the pointer resize step.</summary>
    public double DragIncrement { get => (double)GetValue(DragIncrementProperty)!; set => SetValue(DragIncrementProperty, value); }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !IsEnabled)
        {
            return;
        }

        if (e.Key == Input.Key.Escape && IsDragging)
        {
            CancelDrag();
            e.Handled = true;
            return;
        }

        var columns = ResolveColumns();
        var direction = GetKeyDirection(e.Key, columns);
        if (direction == 0 || IsDragging)
        {
            return;
        }

        var resize = CreateResize(columns);
        if (resize is null)
        {
            return;
        }

        // Keyboard keys are unaffected by FlowDirection, so the change flips with it, as GridSplitter.KeyboardMoveSplitter does.
        var flow = columns && FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        resize.Apply(direction * flow * KeyboardIncrement);
        e.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!IsDragging || !ChangesResizeGeometry(e.Property))
        {
            return;
        }

        CancelDrag();
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is null && Background is { } background)
        {
            // Without a theme style for the splitter, RPF paints its background, as the thumb it derives from used to.
            drawingContext.DrawRectangle(background, null, new(0, 0, RenderSize.Width, RenderSize.Height));
        }

        if (!_preview || _resize is not { } resize)
        {
            return;
        }

        var distance = resize.Clamp(SnappedDistance(resize.Columns));
        var rectangle = resize.Columns ? new Rect(distance, 0, RenderSize.Width, RenderSize.Height) : new Rect(0, distance, RenderSize.Width, RenderSize.Height);
        if (_previewControl is not { } preview)
        {
            return;
        }

        preview.Measure(RenderSize);
        preview.Arrange(rectangle);
        drawingContext.DrawVisual(preview);
    }

    /// <summary>Converts the pointer movement, which is measured in the coordinates of the root, into the coordinates of the grid, which a mirrored or scaled grid changes.</summary>
    /// <param name="grid">The grid that is resized.</param>
    /// <param name="e">The incremental pointer movement.</param>
    /// <param name="columns">Whether columns are resized.</param>
    /// <returns>The movement along the resized axis in the coordinates of the grid.</returns>
    private static double GetChangeAlongGrid(Grid grid, Primitives.DragDeltaEventArgs e, bool columns)
    {
        Visual root = grid;
        while (VisualTreeHelper.GetParent(root) is Visual parent)
        {
            root = parent;
        }

        var change = columns ? e.HorizontalChange : e.VerticalChange;
        if (ReferenceEquals(root, grid) || !double.IsFinite(change) || root.TransformToDescendant(grid) is not { } transform)
        {
            return change;
        }

        var origin = transform.Transform(default);
        var moved = transform.Transform(new(e.HorizontalChange, e.VerticalChange));
        return columns ? moved.X - origin.X : moved.Y - origin.Y;
    }

    /// <summary>Maps an arrow key to the direction of a resize along the axis that is resized.</summary>
    /// <param name="key">The key.</param>
    /// <param name="columns">Whether columns are resized.</param>
    /// <returns>Minus one, plus one, or zero when the key does not resize.</returns>
    private static int GetKeyDirection(Key key, bool columns) => key switch
    {
        Input.Key.Left when columns => -1,
        Input.Key.Right when columns => 1,
        Input.Key.Up when !columns => -1,
        Input.Key.Down when !columns => 1,
        _ => 0,
    };

    /// <summary>Validates finite positive resize increments.</summary>
    /// <param name="value">The requested increment.</param>
    /// <returns>Whether the increment is valid.</returns>
    private static bool IsIncrement(object? value) => value is double number && double.IsFinite(number) && number > 0;

    /// <summary>Identifies changes that invalidate the captured track pair.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the resize transaction must be canceled.</returns>
    private static bool ChangesResizeGeometry(DependencyProperty property) =>
        property == ResizeDirectionProperty || property == ResizeBehaviorProperty || property == ShowsPreviewProperty ||
        property == Grid.RowProperty || property == Grid.ColumnProperty || property == Grid.RowSpanProperty || property == Grid.ColumnSpanProperty;

    /// <summary>Shows the resize cursor of the axis when no cursor was set.</summary>
    /// <param name="d">The splitter.</param>
    /// <param name="value">The cursor that was set.</param>
    /// <returns>The cursor to use.</returns>
    private static object? CoerceCursor(DependencyObject d, object? value)
    {
        if (value is not null || DependencyPropertyHelper.GetValueSource(d, CursorProperty).BaseValueSource != BaseValueSource.Default)
        {
            return value;
        }

        return ((GridSplitter)d).ResolveColumns() ? Cursors.SizeWE : Cursors.SizeNS;
    }

    /// <summary>Chooses the explicit axis or derives it from alignment and shape.</summary>
    /// <returns>Whether columns should be resized.</returns>
    private bool ResolveColumns() => ResizeDirection switch
    {
        GridResizeDirection.Columns => true,
        GridResizeDirection.Rows => false,
        _ => HorizontalAlignment != HorizontalAlignment.Stretch || (VerticalAlignment == VerticalAlignment.Stretch && ActualWidth <= ActualHeight),
    };

    /// <summary>Selects a valid neighboring pair in the containing grid.</summary>
    /// <param name="columns">Whether to resize columns.</param>
    /// <returns>The resize transaction or null.</returns>
    private GridResizeSession? CreateResize(bool columns)
    {
        if (VisualParent is not Grid grid || (columns ? Grid.GetColumnSpan(this) : Grid.GetRowSpan(this)) != 1)
        {
            return null;
        }

        var cell = columns ? Grid.GetColumn(this) : Grid.GetRow(this);
        var behavior = ResolveBehavior(columns);
        var first = behavior == GridResizeBehavior.CurrentAndNext ? cell : cell - 1;
        var second = behavior == GridResizeBehavior.PreviousAndCurrent ? cell : cell + 1;
        return GridResizeSession.Create(grid, columns, first, second, cell, columns ? ActualWidth : ActualHeight);
    }

    /// <summary>Maps alignment to its corresponding neighboring track pair.</summary>
    /// <param name="columns">Whether to use horizontal alignment.</param>
    /// <returns>The resolved pair behavior.</returns>
    private GridResizeBehavior ResolveBehavior(bool columns)
    {
        if (ResizeBehavior != GridResizeBehavior.BasedOnAlignment)
        {
            return ResizeBehavior;
        }

        var alignment = columns ? (int)HorizontalAlignment : (int)VerticalAlignment;
        return alignment switch
        {
            (int)HorizontalAlignment.Left => GridResizeBehavior.PreviousAndCurrent,
            (int)HorizontalAlignment.Right => GridResizeBehavior.CurrentAndNext,
            _ => GridResizeBehavior.PreviousAndNext,
        };
    }

    /// <summary>Begins a transaction before external drag handlers run.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The drag start.</param>
    private void StartResize(object sender, Primitives.DragStartedEventArgs e)
    {
        _resize = CreateResize(ResolveColumns());
        _distance = 0;
        _preview = ShowsPreview;
        if (_resize is null)
        {
            CancelDrag();
            return;
        }

        if (!_preview)
        {
            return;
        }

        _previewControl = new() { Style = PreviewStyle };
        InvalidateVisual();
    }

    /// <summary>Updates the baseline-relative resize distance.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The incremental pointer movement.</param>
    private void MoveResize(object sender, Primitives.DragDeltaEventArgs e)
    {
        if (_resize is not { } resize)
        {
            return;
        }

        if (!resize.IsValid || !ReferenceEquals(VisualParent, resize.Grid))
        {
            CancelDrag();
            return;
        }

        _distance += GetChangeAlongGrid(resize.Grid, e, resize.Columns);
        if (!double.IsFinite(_distance))
        {
            CancelDrag();
            return;
        }

        if (_preview)
        {
            InvalidateVisual();
        }
        else
        {
            resize.Apply(SnappedDistance(resize.Columns));
            if (ReferenceEquals(_resize, resize) && !resize.IsValid)
            {
                CancelDrag();
            }
        }
    }

    /// <summary>Commits the preview or restores original track units after cancellation.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The completed gesture.</param>
    private void CompleteResize(object sender, Primitives.DragCompletedEventArgs e)
    {
        var resize = _resize;
        _resize = null;
        if (resize is not null)
        {
            if (e.Canceled || !resize.IsValid)
            {
                resize.Restore();
            }
            else if (_preview)
            {
                resize.Apply(SnappedDistance(resize.Columns));
            }
        }

        _preview = false;
        _previewControl = null;
        InvalidateVisual();
    }

    /// <summary>Quantizes the accumulated movement without losing substep motion and, with layout rounding, rounds it to a device pixel.</summary>
    /// <param name="columns">Whether the movement resizes columns, otherwise rows.</param>
    /// <returns>The baseline-relative movement.</returns>
    private double SnappedDistance(bool columns)
    {
        var steps = _distance / DragIncrement;
        var distance = double.IsFinite(steps) ? Math.Round(steps) * DragIncrement : _distance;

        // WPF rounds the delta to a whole device pixel so that the children do not grow the bounds of the grid at high DPI.
        var rounder = GetLayoutRounder();
        return columns ? rounder.RoundX(distance) : rounder.RoundY(distance);
    }
}
