// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides independently authored continuous feedback for the default progress track.</summary>
public partial class ProgressBar
{
    /// <summary>Identifies generic continuous progress feedback instead of an actual range value.</summary>
    public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(
        nameof(IsIndeterminate),
        typeof(bool),
        typeof(ProgressBar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, static (owner, _) => ((ProgressBar)owner).RefreshIndeterminateState()));

    /// <summary>The independently chosen feedback timer interval in milliseconds.</summary>
    private const int FeedbackIntervalMilliseconds = 40;

    /// <summary>The number of steps in one complete out-and-back movement.</summary>
    private const int FeedbackSteps = 40;

    /// <summary>The fraction of the default track occupied by the moving segment.</summary>
    private const double SegmentFraction = 0.25;

    /// <summary>Retains one owner-dispatcher timer with a weak control callback.</summary>
    private Threading.DispatcherTimer? _feedbackTimer;

    /// <summary>Stores the current bounded phase of the default feedback segment.</summary>
    private int _feedbackStep;

    /// <summary>Requires a genuine visible render before resuming after an observed hidden ancestor route.</summary>
    private bool _feedbackAwaitingVisibleRender;

    /// <summary>Gets or sets whether the control shows generic continuous feedback.</summary>
    public bool IsIndeterminate { get => (bool)GetValue(IsIndeterminateProperty)!; set => SetValue(IsIndeterminateProperty, value); }

    /// <summary>Reconciles actual committed owner lifetime independently of public handler order, handling or failures.</summary>
    internal override void OnPresentationLifetimeChanged()
    {
        VerifyAccess();
        if (!IsLoaded)
        {
            _feedbackTimer?.Stop();
            return;
        }

        UpdateFeedbackTimer();
    }

    /// <summary>Stops default feedback when a supplied template or the control's visibility changes.</summary>
    /// <param name="args">The actual effective property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        if (args.Property == TemplateProperty || args.Property == VisibilityProperty)
        {
            UpdateFeedbackTimer();
        }

        base.OnPropertyChanged(args);
    }

    /// <summary>Creates a timer callback that cannot retain an abandoned progress control.</summary>
    /// <param name="target">The weak control whose feedback may still be presented.</param>
    /// <returns>The actual owner-dispatcher timer callback.</returns>
    private static EventHandler CreateFeedbackCallback(WeakReference<ProgressBar> target) => (sender, _) =>
    {
        if (target.TryGetTarget(out var progress))
        {
            progress.AdvanceFeedback();
        }
        else if (sender is Threading.DispatcherTimer timer)
        {
            timer.Stop();
        }
    };

    /// <summary>Restarts the current mode at a bounded segment position without changing the range value.</summary>
    private void RefreshIndeterminateState()
    {
        VerifyAccess();
        _feedbackStep = 0;
        UpdateFeedbackTimer();
    }

    /// <summary>Checks the existing control properties in their original short-circuit order before route or timer work.</summary>
    /// <returns>Whether the mode, lifetime, own visibility, template or dispatcher prevents default feedback.</returns>
    private bool IsDefaultFeedbackIneligible() => !IsIndeterminate || !IsLoaded || Visibility != Visibility.Visible || Template is not null || Dispatcher.HasShutdownStarted;

    /// <summary>Runs default feedback only while loaded with a visible ancestor route, indeterminate and without a custom template.</summary>
    private void UpdateFeedbackTimer()
    {
        VerifyAccess();
        if (IsDefaultFeedbackIneligible())
        {
            _feedbackTimer?.Stop();
            return;
        }

        if (!HasVisibleFeedbackRoute())
        {
            _feedbackAwaitingVisibleRender = true;
        }

        if (_feedbackAwaitingVisibleRender)
        {
            _feedbackTimer?.Stop();
            return;
        }

        if (_feedbackTimer is null)
        {
            _feedbackTimer = new(Threading.DispatcherPriority.Background, Dispatcher)
            {
                Interval = TimeSpan.FromMilliseconds(FeedbackIntervalMilliseconds),
            };
            _feedbackTimer.Tick += CreateFeedbackCallback(new(this));
        }

        _feedbackTimer.Start();
    }

    /// <summary>Resumes an ancestor-paused timer only when the actual default control is eligible to render.</summary>
    private void RefreshFeedbackForRender()
    {
        if (IsIndeterminate && IsLoaded && Template is null && !Dispatcher.HasShutdownStarted && HasVisibleFeedbackRoute())
        {
            _feedbackAwaitingVisibleRender = false;
        }

        UpdateFeedbackTimer();
    }

    /// <summary>Samples the actual owner-thread visual route without retaining ancestor subscriptions.</summary>
    /// <returns>Whether this control and every UIElement ancestor have Visible visibility.</returns>
    private bool HasVisibleFeedbackRoute()
    {
        for (Visual? visual = this; visual is not null; visual = visual.VisualParent)
        {
            if (visual is UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Advances one delivered owner-dispatcher tick without queuing catch-up work.</summary>
    private void AdvanceFeedback()
    {
        VerifyAccess();
        UpdateFeedbackTimer();
        if (_feedbackTimer is not { IsEnabled: true })
        {
            return;
        }

        _feedbackStep = (_feedbackStep + 1) % FeedbackSteps;
        InvalidateVisual();
    }

    /// <summary>Computes a bounded moving segment inside the existing horizontal or vertical track.</summary>
    /// <param name="width">The nonnegative interior track width.</param>
    /// <param name="height">The nonnegative interior track height.</param>
    /// <param name="fraction">The existing finite completed range fraction.</param>
    /// <returns>The actual determinate or generic drawing rectangle.</returns>
    private Rect GetIndicatorBounds(double width, double height, double fraction)
    {
        if (IsIndeterminate)
        {
            return GetIndeterminateBounds(width, height);
        }

        return Orientation == Orientation.Horizontal
            ? new(1, 1, width * fraction, height)
            : new(1, 1 + (height * (1 - fraction)), width, height * fraction);
    }

    /// <summary>Computes a bounded moving segment inside the existing horizontal or vertical track.</summary>
    /// <param name="width">The nonnegative interior track width.</param>
    /// <param name="height">The nonnegative interior track height.</param>
    /// <returns>The actual default feedback drawing rectangle.</returns>
    private Rect GetIndeterminateBounds(double width, double height)
    {
        const int halfSteps = FeedbackSteps / 2;
        var step = _feedbackStep <= halfSteps ? _feedbackStep : FeedbackSteps - _feedbackStep;
        var position = ((double)step / halfSteps) * (1 - SegmentFraction);
        return Orientation == Orientation.Horizontal
            ? new(1 + (width * position), 1, width * SegmentFraction, height)
            : new(1, 1 + (height * (1 - SegmentFraction - position)), width, height * SegmentFraction);
    }
}
