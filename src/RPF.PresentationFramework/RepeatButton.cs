// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Repeats its click event on the owning dispatcher while a gesture presses the button.</summary>
public class RepeatButton : ButtonBase
{
    /// <summary>Identifies the delay before the first repeated click, in milliseconds.</summary>
    public static readonly DependencyProperty DelayProperty = DependencyProperty.Register(
        nameof(Delay),
        typeof(int),
        typeof(RepeatButton),
        new FrameworkPropertyMetadata(GetKeyboardDelay()),
        static value => value is int delay && delay >= 0);

    /// <summary>Identifies the interval between repeated clicks, in milliseconds.</summary>
    public static readonly DependencyProperty IntervalProperty = DependencyProperty.Register(
        nameof(Interval),
        typeof(int),
        typeof(RepeatButton),
        new FrameworkPropertyMetadata(GetKeyboardSpeed()),
        static value => value is int interval && interval > 0);

    /// <summary>The step between two keyboard delay settings, in milliseconds.</summary>
    private const int KeyboardDelayStep = 250;

    /// <summary>The highest keyboard delay setting.</summary>
    private const int MaxKeyboardDelay = 3;

    /// <summary>The highest keyboard speed setting.</summary>
    private const int MaxKeyboardSpeed = 31;

    /// <summary>The repeat interval at the lowest keyboard speed, in milliseconds.</summary>
    private const int SlowestInterval = 400;

    /// <summary>The repeat interval at the highest keyboard speed, in milliseconds: one thirtieth of a second.</summary>
    private const int FastestInterval = 1000 / 30;

    /// <summary>Retains one timer and one subscription for the lifetime of the control.</summary>
    private Threading.DispatcherTimer? _timer;

    /// <summary>Tracks whether the timer is waiting for the first repeated click.</summary>
    private bool _waitingForDelay;

    /// <summary>Initializes press activation and selects the theme style of the repeat button by its type.</summary>
    static RepeatButton()
    {
        ClickModeProperty.OverrideMetadata(typeof(RepeatButton), new(ClickMode.Press));
        DefaultStyleKeyProperty.OverrideMetadata(typeof(RepeatButton), new FrameworkPropertyMetadata(typeof(RepeatButton)));
    }

    /// <summary>Gets or sets the delay before the first repeated click, in milliseconds.</summary>
    public int Delay { get => (int)GetValue(DelayProperty)!; set => SetValue(DelayProperty, value); }

    /// <summary>Gets or sets the interval between repeated clicks, in milliseconds.</summary>
    public int Interval { get => (int)GetValue(IntervalProperty)!; set => SetValue(IntervalProperty, value); }

    /// <summary>Gets the delay before a key repeats, from the keyboard delay setting: 250 to 1000 milliseconds, as WPF computes it.</summary>
    /// <returns>The delay in milliseconds.</returns>
    internal static int GetKeyboardDelay()
    {
        var delay = SystemParameters.KeyboardDelay;
        if (delay is < 0 or > MaxKeyboardDelay)
        {
            delay = 0;
        }

        return (delay + 1) * KeyboardDelayStep;
    }

    /// <summary>Gets the interval between key repeats, from the keyboard speed setting: about 33 to 400 milliseconds, as WPF computes it.</summary>
    /// <returns>The interval in milliseconds.</returns>
    internal static int GetKeyboardSpeed()
    {
        var speed = SystemParameters.KeyboardSpeed;
        if (speed is < 0 or > MaxKeyboardSpeed)
        {
            speed = MaxKeyboardSpeed;
        }

        return ((MaxKeyboardSpeed - speed) * (SlowestInterval - FastestInterval) / MaxKeyboardSpeed) + FastestInterval;
    }

    /// <summary>Creates the automation peer for this repeat button.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.RepeatButtonAutomationPeer(this);

    /// <summary>Starts or stops repeating as pressed state changes and applies timing changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsPressedProperty)
        {
            UpdateTimerState();
        }
        else if (_timer is { IsEnabled: true } &&
            ((e.Property == DelayProperty && _waitingForDelay) || (e.Property == IntervalProperty && !_waitingForDelay)))
        {
            _timer.Interval = TimeSpan.FromMilliseconds(_waitingForDelay ? Delay : Interval);
        }
    }

    /// <summary>Starts or stops the retained timer after the effective pressed state changes.</summary>
    private void UpdateTimerState()
    {
        if (IsPressed && CanActivate())
        {
            StartTimer();
            return;
        }

        _timer?.Stop();
    }

    /// <summary>Starts the initial delay without adding subscriptions for subsequent gestures.</summary>
    private void StartTimer()
    {
        if (Dispatcher.HasShutdownStarted)
        {
            CancelActivation();
            return;
        }

        if (_timer is null)
        {
            _timer = new(Threading.DispatcherPriority.Normal, Dispatcher);
            _timer.Tick += OnTimerTick;
        }

        _waitingForDelay = true;
        _timer.Interval = TimeSpan.FromMilliseconds(Delay);
        _timer.Start();
    }

    /// <summary>Repeats activation on the UI thread and switches the initial delay to the cadence.</summary>
    /// <param name="sender">The dispatcher timer.</param>
    /// <param name="args">The timer event.</param>
    private void OnTimerTick(object? sender, EventArgs args)
    {
        VerifyAccess();
        if (_timer is not { IsEnabled: true } || !IsPressed || !CanActivate())
        {
            CancelActivation();
            _timer?.Stop();
            return;
        }

        if (_waitingForDelay)
        {
            _waitingForDelay = false;
            _timer.Interval = TimeSpan.FromMilliseconds(Interval);
        }

        OnClick();
    }
}
