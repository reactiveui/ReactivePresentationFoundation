// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Draws tick marks for a range along the edge of a slider or track.</summary>
public class TickBar : FrameworkElement
{
    /// <summary>Identifies the Fill dependency property.</summary>
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill),
        typeof(Brush),
        typeof(TickBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the IsDirectionReversed dependency property.</summary>
    public static readonly DependencyProperty IsDirectionReversedProperty = DependencyProperty.Register(
        nameof(IsDirectionReversed),
        typeof(bool),
        typeof(TickBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the IsSelectionRangeEnabled dependency property.</summary>
    public static readonly DependencyProperty IsSelectionRangeEnabledProperty = DependencyProperty.Register(
        nameof(IsSelectionRangeEnabled),
        typeof(bool),
        typeof(TickBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the Maximum dependency property.</summary>
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(DefaultMaximum, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the Minimum dependency property.</summary>
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the Placement dependency property.</summary>
    public static readonly DependencyProperty PlacementProperty = DependencyProperty.Register(
        nameof(Placement),
        typeof(TickBarPlacement),
        typeof(TickBar),
        new FrameworkPropertyMetadata(TickBarPlacement.Top, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the ReservedSpace dependency property.</summary>
    public static readonly DependencyProperty ReservedSpaceProperty = DependencyProperty.Register(
        nameof(ReservedSpace),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the SelectionEnd dependency property.</summary>
    public static readonly DependencyProperty SelectionEndProperty = DependencyProperty.Register(
        nameof(SelectionEnd),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(UnsetSelection, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the SelectionStart dependency property.</summary>
    public static readonly DependencyProperty SelectionStartProperty = DependencyProperty.Register(
        nameof(SelectionStart),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(UnsetSelection, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the TickFrequency dependency property.</summary>
    public static readonly DependencyProperty TickFrequencyProperty = DependencyProperty.Register(
        nameof(TickFrequency),
        typeof(double),
        typeof(TickBar),
        new FrameworkPropertyMetadata(DefaultTickFrequency, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the Ticks dependency property.</summary>
    public static readonly DependencyProperty TicksProperty = DependencyProperty.Register(
        nameof(Ticks),
        typeof(DoubleCollection),
        typeof(TickBar),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The default upper bound of the tick range.</summary>
    private const double DefaultMaximum = 100D;

    /// <summary>The default distance between generated ticks.</summary>
    private const double DefaultTickFrequency = 1D;

    /// <summary>The value that marks a selection bound as unset.</summary>
    private const double UnsetSelection = -1D;

    /// <summary>The divisor that centres the tick range inside the reserved space.</summary>
    private const double HalfDivisor = 2D;

    /// <summary>The width of each tick mark in device-independent units.</summary>
    private const double TickThickness = 1D;

    /// <summary>Initializes a new instance of the <see cref="TickBar"/> class with an empty explicit tick collection.</summary>
    public TickBar() => SetValue(TicksProperty, new DoubleCollection());

    /// <summary>Gets or sets the brush used to draw the tick marks.</summary>
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>Gets or sets a value that indicates whether the tick range runs from right to left.</summary>
    public bool IsDirectionReversed { get => (bool)GetValue(IsDirectionReversedProperty)!; set => SetValue(IsDirectionReversedProperty, value); }

    /// <summary>Gets or sets a value that indicates whether the selection range is enabled.</summary>
    public bool IsSelectionRangeEnabled { get => (bool)GetValue(IsSelectionRangeEnabledProperty)!; set => SetValue(IsSelectionRangeEnabledProperty, value); }

    /// <summary>Gets or sets the value at the end of the tick range.</summary>
    public double Maximum { get => (double)GetValue(MaximumProperty)!; set => SetValue(MaximumProperty, value); }

    /// <summary>Gets or sets the value at the start of the tick range.</summary>
    public double Minimum { get => (double)GetValue(MinimumProperty)!; set => SetValue(MinimumProperty, value); }

    /// <summary>Gets or sets the edge of the host on which the ticks are drawn.</summary>
    public TickBarPlacement Placement { get => (TickBarPlacement)GetValue(PlacementProperty)!; set => SetValue(PlacementProperty, value); }

    /// <summary>Gets or sets the space left free at each end of the tick range.</summary>
    public double ReservedSpace { get => (double)GetValue(ReservedSpaceProperty)!; set => SetValue(ReservedSpaceProperty, value); }

    /// <summary>Gets or sets the value at the end of the selection, or -1 when unset.</summary>
    public double SelectionEnd { get => (double)GetValue(SelectionEndProperty)!; set => SetValue(SelectionEndProperty, value); }

    /// <summary>Gets or sets the value at the start of the selection, or -1 when unset.</summary>
    public double SelectionStart { get => (double)GetValue(SelectionStartProperty)!; set => SetValue(SelectionStartProperty, value); }

    /// <summary>Gets or sets the distance between generated tick marks.</summary>
    public double TickFrequency { get => (double)GetValue(TickFrequencyProperty)!; set => SetValue(TickFrequencyProperty, value); }

    /// <summary>Gets or sets the explicit tick values. When empty, ticks are generated from the frequency.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "Retains the pinned WPF TickBar property type.")]
    public DoubleCollection? Ticks { get => (DoubleCollection?)GetValue(TicksProperty); set => SetValue(TicksProperty, value); }

    /// <summary>Draws a one-pixel tick mark for each tick value across the range.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var span = Maximum - Minimum;
        if (Fill is null || span <= 0 || RenderSize.Width <= 0 || RenderSize.Height <= 0)
        {
            return;
        }

        var usable = Math.Max(0, RenderSize.Width - ReservedSpace);
        var origin = ReservedSpace / HalfDivisor;
        if (Ticks is { Count: > 0 } explicitTicks)
        {
            foreach (var value in explicitTicks)
            {
                DrawTick(drawingContext, origin + ((value - Minimum) / span * usable));
            }

            return;
        }

        if (TickFrequency <= 0)
        {
            return;
        }

        for (var value = Minimum; value <= Maximum; value += TickFrequency)
        {
            DrawTick(drawingContext, origin + ((value - Minimum) / span * usable));
        }
    }

    /// <summary>Draws a single tick mark across the full height at the given horizontal position.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="x">The horizontal position of the tick.</param>
    private void DrawTick(DrawingContext drawingContext, double x)
    {
        drawingContext.DrawRectangle(Fill, null, new(x, 0, TickThickness, RenderSize.Height));
    }
}
