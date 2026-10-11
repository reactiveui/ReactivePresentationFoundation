// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media.Animation;

/// <summary>Describes one independent clock's timing. Clocks capture immutable snapshots.</summary>
[RuntimeNameProperty("Name")]
public abstract class Timeline : Animatable
{
    /// <summary>Identifies the fraction of an iteration spent accelerating.</summary>
    public static readonly DependencyProperty AccelerationRatioProperty = DependencyProperty.Register(nameof(AccelerationRatio), typeof(double), typeof(Timeline), new(0D), ValidateRatio);

    /// <summary>Identifies the fraction of an iteration spent decelerating.</summary>
    public static readonly DependencyProperty DecelerationRatioProperty = DependencyProperty.Register(nameof(DecelerationRatio), typeof(double), typeof(Timeline), new(0D), ValidateRatio);

    /// <summary>Identifies the optional desired clock update rate.</summary>
    public static readonly DependencyProperty DesiredFrameRateProperty = DependencyProperty.RegisterAttached(
        "DesiredFrameRate",
        typeof(int?),
        typeof(Timeline),
        new(null),
        static value => value is null or > 0);

    /// <summary>Identifies the optional XAML identifier.</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.Register(nameof(Name), typeof(string), typeof(Timeline), new(null), ValidateName);

    /// <summary>Identifies the delay before the active interval.</summary>
    public static readonly DependencyProperty BeginTimeProperty = DependencyProperty.Register(nameof(BeginTime), typeof(TimeSpan?), typeof(Timeline), new((TimeSpan?)TimeSpan.Zero));

    /// <summary>Identifies the duration of one forward iteration.</summary>
    public static readonly DependencyProperty DurationProperty = DependencyProperty.Register(nameof(Duration), typeof(Duration), typeof(Timeline), new(Duration.Automatic));

    /// <summary>Identifies end-of-interval behavior.</summary>
    public static readonly DependencyProperty FillBehaviorProperty = DependencyProperty.Register(
        nameof(FillBehavior),
        typeof(FillBehavior),
        typeof(Timeline),
        new(FillBehavior.HoldEnd),
        static value => value is FillBehavior.HoldEnd or FillBehavior.Stop);

    /// <summary>Identifies iteration count or duration.</summary>
    public static readonly DependencyProperty RepeatBehaviorProperty = DependencyProperty.Register(
        nameof(RepeatBehavior),
        typeof(RepeatBehavior),
        typeof(Timeline),
        new(new RepeatBehavior(1)));

    /// <summary>Identifies whether each iteration returns to its beginning.</summary>
    public static readonly DependencyProperty AutoReverseProperty = DependencyProperty.Register(nameof(AutoReverse), typeof(bool), typeof(Timeline), new(false));

    /// <summary>Identifies the clock's positive finite rate.</summary>
    public static readonly DependencyProperty SpeedRatioProperty = DependencyProperty.Register(
        nameof(SpeedRatio),
        typeof(double),
        typeof(Timeline),
        new(1D),
        static value => value is double rate && double.IsFinite(rate) && rate > 0);

    /// <summary>Stores completion handlers captured by future clocks.</summary>
    private EventHandler? _completed;

    /// <summary>Stores time handlers captured by future clocks.</summary>
    private EventHandler? _timeInvalidated;

    /// <summary>Stores state handlers captured by future clocks.</summary>
    private EventHandler? _stateInvalidated;

    /// <summary>Stores speed handlers captured by future clocks.</summary>
    private EventHandler? _speedInvalidated;

    /// <summary>Stores removal handlers captured by future clocks.</summary>
    private EventHandler? _removeRequested;

    /// <summary>Initializes a new instance of the <see cref="Timeline"/> class.</summary>
    protected Timeline()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Timeline"/> class.</summary>
    /// <param name="beginTime">The delay, or null to disable activation.</param>
    protected Timeline(TimeSpan? beginTime) => BeginTime = beginTime;

    /// <summary>Initializes a new instance of the <see cref="Timeline"/> class.</summary>
    /// <param name="beginTime">The delay.</param>
    /// <param name="duration">The iteration duration.</param>
    protected Timeline(TimeSpan? beginTime, Duration duration)
        : this(beginTime) => Duration = duration;

    /// <summary>Initializes a new instance of the <see cref="Timeline"/> class.</summary>
    /// <param name="beginTime">The delay.</param>
    /// <param name="duration">The iteration duration.</param>
    /// <param name="repeatBehavior">The repetition interval.</param>
    protected Timeline(TimeSpan? beginTime, Duration duration, RepeatBehavior repeatBehavior)
        : this(beginTime, duration) => RepeatBehavior = repeatBehavior;

