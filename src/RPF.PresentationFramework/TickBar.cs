// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Primitives/TickBar.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>Draws tick marks for a range along the edge of a slider.</summary>
public class TickBar : FrameworkElement
{
    /// <summary>Identifies the <see cref="Fill"/> dependency property.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill),
        typeof(Brush),
        typeof(TickBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Minimum"/> dependency property.</summary>
    public static readonly DependencyProperty MinimumProperty = RangeBase.MinimumProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Maximum"/> dependency property.</summary>
    public static readonly DependencyProperty MaximumProperty = RangeBase.MaximumProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(DefaultMaximum, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="SelectionStart"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionStartProperty = Slider.SelectionStartProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="SelectionEnd"/> dependency property.</summary>
    public static readonly DependencyProperty SelectionEndProperty = Slider.SelectionEndProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="IsSelectionRangeEnabled"/> dependency property.</summary>
    public static readonly DependencyProperty IsSelectionRangeEnabledProperty = Slider.IsSelectionRangeEnabledProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="TickFrequency"/> dependency property.</summary>
    public static readonly DependencyProperty TickFrequencyProperty = Slider.TickFrequencyProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Ticks"/> dependency property.</summary>
    public static readonly DependencyProperty TicksProperty = Slider.TicksProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(new DoubleCollection(), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="IsDirectionReversed"/> dependency property.</summary>
    public static readonly DependencyProperty IsDirectionReversedProperty = Slider.IsDirectionReversedProperty.AddOwner(
        typeof(TickBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="ReservedSpace"/> dependency property.</summary>
    public static readonly DependencyProperty ReservedSpaceProperty = DependencyProperty.Register(
        nameof(ReservedSpace),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="Placement"/> dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(TickBarPlacement),
        typeof(TickBar),
        new FrameworkPropertyMetadata(TickBarPlacement.Top, FrameworkPropertyMetadataOptions.AffectsRender),
        IsValidTickBarPlacement);

    /// <summary>The default upper bound of the tick range.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>The width of the pen that draws the ticks.</summary>
    private const double PenThickness = 1;

    /// <summary>The factor that halves a length.</summary>
    private const double Half = 0.5;

    /// <summary>Initializes static members of the <see cref="TickBar"/> class: a tick bar snaps to device pixels.</summary>
    static TickBar() => SnapsToDevicePixelsProperty.OverrideMetadata(typeof(TickBar), new FrameworkPropertyMetadata(true));

    /// <summary>Gets or sets the brush used to draw the tick marks.</summary>
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>Gets or sets the value at the start of the tick range.</summary>
    public double Minimum { get => (double)GetValue(MinimumProperty)!; set => SetValue(MinimumProperty, value); }

    /// <summary>Gets or sets the value at the end of the tick range.</summary>
    public double Maximum { get => (double)GetValue(MaximumProperty)!; set => SetValue(MaximumProperty, value); }

    /// <summary>Gets or sets the value at the start of the selection.</summary>
    public double SelectionStart { get => (double)GetValue(SelectionStartProperty)!; set => SetValue(SelectionStartProperty, value); }

    /// <summary>Gets or sets the value at the end of the selection.</summary>
    public double SelectionEnd { get => (double)GetValue(SelectionEndProperty)!; set => SetValue(SelectionEndProperty, value); }

    /// <summary>Gets or sets whether the selection range is marked.</summary>
    public bool IsSelectionRangeEnabled { get => (bool)GetValue(IsSelectionRangeEnabledProperty)!; set => SetValue(IsSelectionRangeEnabledProperty, value); }

    /// <summary>Gets or sets the distance between the generated tick marks.</summary>
    public double TickFrequency { get => (double)GetValue(TickFrequencyProperty)!; set => SetValue(TickFrequencyProperty, value); }

    /// <summary>Gets or sets the explicit tick values. While it is empty, the ticks are generated from the frequency.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "Retains the pinned WPF TickBar property type.")]
    public DoubleCollection? Ticks { get => (DoubleCollection?)GetValue(TicksProperty); set => SetValue(TicksProperty, value); }

    /// <summary>Gets or sets whether the range runs against the reading direction of the axis.</summary>
    public bool IsDirectionReversed { get => (bool)GetValue(IsDirectionReversedProperty)!; set => SetValue(IsDirectionReversedProperty, value); }

    /// <summary>Gets or sets the space left free along the axis, half at each end.</summary>
    public double ReservedSpace { get => (double)GetValue(ReservedSpaceProperty)!; set => SetValue(ReservedSpaceProperty, value); }

    /// <summary>Gets or sets the side of the slider the tick bar is on.</summary>
    public TickBarPlacement Placement { get => (TickBarPlacement)GetValue(PlacementProperty)!; set => SetValue(PlacementProperty, value); }

    /// <summary>Takes the range, the ticks, the selection and the reserved space from the slider that the bar is a part of the template of.</summary>
    internal void BindToTemplatedParent()
    {
        if (TemplatedParent is not Slider parent)
        {
            return;
        }

        BindToTemplatedParent(TicksProperty, Slider.TicksProperty);
        BindToTemplatedParent(TickFrequencyProperty, Slider.TickFrequencyProperty);
        BindToTemplatedParent(IsSelectionRangeEnabledProperty, Slider.IsSelectionRangeEnabledProperty);
        BindToTemplatedParent(SelectionStartProperty, Slider.SelectionStartProperty);
        BindToTemplatedParent(SelectionEndProperty, Slider.SelectionEndProperty);
        BindToTemplatedParent(MinimumProperty, RangeBase.MinimumProperty);
        BindToTemplatedParent(MaximumProperty, RangeBase.MaximumProperty);
        BindToTemplatedParent(IsDirectionReversedProperty, Slider.IsDirectionReversedProperty);
        if (HasNonDefaultValueSource(ReservedSpaceProperty) || parent.Track is not { } track)
        {
            return;
        }

        var path = parent.Orientation == Orientation.Horizontal ? Thumb.ActualWidthProperty : Thumb.ActualHeightProperty;
        _ = SetBinding(ReservedSpaceProperty, new Binding { Source = track.Thumb, Path = new(path) });
    }

    /// <summary>Takes the values of the slider that the tick bar belongs to as soon as the bar is part of the template of the slider, even while it is collapsed and never measured.</summary>
    /// <param name="oldParent">The previous parent.</param>
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        BindToTemplatedParent();
    }

    /// <summary>Takes the values of the slider that the tick bar belongs to, before its first measure.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        BindToTemplatedParent();
        return base.MeasureOverride(availableSize);
    }

    /// <summary>Draws the end ticks, the ticks between them and the marks of the selection range.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        var size = new Size(ActualWidth, ActualHeight);
        var range = Maximum - Minimum;
        var horizontal = Placement is TickBarPlacement.Top or TickBarPlacement.Bottom;
        var reserved = ReservedSpace;
        if (reserved >= (horizontal ? size.Width : size.Height))
        {
            return;
        }

        var geometry = TickGeometry.Create(Placement, size, reserved, range, IsDirectionReversed);
        var verticalGuides = SnapsToDevicePixels ? new DoubleCollection() : null;
        var horizontalGuides = SnapsToDevicePixels ? new DoubleCollection() : null;
        DrawBar(drawingContext, geometry, range, verticalGuides, horizontalGuides);
        if (verticalGuides is null || horizontalGuides is null)
        {
            return;
        }

        verticalGuides.Add(ActualWidth);
        horizontalGuides.Add(ActualHeight);
        VisualXSnappingGuidelines = verticalGuides;
        VisualYSnappingGuidelines = horizontalGuides;
    }

    /// <summary>Validates a placement.</summary>
    /// <param name="value">The candidate value.</param>
    /// <returns>Whether it is a declared placement.</returns>
    private static bool IsValidTickBarPlacement(object? value) => value is TickBarPlacement.Left or TickBarPlacement.Top or TickBarPlacement.Right or TickBarPlacement.Bottom;

    /// <summary>Gets the point of a tick on its line.</summary>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="value">The distance of the tick from the minimum, in units of the range.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    /// <returns>The position along the axis of the ticks.</returns>
    private static double Position(in TickGeometry geometry, double value, bool horizontal) =>
        (value * geometry.LogicalToPhysical) + (horizontal ? geometry.Start.X : geometry.Start.Y);

    /// <summary>Gets the line a tick of a length is drawn on.</summary>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="position">The position along the axis.</param>
    /// <param name="length">The length of the tick.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    /// <returns>The start and end of the line.</returns>
    private static (Point From, Point To) TickLine(in TickGeometry geometry, double position, double length, bool horizontal) => horizontal
        ? (new(position, geometry.Start.Y), new(position, geometry.Start.Y + length))
        : (new(geometry.Start.X, position), new(geometry.Start.X + length, position));

    /// <summary>Draws the ticks at the two ends of the range.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    private static void DrawEnds(DrawingContext drawingContext, Pen pen, in TickGeometry geometry, bool horizontal)
    {
        var start = geometry.Start;
        var end = geometry.End;
        if (horizontal)
        {
            drawingContext.DrawLine(pen, start, new(start.X, start.Y + geometry.Length));
            drawingContext.DrawLine(pen, new(end.X, start.Y), new(end.X, start.Y + geometry.Length));
            return;
        }

        drawingContext.DrawLine(pen, start, new(start.X + geometry.Length, start.Y));
        drawingContext.DrawLine(pen, new(start.X, end.Y), new(start.X + geometry.Length, end.Y));
    }

    /// <summary>Adds the snapping guidelines of the end ticks.</summary>
    /// <param name="verticalGuides">The vertical guidelines.</param>
    /// <param name="horizontalGuides">The horizontal guidelines.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    private static void AddEndGuidelines(DoubleCollection verticalGuides, DoubleCollection horizontalGuides, in TickGeometry geometry, bool horizontal)
    {
        var start = geometry.Start;
        var end = geometry.End;
        if (horizontal)
        {
            verticalGuides.Add(start.X - Half);
            horizontalGuides.Add(start.Y);
            verticalGuides.Add(start.X - Half);
            horizontalGuides.Add(end.Y + geometry.Length);
            horizontalGuides.Add(end.Y + geometry.SecondaryLength);
            return;
        }

        verticalGuides.Add(start.X);
        horizontalGuides.Add(start.Y - Half);
        verticalGuides.Add(start.X + geometry.Length);
        horizontalGuides.Add(end.Y - Half);
        verticalGuides.Add(start.X + geometry.SecondaryLength);
    }

    /// <summary>Draws one tick between the ends.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="position">The position along the axis.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    /// <param name="guidelines">The guidelines of the axis, or null.</param>
    private static void DrawInnerTick(DrawingContext drawingContext, Pen pen, in TickGeometry geometry, double position, bool horizontal, DoubleCollection? guidelines)
    {
        var (from, to) = TickLine(geometry, position, geometry.SecondaryLength, horizontal);
        drawingContext.DrawLine(pen, from, to);
        guidelines?.Add(position - Half);
    }

    /// <summary>Draws the ticks and the selection marks, and collects the snapping guidelines of the ticks.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="range">The length of the range.</param>
    /// <param name="verticalGuides">The vertical guidelines, or null.</param>
    /// <param name="horizontalGuides">The horizontal guidelines, or null.</param>
    private void DrawBar(DrawingContext drawingContext, in TickGeometry geometry, double range, DoubleCollection? verticalGuides, DoubleCollection? horizontalGuides)
    {
        var horizontal = Placement is TickBarPlacement.Top or TickBarPlacement.Bottom;
        var pen = new Pen(Fill, PenThickness);
        DrawEnds(drawingContext, pen, geometry, horizontal);
        if (verticalGuides is not null && horizontalGuides is not null)
        {
            AddEndGuidelines(verticalGuides, horizontalGuides, geometry, horizontal);
        }

        DrawInnerTicks(drawingContext, pen, geometry, range, horizontal, verticalGuides, horizontalGuides);
        if (!IsSelectionRangeEnabled)
        {
            return;
        }

        DrawSelection(drawingContext, pen, geometry, horizontal);
    }

    /// <summary>Draws a triangle that marks one end of the selection.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    /// <param name="position">The position of the mark along the axis.</param>
    /// <param name="direction">The direction of the slanted side, which is opposite for the two ends.</param>
    private void DrawSelectionMark(DrawingContext drawingContext, Pen pen, in TickGeometry geometry, bool horizontal, double position, double direction)
    {
        var slant = Math.Abs(geometry.SecondaryLength) * geometry.Progression * direction;
        var (_, tip) = TickLine(geometry, position, geometry.SecondaryLength, horizontal);
        var origin = horizontal ? new Point(position, geometry.Start.Y) : new Point(geometry.Start.X, position);
        var slanted = horizontal ? new Point(position + slant, tip.Y) : new Point(tip.X, position + slant);
        PathSegment[] segments = [new LineSegment(slanted, true), new LineSegment(origin, true)];
        var geo = new PathGeometry([new PathFigure(horizontal ? new(position, tip.Y) : new Point(tip.X, position), segments, true)]);
        drawingContext.DrawGeometry(Fill, pen, geo);
    }

    /// <summary>Draws the marks of the start and the end of the selection.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    private void DrawSelection(DrawingContext drawingContext, Pen pen, in TickGeometry geometry, bool horizontal)
    {
        DrawSelectionMark(drawingContext, pen, geometry, horizontal, Position(geometry, SelectionStart - Minimum, horizontal), 1);
        DrawSelectionMark(drawingContext, pen, geometry, horizontal, Position(geometry, SelectionEnd - Minimum, horizontal), -1);
    }

    /// <summary>Draws the ticks between the ends: the explicit ticks, or the generated ticks of the frequency.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen.</param>
    /// <param name="geometry">The geometry of the bar.</param>
    /// <param name="range">The length of the range.</param>
    /// <param name="horizontal">Whether the ticks are spread along the horizontal axis.</param>
    /// <param name="verticalGuides">The vertical guidelines, or null.</param>
    /// <param name="horizontalGuides">The horizontal guidelines, or null.</param>
    private void DrawInnerTicks(DrawingContext drawingContext, Pen pen, in TickGeometry geometry, double range, bool horizontal, DoubleCollection? verticalGuides, DoubleCollection? horizontalGuides)
    {
        var guidelines = horizontal ? verticalGuides : horizontalGuides;
        if (GetExplicitTicks() is { Count: > 0 } ticks)
        {
            foreach (var tick in ticks)
            {
                if (tick <= Minimum || tick >= Maximum)
                {
                    continue;
                }

                DrawInnerTick(drawingContext, pen, geometry, Position(geometry, tick - Minimum, horizontal), horizontal, guidelines);
            }

            return;
        }

        var interval = TickFrequency;
        if (interval <= 0.0)
        {
            return;
        }

        var extent = horizontal ? ActualWidth - ReservedSpace : ActualHeight - ReservedSpace;
        interval = Math.Max(interval, range / extent);
        for (var i = interval; i < range; i += interval)
        {
            DrawInnerTick(drawingContext, pen, geometry, Position(geometry, i, horizontal), horizontal, guidelines);
        }
    }

    /// <summary>Gets the ticks of the bar when the application, or the slider it belongs to, gave it some.</summary>
    /// <returns>The ticks, or null while the bar has the default ticks.</returns>
    private DoubleCollection? GetExplicitTicks() =>
        DependencyPropertyHelper.GetValueSource(this, TicksProperty).BaseValueSource != BaseValueSource.Default ? Ticks : null;

    /// <summary>Binds a property of the bar to a property of the slider it belongs to, unless the bar has a value of its own.</summary>
    /// <param name="target">The property of the bar.</param>
    /// <param name="source">The property of the slider.</param>
    private void BindToTemplatedParent(DependencyProperty target, DependencyProperty source)
    {
        if (HasNonDefaultValueSource(target))
        {
            return;
        }

        _ = SetBinding(target, new Binding { RelativeSource = RelativeSource.TemplatedParent, Path = new(source) });
    }

    /// <summary>The line the ticks are spread along and how long the ticks are, for a placement.</summary>
    /// <param name="Start">The point of the tick at the minimum.</param>
    /// <param name="End">The point of the tick at the maximum.</param>
    /// <param name="Length">The signed length of the ticks at the ends.</param>
    /// <param name="LogicalToPhysical">The signed length one unit of the range has along the axis.</param>
    /// <param name="Progression">The sign of the direction in which the ticks progress.</param>
    private readonly record struct TickGeometry(Point Start, Point End, double Length, double LogicalToPhysical, double Progression)
    {
        /// <summary>The fraction of the length of the end ticks that the other ticks have.</summary>
        private const double SecondaryTickRatio = 0.75;

        /// <summary>Gets the signed length of the ticks between the ends.</summary>
        internal double SecondaryLength => Length * SecondaryTickRatio;

        /// <summary>Works out the geometry of a placement.</summary>
        /// <param name="placement">The placement.</param>
        /// <param name="size">The size of the bar.</param>
        /// <param name="reserved">The space reserved along the axis.</param>
        /// <param name="range">The length of the range.</param>
        /// <param name="reversed">Whether the range runs against the reading direction.</param>
        /// <returns>The geometry.</returns>
        internal static TickGeometry Create(TickBarPlacement placement, Size size, double reserved, double range, bool reversed)
        {
            var half = reserved * Half;
            var geometry = placement switch
            {
                TickBarPlacement.Top => new TickGeometry(new(half, size.Height), new(half + size.Width - reserved, size.Height), -size.Height, (size.Width - reserved) / range, 1),
                TickBarPlacement.Bottom => new TickGeometry(new(half, 0), new(half + size.Width - reserved, 0), size.Height, (size.Width - reserved) / range, 1),
                TickBarPlacement.Left => new TickGeometry(new(size.Width, size.Height - reserved + half), new(size.Width, half), -size.Width, (size.Height - reserved) / range * -1, -1),
                _ => new TickGeometry(new(0, size.Height - reserved + half), new(0, half), size.Width, (size.Height - reserved) / range * -1, -1),
            };
            return reversed
                ? geometry with { Start = geometry.End, End = geometry.Start, LogicalToPhysical = -geometry.LogicalToPhysical, Progression = -geometry.Progression }
                : geometry;
        }
    }
}
