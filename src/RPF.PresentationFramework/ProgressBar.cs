// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Displays the completed fraction of a numeric range.</summary>
public partial class ProgressBar : Primitives.RangeBase
{
    /// <summary>Identifies the progress axis.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ProgressBar), new(Orientation.Horizontal));

    /// <summary>The preferred long-axis extent.</summary>
    private const double TrackExtent = 100;

    /// <summary>The preferred cross-axis extent.</summary>
    private const double CrossExtent = 16;

    /// <summary>The combined opposing border inset.</summary>
    private const double BorderInset = 2;

    /// <summary>The independently authored default progress indicator brush.</summary>
    private static readonly SolidColorBrush DefaultIndicator = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#06B025"));

    /// <summary>The default track brush.</summary>
    private static readonly SolidColorBrush DefaultTrack = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#E6E6E6"));

    /// <summary>The default track outline brush.</summary>
    private static readonly SolidColorBrush DefaultBorder = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#BCBCBC"));

    /// <summary>Initializes progress defaults.</summary>
    static ProgressBar()
    {
        MaximumProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(TrackExtent));
        FocusableProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(false));
        DefaultControlStyle.Register(typeof(ProgressBar), DefaultIndicator, DefaultTrack);
    }

    /// <summary>Gets or sets the progress axis.</summary>
    public Orientation Orientation { get => (Orientation?)GetValue(OrientationProperty) ?? Orientation.Horizontal; set => SetValue(OrientationProperty, value); }

    /// <summary>Resumes visible feedback before retained drawing commands are replayed.</summary>
    internal override void OnPresentationStarting()
    {
        base.OnPresentationStarting();
        RefreshFeedbackForRender();
    }

    /// <summary>Creates the automation peer for this progress bar.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ProgressBarAutomationPeer(this);

    /// <summary>Measures the default progress track.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The desired size.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (Template is not null)
        {
            return base.MeasureCore(availableSize);
        }

        return Orientation == Orientation.Horizontal ? new(TrackExtent, CrossExtent) : new(CrossExtent, TrackExtent);
    }

    /// <summary>Draws progress from the left or bottom of the track.</summary>
    /// <param name="drawingContext">The retained drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null)
        {
            return;
        }

        var fraction = Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;
        drawingContext.DrawRectangle(Background, new(DefaultBorder, 1), new(0, 0, RenderSize.Width, RenderSize.Height));
        var width = Math.Max(0, RenderSize.Width - BorderInset);
        var height = Math.Max(0, RenderSize.Height - BorderInset);
        drawingContext.DrawRectangle(Foreground, null, GetIndicatorBounds(width, height, fraction));
    }
}