    /// <summary>Registers completion handlers captured by subsequently created clocks.</summary>
    public event EventHandler Completed
    {
        add
        {
            WritePreamble();
            _completed += value;
        }

        remove
        {
            WritePreamble();
            _completed -= value;
        }
    }

    /// <summary>Registers time handlers captured by subsequently created clocks.</summary>
    public event EventHandler CurrentTimeInvalidated
    {
        add
        {
            WritePreamble();
            _timeInvalidated += value;
        }

        remove
        {
            WritePreamble();
            _timeInvalidated -= value;
        }
    }

    /// <summary>Registers state handlers captured by subsequently created clocks.</summary>
    public event EventHandler CurrentStateInvalidated
    {
        add
        {
            WritePreamble();
            _stateInvalidated += value;
        }

        remove
        {
            WritePreamble();
            _stateInvalidated -= value;
        }
    }

    /// <summary>Registers speed handlers captured by subsequently created clocks.</summary>
    public event EventHandler CurrentGlobalSpeedInvalidated
    {
        add
        {
            WritePreamble();
            _speedInvalidated += value;
        }

        remove
        {
            WritePreamble();
            _speedInvalidated -= value;
        }
    }

    /// <summary>Registers removal handlers captured by subsequently created clocks.</summary>
    public event EventHandler RemoveRequested
    {
        add
        {
            WritePreamble();
            _removeRequested += value;
        }

        remove
        {
            WritePreamble();
            _removeRequested -= value;
        }
    }

    /// <summary>Gets or sets the fraction of an iteration spent accelerating.</summary>
    public double AccelerationRatio
    {
        get => (double)GetValue(AccelerationRatioProperty)!;
        set => SetValue(AccelerationRatioProperty, value);
    }

    /// <summary>Gets or sets the fraction of an iteration spent decelerating.</summary>
    public double DecelerationRatio
    {
        get => (double)GetValue(DecelerationRatioProperty)!;
        set => SetValue(DecelerationRatioProperty, value);
    }

    /// <summary>Gets or sets the optional XAML identifier.</summary>
    [DefaultValue(null)]
    [MergableProperty(false)]
#nullable disable annotations
    public string Name
#nullable restore annotations
    {
        get => (string?)GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }

    /// <summary>Gets or sets the delay; null suppresses activation.</summary>
    public TimeSpan? BeginTime
    {
        get => (TimeSpan?)GetValue(BeginTimeProperty);
        set => SetValue(BeginTimeProperty, value);
    }

    /// <summary>Gets or sets a forward iteration's duration.</summary>
    public Duration Duration
    {
        get => (Duration)GetValue(DurationProperty)!;
        set => SetValue(DurationProperty, value);
    }

    /// <summary>Gets or sets end-of-interval behavior.</summary>
    public FillBehavior FillBehavior
    {
        get => (FillBehavior)GetValue(FillBehaviorProperty)!;
        set => SetValue(FillBehaviorProperty, value);
    }

    /// <summary>Gets or sets repetition timing.</summary>
    public RepeatBehavior RepeatBehavior
    {
        get => (RepeatBehavior)GetValue(RepeatBehaviorProperty)!;
        set => SetValue(RepeatBehaviorProperty, value);
    }

    /// <summary>Gets or sets whether each iteration includes a return interval.</summary>
    [DefaultValue(false)]
    public bool AutoReverse
    {
        get => (bool)GetValue(AutoReverseProperty)!;
        set => SetValue(AutoReverseProperty, value);
    }

    /// <summary>Gets or sets a positive finite playback rate.</summary>
    [DefaultValue(1)]
    public double SpeedRatio
    {
        get => (double)GetValue(SpeedRatioProperty)!;
        set => SetValue(SpeedRatioProperty, value);
    }

    /// <summary>Reads the desired update rate captured by future clocks.</summary>
    /// <param name="timeline">The timeline to inspect.</param>
    /// <returns>The desired rate, or null for the dispatcher default.</returns>
    public static int? GetDesiredFrameRate(Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        return (int?)timeline.GetValue(DesiredFrameRateProperty);
    }

