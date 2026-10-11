// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ProgressBar.cs.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace System.Windows.Controls;

/// <summary>Displays the completed fraction of a numeric range, or generic continuous feedback while it is indeterminate.</summary>
[TemplatePart(Name = TrackTemplateName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = IndicatorTemplateName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = GlowingRectTemplateName, Type = typeof(FrameworkElement))]
public class ProgressBar : RangeBase
{
    /// <summary>Identifies the <see cref="IsIndeterminate"/> dependency property.</summary>
    public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(
        nameof(IsIndeterminate),
        typeof(bool),
        typeof(ProgressBar),
        new FrameworkPropertyMetadata(false, OnIsIndeterminateChanged));

    /// <summary>Identifies the <see cref="Orientation"/> dependency property.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(ProgressBar),
        new FrameworkPropertyMetadata(Orientation.Horizontal, FrameworkPropertyMetadataOptions.AffectsMeasure, OnOrientationChanged),
        IsValidOrientation);

    /// <summary>The name of the element of the template that spans the whole range.</summary>
    private const string TrackTemplateName = "PART_Track";

    /// <summary>The name of the element of the template whose length shows the completed fraction.</summary>
    private const string IndicatorTemplateName = "PART_Indicator";

    /// <summary>The name of the element of the template that glows across the indicator while the bar is indeterminate.</summary>
    private const string GlowingRectTemplateName = "PART_GlowRect";

    /// <summary>The state of a bar that shows its value.</summary>
    private const string StateDeterminate = "Determinate";

    /// <summary>The state of a bar that shows continuous feedback.</summary>
    private const string StateIndeterminate = "Indeterminate";

    /// <summary>The default upper bound of the range.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>The speed of the glow, in device independent pixels per second.</summary>
    private const double GlowSpeed = 200;

    /// <summary>The pause between two passes of the glow, in seconds.</summary>
    private const double GlowPauseSeconds = 1;

    /// <summary>The offset of the opaque part of the glow gradient.</summary>
    private const double GlowFadeEnd = 0.4;

    /// <summary>The offset where the opaque part of the glow gradient ends.</summary>
    private const double GlowFadeStart = 0.6;

    /// <summary>The element of the template that spans the whole range.</summary>
    private FrameworkElement? _track;

    /// <summary>The element of the template whose length shows the completed fraction.</summary>
    private FrameworkElement? _indicator;

    /// <summary>The element of the template that glows across the indicator.</summary>
    private FrameworkElement? _glow;

    /// <summary>Initializes static members of the <see cref="ProgressBar"/> class: a progress bar takes no focus and selects its theme style by its own type.</summary>
    static ProgressBar()
    {
        FocusableProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(false));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(typeof(ProgressBar)));
        MaximumProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(DefaultMaximum));
        ForegroundProperty.OverrideMetadata(typeof(ProgressBar), new FrameworkPropertyMetadata(OnForegroundChanged));
    }

    /// <summary>Initializes a new instance of the <see cref="ProgressBar"/> class.</summary>
    public ProgressBar() => IsVisibleChanged += OnIsVisibleChanged;

    /// <summary>Gets or sets whether the bar shows generic continuous feedback instead of the value.</summary>
    public bool IsIndeterminate { get => (bool)GetValue(IsIndeterminateProperty)!; set => SetValue(IsIndeterminateProperty, value); }

    /// <summary>Gets or sets the axis along which the bar fills.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Finds the track, the indicator and the glow of the template.</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_track is not null)
        {
            _track.SizeChanged -= OnTrackSizeChanged;
        }

        _track = GetTemplateChild(TrackTemplateName) as FrameworkElement;
        _indicator = GetTemplateChild(IndicatorTemplateName) as FrameworkElement;
        _glow = GetTemplateChild(GlowingRectTemplateName) as FrameworkElement;
        if (_track is not null)
        {
            _track.SizeChanged += OnTrackSizeChanged;
        }

        if (IsIndeterminate)
        {
            SetProgressBarGlowElementBrush();
        }

        UpdateVisualState(false);
    }

    /// <summary>Moves the bar to the visual state of its mode: indeterminate only while it is visible.</summary>
    /// <param name="useTransitions">Whether a transition between the states plays.</param>
    internal override void ChangeVisualState(bool useTransitions)
    {
        _ = VisualStateManager.GoToState(this, !IsIndeterminate || !IsVisible ? StateDeterminate : StateIndeterminate, useTransitions);
        base.ChangeVisualState(useTransitions);
    }

    /// <summary>Creates the automation peer for this progress bar.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ProgressBarAutomationPeer(this);

    /// <summary>Sets the length of the indicator again after the lower bound changes.</summary>
    /// <param name="oldMinimum">The previous bound.</param>
    /// <param name="newMinimum">The current bound.</param>
    protected override void OnMinimumChanged(double oldMinimum, double newMinimum)
    {
        base.OnMinimumChanged(oldMinimum, newMinimum);
        SetProgressBarIndicatorLength();
    }

    /// <summary>Sets the length of the indicator again after the upper bound changes.</summary>
    /// <param name="oldMaximum">The previous bound.</param>
    /// <param name="newMaximum">The current bound.</param>
    protected override void OnMaximumChanged(double oldMaximum, double newMaximum)
    {
        base.OnMaximumChanged(oldMaximum, newMaximum);
        SetProgressBarIndicatorLength();
    }

    /// <summary>Sets the length of the indicator again after the value changes.</summary>
    /// <param name="oldValue">The previous value.</param>
    /// <param name="newValue">The current value.</param>
    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        SetProgressBarIndicatorLength();
    }

    /// <summary>Validates an orientation.</summary>
    /// <param name="value">The candidate value.</param>
    /// <returns>Whether it is horizontal or vertical.</returns>
    private static bool IsValidOrientation(object? value) => value is Orientation.Horizontal or Orientation.Vertical;

    /// <summary>Updates the automation peer, the glow, the indicator and the visual state after the mode changes.</summary>
    /// <param name="d">The progress bar.</param>
    /// <param name="e">The change.</param>
    private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var progressBar = (ProgressBar)d;
        (Automation.Peers.UIElementAutomationPeer.FromElement(progressBar) as Automation.Peers.ProgressBarAutomationPeer)?.InvalidatePeer();
        progressBar.SetProgressBarGlowElementBrush();
        progressBar.SetProgressBarIndicatorLength();
        progressBar.UpdateVisualState(true);
    }

    /// <summary>Sets the length of the indicator again after the orientation changes.</summary>
    /// <param name="d">The progress bar.</param>
    /// <param name="e">The change.</param>
    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ProgressBar)d).SetProgressBarIndicatorLength();

    /// <summary>Gives the glow the new foreground.</summary>
    /// <param name="d">The progress bar.</param>
    /// <param name="e">The change.</param>
    private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ProgressBar)d).SetProgressBarGlowElementBrush();

    /// <summary>Creates a horizontal gradient that fades in and out at its ends.</summary>
    /// <param name="opaque">The color of the middle of the gradient.</param>
    /// <returns>The gradient.</returns>
    private static LinearGradientBrush CreateGlowGradient(Color opaque)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 0) };
        brush.GradientStops.Add(new(Colors.Transparent, 0.0));
        brush.GradientStops.Add(new(opaque, GlowFadeEnd));
        brush.GradientStops.Add(new(opaque, GlowFadeStart));
        brush.GradientStops.Add(new(Colors.Transparent, 1.0));
        return brush;
    }

    /// <summary>Sets the width of the indicator to the completed fraction of the width of the track.</summary>
    private void SetProgressBarIndicatorLength()
    {
        if (_track is null || _indicator is null)
        {
            return;
        }

        var minimum = Minimum;
        var maximum = Maximum;
        var percent = IsIndeterminate || maximum <= minimum ? 1.0 : (Value - minimum) / (maximum - minimum);
        _indicator.Width = percent * _track.ActualWidth;
        UpdateAnimation();
    }

    /// <summary>Gives the glow its brush while the bar is indeterminate: a gradient of the foreground color, or the foreground with a gradient as the opacity mask.</summary>
    private void SetProgressBarGlowElementBrush()
    {
        if (_glow is null)
        {
            return;
        }

        _glow.InvalidateProperty(OpacityMaskProperty);
        _glow.InvalidateProperty(Shape.FillProperty);
        if (!IsIndeterminate)
        {
            return;
        }

        if (Foreground is SolidColorBrush solid)
        {
            _glow.SetCurrentValue(Shape.FillProperty, CreateGlowGradient(solid.Color));
            return;
        }

        _glow.SetCurrentValue(OpacityMaskProperty, CreateGlowGradient(Colors.Black));
        _glow.SetCurrentValue(Shape.FillProperty, Foreground);
    }

    /// <summary>Moves the glow across the indicator from its left, at a constant speed, with a pause between two passes, while the bar is visible.</summary>
    private void UpdateAnimation()
    {
        if (_glow is null)
        {
            return;
        }

        if (!IsVisible || _glow.Width <= 0 || _indicator is null || _indicator.Width <= 0)
        {
            _glow.BeginAnimation(MarginProperty, null);
            return;
        }

        var endPosition = _indicator.Width + _glow.Width;
        var startPosition = -1 * _glow.Width;
        var translateTime = TimeSpan.FromSeconds((int)(endPosition - startPosition) / GlowSpeed);
        var pauseTime = TimeSpan.FromSeconds(GlowPauseSeconds);
        var left = _glow.Margin.Left;
        var startTime = left > startPosition && left < endPosition - 1 ? TimeSpan.FromSeconds(-1 * (left - startPosition) / GlowSpeed) : TimeSpan.Zero;
        var animation = new ThicknessAnimationUsingKeyFrames
        {
            BeginTime = startTime,
            Duration = new(translateTime + pauseTime),
            RepeatBehavior = RepeatBehavior.Forever,
        };
        _ = animation.KeyFrames.Add(new LinearThicknessKeyFrame(new(startPosition, 0, 0, 0), TimeSpan.Zero));
        _ = animation.KeyFrames.Add(new LinearThicknessKeyFrame(new(endPosition, 0, 0, 0), translateTime));
        _glow.BeginAnimation(MarginProperty, animation);
    }

    /// <summary>Starts or stops the glow and the indeterminate state when the bar is shown or hidden.</summary>
    /// <param name="sender">The progress bar.</param>
    /// <param name="e">The change.</param>
    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateAnimation();
        if (_glow is not null)
        {
            return;
        }

        UpdateVisualState(true);
    }

    /// <summary>Sets the length of the indicator again when the track changes its size.</summary>
    /// <param name="sender">The track.</param>
    /// <param name="e">The size change.</param>
    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e) => SetProgressBarIndicatorLength();
}