    /// <summary>Sets a desired update rate for future clocks.</summary>
    /// <remarks>Managed clock updates can be throttled, but the shared dispatcher timer and native presentation cadence are not increased by this hint.</remarks>
    /// <param name="timeline">The timeline to update.</param>
    /// <param name="desiredFrameRate">A positive rate, or null for the dispatcher default.</param>
    public static void SetDesiredFrameRate(Timeline timeline, int? desiredFrameRate)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        timeline.SetValue(DesiredFrameRateProperty, desiredFrameRate);
    }

    /// <summary>Copies base property values without running clocks.</summary>
    /// <returns>The mutable timeline.</returns>
    public new Timeline Clone() => (Timeline)base.Clone();

    /// <summary>Copies current values without running clocks.</summary>
    /// <returns>The mutable timeline.</returns>
    public new Timeline CloneCurrentValue() => (Timeline)base.CloneCurrentValue();

    /// <summary>Creates a controllable clock owned by the calling dispatcher.</summary>
    /// <returns>The independently scheduled clock.</returns>
    public Clock CreateClock() => CreateClock(true);

    /// <summary>Creates an independent clock whose timing begins at the next dispatcher tick.</summary>
    /// <param name="hasControllableRoot">Whether interactive controls are exposed.</param>
    /// <returns>The independently scheduled clock.</returns>
    public Clock CreateClock(bool hasControllableRoot)
    {
        ReadPreamble();
        var clock = AllocateClock();
        clock.Start(hasControllableRoot);
        return clock;
    }

    /// <summary>Captures timeline subscriptions for a newly allocated clock.</summary>
    /// <returns>The event handlers retained at clock creation.</returns>
    internal (EventHandler? Completed, EventHandler? Time, EventHandler? State, EventHandler? Speed, EventHandler? Remove) CaptureClockHandlers()
    {
        ReadPreamble();
        return (_completed, _timeInvalidated, _stateInvalidated, _speedInvalidated, _removeRequested);
    }

    /// <summary>Allocates the runtime clock for this timeline.</summary>
    /// <returns>The new clock.</returns>
    protected internal virtual Clock AllocateClock() => Clock.Allocate(this);

    /// <summary>Asks this timeline for its content-dependent iteration duration.</summary>
    /// <param name="clock">The clock asking for a duration.</param>
    /// <returns>The natural duration.</returns>
    protected internal Duration GetNaturalDuration(Clock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ReadPreamble();
        return GetNaturalDurationCore(clock);
    }

    /// <summary>Validates combined acceleration and deceleration before freezing.</summary>
    /// <param name="isChecking">Whether only feasibility is checked.</param>
    /// <returns>Whether the timeline can be frozen.</returns>
    protected override bool FreezeCore(bool isChecking)
    {
        if (AccelerationRatio + DecelerationRatio > 1)
        {
            throw new InvalidOperationException("AccelerationRatio and DecelerationRatio must sum to at most one.");
        }

        return base.FreezeCore(isChecking);
    }

    /// <summary>Copies base values and timeline event subscriptions into a frozen snapshot.</summary>
    /// <param name="sourceFreezable">The source timeline.</param>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyHandlers((Timeline)sourceFreezable);
    }

    /// <summary>Copies current values and timeline event subscriptions into a frozen snapshot.</summary>
    /// <param name="sourceFreezable">The source timeline.</param>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyHandlers((Timeline)sourceFreezable);
    }

    /// <summary>Reports unspecified duration for timelines without intrinsic content.</summary>
    /// <param name="clock">The clock asking for a duration.</param>
    /// <returns>Automatic; leaf clocks interpret an unresolved duration as unbounded.</returns>
    protected virtual Duration GetNaturalDurationCore(Clock clock) => Duration.Automatic;

    /// <summary>Validates an individual acceleration or deceleration fraction.</summary>
    /// <param name="value">The proposed fraction.</param>
    /// <returns>Whether the fraction is finite and in the unit interval.</returns>
    private static bool ValidateRatio(object value) => value is double ratio && ratio >= 0 && ratio <= 1;

    /// <summary>Validates WPF identifier start and continuation categories.</summary>
    /// <param name="value">The proposed name.</param>
    /// <returns>Whether the name is null, empty, or a valid identifier.</returns>
    private static bool ValidateName(object value)
    {
        if (value is not string name)
        {
            return value is null;
        }

        for (var index = 0; index < name.Length; index++)
        {
            if (!IsNameStart(name[index]) && (index == 0 || !IsNameContinuation(name[index])))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Recognizes WPF identifier leading characters.</summary>
    /// <param name="value">The UTF-16 character.</param>
    /// <returns>Whether the character can begin a name.</returns>
    private static bool IsNameStart(char value) => value == '_' || char.GetUnicodeCategory(value) is
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or
        UnicodeCategory.OtherLetter or UnicodeCategory.LetterNumber;

    /// <summary>Recognizes additional identifier continuation characters.</summary>
    /// <param name="value">The UTF-16 character.</param>
    /// <returns>Whether the character can continue a name.</returns>
    private static bool IsNameContinuation(char value) => char.GetUnicodeCategory(value) is
        UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.ModifierLetter or UnicodeCategory.DecimalDigitNumber;

    /// <summary>Preserves subscriptions only for frozen-copy operations.</summary>
    /// <param name="source">The source timeline.</param>
    private void CopyHandlers(Timeline source)
    {
        _completed = source._completed;
        _timeInvalidated = source._timeInvalidated;
        _stateInvalidated = source._stateInvalidated;
        _speedInvalidated = source._speedInvalidated;
        _removeRequested = source._removeRequested;
    }
}
