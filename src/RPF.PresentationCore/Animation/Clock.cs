// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;

namespace System.Windows.Media.Animation;

/// <summary>Runs an immutable timeline on its creating dispatcher, independently or within a clock tree.</summary>
public class Clock : DispatcherObject
{
    /// <summary>The message of the failure for a slipping clock whose own timeline reverses or eases.</summary>
    private const string CanSlipOnlySimpleTimelines = "CanSlip is supported only on timelines without AutoReverse, AccelerationRatio, or DecelerationRatio.";

    /// <summary>The message of the failure for a slipping clock below a timeline that reverses or eases.</summary>
    private const string SlipOnlyWithSimpleParents = "Clocks with CanSlip cannot have parents or ancestors with AutoReverse, AccelerationRatio, or DecelerationRatio.";

    /// <summary>Defines the number of halves in a reversing cycle.</summary>
    private const int ReverseCycleMultiplier = 2;

    /// <summary>Defines the integration divisor for a linearly changing speed.</summary>
    private const double RampDivisor = 2;

    /// <summary>Reserves ticks below the rounded double representation of Int64's maximum.</summary>
    private const int TimeSpanSaturationMargin = 1024;

    /// <summary>Stores the immutable timeline snapshot.</summary>
    private readonly Timeline _timeline;

    /// <summary>Stores completion handlers and their cached invocation snapshot.</summary>
    private readonly ClockEvent _completedHandlers = new();

    /// <summary>Stores time handlers and their cached invocation snapshot.</summary>
    private readonly ClockEvent _timeHandlers = new();

    /// <summary>Stores state handlers and their cached invocation snapshot.</summary>
    private readonly ClockEvent _stateHandlers = new();

    /// <summary>Stores speed handlers and their cached invocation snapshot.</summary>
    private readonly ClockEvent _speedHandlers = new();

    /// <summary>Stores removal handlers and their cached invocation snapshot.</summary>
    private readonly ClockEvent _removeHandlers = new();

    /// <summary>Stores the timestamp of the most recent scheduled publication.</summary>
    private long? _lastFrameTimestamp;

    /// <summary>Stores the owning group for a parent-driven child.</summary>
    private ClockGroup? _parent;

    /// <summary>Stores the content-dependent forward duration.</summary>
    private Duration _naturalDuration;

    /// <summary>Stores the forward duration in timing ticks.</summary>
    private double _iterationTicks;

    /// <summary>Stores the forward and optional reverse cycle length.</summary>
    private double _cycleTicks;

    /// <summary>Stores the total finite or infinite active interval.</summary>
    private double _activeTicks;

    /// <summary>Stores optional controls for this root.</summary>
    private ClockController? _controller;

    /// <summary>Stores the most recently published timing state.</summary>
    private ClockState _state = ClockState.Stopped;

    /// <summary>Stores the current forward-iteration time.</summary>
    private TimeSpan? _currentTime;

    /// <summary>Stores the current interpolation fraction.</summary>
    private double? _progress;

    /// <summary>Stores the current signed playback speed.</summary>
    private double? _globalSpeed;

    /// <summary>Stores the one-based iteration number.</summary>
    private int? _iteration;

    /// <summary>Stores the monotonic anchor for the next advance.</summary>
    private long _lastTimestamp;

    /// <summary>Stores root time before timeline speed and delay.</summary>
    private double _position;

    /// <summary>Stores the interactive speed multiplier.</summary>
    private double _interactiveSpeed = 1;

    /// <summary>Stores a seek to apply at the next tick.</summary>
    private double? _pendingSeek;

    /// <summary>Tracks whether interactive timing is enabled.</summary>
    private bool _running;

    /// <summary>Tracks whether elapsed time is held.</summary>
    private bool _paused;

    /// <summary>Tracks initial activation until the first dispatcher timing tick.</summary>
    private bool _startupPending;

    /// <summary>Tracks an explicit restart independently of aligned seeks.</summary>
    private bool _beginPending;

    /// <summary>Tracks a stop request until the next dispatcher timing tick.</summary>
    private bool _stopPending;

    /// <summary>Tracks removal notification independently of a pending stop.</summary>
    private bool _removePending;

    /// <summary>Preserves completion queued by restarting a clock pending removal.</summary>
    private bool _removeCompletionPending;

    /// <summary>Stores a requested pause state until timing publishes it.</summary>
    private bool? _pendingPause;

    /// <summary>Stores a requested interactive rate until timing publishes it.</summary>
    private double? _pendingInteractiveSpeed;

    /// <summary>Tracks completion of the current run.</summary>
    private bool _completed;

    /// <summary>Initializes a new instance of the <see cref="Clock"/> class.</summary>
    /// <param name="timeline">The source description.</param>
    protected internal Clock(Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        _timeline = (Timeline)timeline.GetCurrentValueAsFrozen();
        _naturalDuration = _timeline is TimelineGroup ? Duration.Automatic : _timeline.GetNaturalDuration(this);
        var duration = _timeline.Duration;
        if (duration == Duration.Automatic)
        {
            duration = _naturalDuration;
        }

        _iterationTicks = duration.HasTimeSpan ? duration.TimeSpan.Ticks : double.PositiveInfinity;
        _cycleTicks = _iterationTicks * (_timeline.AutoReverse ? ReverseCycleMultiplier : 1);
        var repeat = _timeline.RepeatBehavior;
        _activeTicks = ResolveActiveTicks(repeat, _cycleTicks);
        var handlers = timeline.CaptureClockHandlers();
        _completedHandlers.Add(handlers.Completed);
        _timeHandlers.Add(handlers.Time);
        _stateHandlers.Add(handlers.State);
        _speedHandlers.Add(handlers.Speed);
        _removeHandlers.Add(handlers.Remove);
    }

    /// <summary>Occurs once when a run reaches the end of its active interval.</summary>
    public event EventHandler Completed
    {
        add
        {
            VerifyAccess();
            _completedHandlers.Add(value);
        }

        remove
        {
            VerifyAccess();
            _completedHandlers.Remove(value);
        }
    }

    /// <summary>Occurs after current time or effective timing changes.</summary>
    public event EventHandler CurrentTimeInvalidated
    {
        add
        {
            VerifyAccess();
            _timeHandlers.Add(value);
        }

        remove
        {
            VerifyAccess();
            _timeHandlers.Remove(value);
        }
    }

    /// <summary>Occurs after the clock changes active, filling, or stopped state.</summary>
    public event EventHandler CurrentStateInvalidated
    {
        add
        {
            VerifyAccess();
            _stateHandlers.Add(value);
        }

        remove
        {
            VerifyAccess();
            _stateHandlers.Remove(value);
        }
    }

    /// <summary>Occurs after speed, pause, reverse direction, or state changes.</summary>
    public event EventHandler CurrentGlobalSpeedInvalidated
    {
        add
        {
            VerifyAccess();
            _speedHandlers.Add(value);
        }

        remove
        {
            VerifyAccess();
            _speedHandlers.Remove(value);
        }
    }

    /// <summary>Requests that animated properties detach this clock.</summary>
    public event EventHandler RemoveRequested
    {
        add
        {
            VerifyAccess();
            _removeHandlers.Add(value);
        }

        remove
        {
            VerifyAccess();
            _removeHandlers.Remove(value);
        }
    }

    /// <summary>Gets interactive controls, or null for an uncontrollable clock.</summary>
    public ClockController? Controller
    {
        get
        {
            VerifyAccess();
            return _controller;
        }
    }

    /// <summary>Gets the current playback state.</summary>
    public ClockState CurrentState
    {
        get
        {
            VerifyAccess();
            return _state;
        }
    }

    /// <summary>Gets the current time within the forward iteration.</summary>
    public TimeSpan? CurrentTime
    {
        get
        {
            VerifyAccess();
            return _currentTime;
        }
    }

    /// <summary>Gets the fraction of the current forward iteration.</summary>
    public double? CurrentProgress
    {
        get
        {
            VerifyAccess();
            return _progress;
        }
    }

    /// <summary>Gets the one-based iteration number.</summary>
    public int? CurrentIteration
    {
        get
        {
            VerifyAccess();
            return _iteration;
        }
    }

    /// <summary>Gets signed effective speed, zero while paused or filling, or null while stopped.</summary>
    public double? CurrentGlobalSpeed
    {
        get
        {
            VerifyAccess();
            return _globalSpeed;
        }
    }

    /// <summary>Gets whether this clock belongs to a controllable root.</summary>
    public bool HasControllableRoot
    {
        get
        {
            VerifyAccess();
            return _parent?.HasControllableRoot ?? (_controller is not null);
        }
    }

    /// <summary>Gets whether interactive timing is paused.</summary>
    public bool IsPaused
    {
        get
        {
            VerifyAccess();
            return _paused;
        }
    }

    /// <summary>Gets the natural iteration duration.</summary>
    public Duration NaturalDuration
    {
        get
        {
            VerifyAccess();
            return _naturalDuration;
        }
    }

    /// <summary>Gets the containing clock, or null for a root.</summary>
    public Clock? Parent
    {
        get
        {
            VerifyAccess();
            return _parent;
        }
    }

    /// <summary>Gets the immutable timeline snapshot.</summary>
    public Timeline Timeline
    {
        get
        {
            VerifyAccess();
            return _timeline;
        }
    }

    /// <summary>Gets or sets the index of this clock in the scheduler list.</summary>
    internal int SchedulerIndex { get; set; } = -1;

    /// <summary>Gets or sets whether this clock has a scheduler entry.</summary>
    internal bool IsScheduled { get; set; }

    /// <summary>Gets the interactive timing multiplier.</summary>
    internal double InteractiveSpeed
    {
        get
        {
            VerifyAccess();
            return _interactiveSpeed;
        }
    }

    /// <summary>Gets the enabled timeline's end relative to its parent's iteration.</summary>
    internal Duration EndOfActivePeriod => ResolveEndOfActivePeriod();

    /// <summary>Gets whether the next scheduled interval precedes activation.</summary>
    internal bool IsWaitingForBegin => _running && _timeline.BeginTime is { } begin && _position < begin.Ticks;

    /// <summary>Gets elapsed root time before this timeline's delay and speed are applied.</summary>
    protected TimeSpan CurrentGlobalTime
    {
        get
        {
            VerifyAccess();
            return _parent is null ? ToTimeSpan(_position) : _parent.CurrentGlobalTime;
        }
    }

    /// <summary>Gets whether an interactive request requires a timing tick.</summary>
    private bool HasPendingTiming => _startupPending || _beginPending || _stopPending || _removePending ||
        _pendingSeek.HasValue || _pendingPause.HasValue || _pendingInteractiveSpeed.HasValue;

    /// <summary>Allocates a leaf clock before timing begins.</summary>
    /// <param name="timeline">The source timeline.</param>
    /// <returns>The new unscheduled leaf clock.</returns>
    internal static Clock Allocate(Timeline timeline) => new(timeline);

    /// <summary>Attaches an unscheduled child to its immutable parent tree.</summary>
    /// <param name="parent">The owning clock group.</param>
    internal void AttachToParent(ClockGroup parent) => _parent = parent;

    /// <summary>Resolves a group's natural duration after its children have been allocated.</summary>
    internal void InitializeGroupDuration()
    {
        _naturalDuration = _timeline.GetNaturalDuration(this);
        var duration = _timeline.Duration == Duration.Automatic ? _naturalDuration : _timeline.Duration;
        _iterationTicks = duration.HasTimeSpan ? duration.TimeSpan.Ticks : double.PositiveInfinity;
        _cycleTicks = _iterationTicks * (_timeline.AutoReverse ? ReverseCycleMultiplier : 1);
        _activeTicks = ResolveActiveTicks(_timeline.RepeatBehavior, _cycleTicks);
    }

    /// <summary>Publishes timing inherited from the owning group's current iteration.</summary>
    internal void UpdateFromParent()
    {
        var parent = _parent!;
        _position = parent.CurrentTime?.Ticks ?? 0;
        _running = parent.CurrentState != ClockState.Stopped;
        _paused = parent.IsPaused;
        _interactiveSpeed = parent.CurrentGlobalSpeed ?? 0;
        Evaluate();
    }

    /// <summary>Builds descendants after runtime constructors have completed.</summary>
    internal virtual void BuildTree()
    {
    }

    /// <summary>Validates synchronized timing support before activation.</summary>
    internal virtual void ValidateTree()
    {
        if (!GetCanSlip() || (_parent is not null && !_timeline.BeginTime.HasValue) || _iterationTicks == 0)
        {
            return;
        }

        if (HasComplexTiming(_timeline))
        {
            throw new NotSupportedException(CanSlipOnlySimpleTimelines);
        }

        for (var current = _parent; current is not null; current = current._parent)
        {
            if (HasComplexTiming(current._timeline))
            {
                throw new InvalidOperationException(SlipOnlyWithSimpleParents);
            }
        }
    }

    /// <summary>Lets a clock that can slip hold back the time it advances when its media source falls behind, as <c>Clock.ComputeSyncSlip</c> does for a synchronized clock.</summary>
    /// <param name="advanceTicks">The ticks the monotonic timer advanced since the previous tick, scaled by the interactive speed.</param>
    /// <returns>The ticks the clock advances; the argument unless the clock slips.</returns>
    internal virtual double ApplySlip(double advanceTicks) => advanceTicks;

    /// <summary>Publishes timing to descendants when present.</summary>
    /// <param name="failure">The first callback failure.</param>
    internal virtual void UpdateChildren(ref ExceptionDispatchInfo? failure)
    {
    }

    /// <summary>Delivers removal to descendants when present.</summary>
    /// <param name="failure">The first callback failure.</param>
    internal virtual void RemoveChildren(ref ExceptionDispatchInfo? failure)
    {
    }

    /// <summary>Forwards explicit time discontinuities to descendants when present.</summary>
    internal virtual void DiscontinueChildren()
    {
    }

    /// <summary>Accepts a seek or restart inherited from the root.</summary>
    internal void DiscontinueFromParent()
    {
        DiscontinuousTimeMovement();
        DiscontinueChildren();
    }

    /// <summary>Refreshes ancestor durations before publishing updated tree state.</summary>
    internal void PublishDurationChange()
    {
        if (_parent is not null)
        {
            _parent.RefreshNaturalDuration();
        }
        else
        {
            Evaluate();
        }
    }

    /// <summary>Queues the beginning of a new run for the next timing tick.</summary>
    internal void Begin()
    {
        VerifyAccess();
        _removeCompletionPending |= _removePending;
        _beginPending = true;
        _startupPending = false;
        _stopPending = false;
        _pendingSeek = null;
        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Holds timing at the current root position.</summary>
    internal void Pause()
    {
        VerifyAccess();
        _pendingPause = true;
        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Queues stopping and detachment for the next timing tick.</summary>
    internal void Remove()
    {
        VerifyAccess();
        _removePending = true;
        Stop();
    }

    /// <summary>Delivers committed removal to this clock and its descendants.</summary>
    /// <param name="failure">The first callback failure.</param>
    internal void PublishRemoval(ref ExceptionDispatchInfo? failure)
    {
        RemoveChildren(ref failure);
        InvokeHandlers(_removeHandlers, ref failure);
    }

    /// <summary>Resolves genuine media metadata without changing the immutable timeline's explicit duration.</summary>
    /// <param name="duration">The generation-validated natural stream duration, including Automatic when unknown.</param>
    internal void ResolveMediaDuration(Duration duration)
    {
        VerifyAccess();
        if (_naturalDuration == duration)
        {
            return;
        }

        _naturalDuration = duration;
        var effective = _timeline.Duration == Duration.Automatic ? duration : _timeline.Duration;
        _iterationTicks = effective.HasTimeSpan ? effective.TimeSpan.Ticks : double.PositiveInfinity;
        _cycleTicks = _iterationTicks * (_timeline.AutoReverse ? ReverseCycleMultiplier : 1);
        _activeTicks = ResolveActiveTicks(_timeline.RepeatBehavior, _cycleTicks);
        PublishDurationChange();
    }

    /// <summary>Queues resume from a new monotonic anchor for the next dispatcher timing tick.</summary>
    internal void Resume()
    {
        VerifyAccess();
        _pendingPause = false;
        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Validates and queues or publishes a root-time movement.</summary>
    /// <param name="offset">The local-time seek offset.</param>
    /// <param name="origin">The seek origin or preserved animation origin.</param>
    /// <param name="immediate">Whether the seek publishes immediately.</param>
    internal void Seek(TimeSpan offset, TimeSeekOrigin origin, bool immediate)
    {
        VerifyAccess();
        if (origin is not (TimeSeekOrigin.BeginTime or TimeSeekOrigin.Duration))
        {
            throw new ArgumentOutOfRangeException(nameof(origin));
        }

        if (origin == TimeSeekOrigin.Duration && !double.IsFinite(_iterationTicks))
        {
            throw new InvalidOperationException("An unresolved or unbounded iteration cannot be used as a seek origin.");
        }

        var local = offset.Ticks + (origin == TimeSeekOrigin.Duration ? _iterationTicks : 0);
        if (local < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        var position = (_timeline.BeginTime?.Ticks ?? 0) + (local / _timeline.SpeedRatio);
        if (immediate)
        {
            _startupPending = false;
            _stopPending = false;
            _running = true;
            _completed = false;
            _position = position;
            DiscontinuousTimeMovement();
            DiscontinueChildren();
            Evaluate();
        }
        else
        {
            _pendingSeek = position;
            AnimationScheduler.Get(Dispatcher).Register(this);
        }
    }

    /// <summary>Validates and applies an interactive timing rate.</summary>
    /// <param name="value">The requested value.</param>
    internal void SetInteractiveSpeed(double value)
    {
        VerifyAccess();
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        if (!double.IsFinite(value * _timeline.SpeedRatio))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "The combined timeline and interactive speed must be finite.");
        }

        _pendingInteractiveSpeed = value;
        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Moves to the finite active interval endpoint.</summary>
    internal void SkipToFill()
    {
        VerifyAccess();
        if (!double.IsFinite(_activeTicks))
        {
            throw new InvalidOperationException("An unbounded clock has no fill interval.");
        }

        _pendingSeek = (_timeline.BeginTime?.Ticks ?? 0) + (_activeTicks / _timeline.SpeedRatio);
        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Validates leaf scheduling and initializes optional controls.</summary>
    /// <param name="controllable">Whether root controls are exposed.</param>
    internal void Start(bool controllable)
    {
        VerifyAccess();
        BuildTree();
        ValidateTree();

        _controller = controllable ? new ClockController(this) : null;
        _startupPending = _timeline.BeginTime.HasValue;
        if (!_startupPending)
        {
            return;
        }

        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Stops producing values and releases scheduled work.</summary>
    internal void Stop()
    {
        VerifyAccess();
        _stopPending = true;
        _startupPending = false;
        _beginPending = false;
        _pendingSeek = null;
        AnimationScheduler.Get(Dispatcher).Register(this);
    }

    /// <summary>Advances monotonic time and publishes timing changes.</summary>
    internal void Tick()
    {
        VerifyAccess();
        var now = Dispatcher.TimeProvider.GetTimestamp();
        var rate = Timeline.GetDesiredFrameRate(_timeline);
        if (!HasPendingTiming && rate.HasValue && _lastFrameTimestamp.HasValue &&
            Dispatcher.TimeProvider.GetElapsedTime(_lastFrameTimestamp.Value, now).TotalSeconds < 1D / rate.Value)
        {
            return;
        }

        _lastFrameTimestamp = now;
        var previousState = _state;
        var remove = _removePending;
        var completeRemoval = _removeCompletionPending || (remove && _stopPending && previousState == ClockState.Active);
        _removePending = false;
        _removeCompletionPending = false;
        Advance();
        PublishTick(previousState, remove, completeRemoval);
    }

    /// <summary>Resets the monotonic timing anchor after an explicit seek or restart.</summary>
    protected virtual void DiscontinuousTimeMovement() => _lastTimestamp = Dispatcher.TimeProvider.GetTimestamp();

    /// <summary>Reports whether this clock requires external synchronized time slipping.</summary>
    /// <returns>False for independently scheduled leaf clocks.</returns>
    protected virtual bool GetCanSlip() => false;

    /// <summary>Reads the current active iteration time for a derived clock.</summary>
    /// <returns>The computed time within this iteration.</returns>
    protected virtual TimeSpan GetCurrentTimeCore() => _currentTime ?? throw new InvalidOperationException("A stopped clock has no current time.");

    /// <summary>Resets the monotonic timing anchor at a speed transition.</summary>
    [SuppressMessage(
        "StyleSharp",
        "SST2318",
        Justification = "Verified WPF Clock declares independent protected virtual speed/discontinuity hooks; one must not invoke a derived override of the other.")]
    protected virtual void SpeedChanged() => _lastTimestamp = Dispatcher.TimeProvider.GetTimestamp();

    /// <summary>Releases scheduled work when stopped outside a pending begin delay.</summary>
    protected virtual void Stopped()
    {
        if (IsWaitingForBegin)
        {
            return;
        }

        AnimationScheduler.Get(Dispatcher).Unregister(this);
    }

    /// <summary>Tells whether a timeline reverses or eases, which a clock that slips does not support.</summary>
    /// <param name="timeline">The timeline.</param>
    /// <returns>Whether the timeline has <c>AutoReverse</c>, an acceleration ratio or a deceleration ratio.</returns>
    private static bool HasComplexTiming(Timeline timeline) => timeline.AutoReverse || timeline.AccelerationRatio > 0 || timeline.DecelerationRatio > 0;

    /// <summary>Calculates the total active interval from repetition mode.</summary>
    /// <param name="repeat">The repetition mode.</param>
    /// <param name="cycleTicks">The complete forward and reverse cycle.</param>
    /// <returns>The finite interval or positive infinity.</returns>
    private static double ResolveActiveTicks(RepeatBehavior repeat, double cycleTicks)
    {
        if (repeat.HasDuration)
        {
            return repeat.Duration.Ticks;
        }

        if (!repeat.HasCount)
        {
            return double.PositiveInfinity;
        }

        return cycleTicks == 0 || repeat.Count == 0 ? 0 : cycleTicks * repeat.Count;
    }

    /// <summary>Saturates a nonnegative timing value into the supported TimeSpan range.</summary>
    /// <param name="ticks">The nonnegative timing value.</param>
    /// <returns>The saturated finite time.</returns>
    private static TimeSpan ToTimeSpan(double ticks) => TimeSpan.FromTicks((long)Math.Clamp(ticks, 0, (double)long.MaxValue - TimeSpanSaturationMargin));

    /// <summary>Publishes a committed tick and delivers removal even after callback failure.</summary>
    /// <param name="previousState">The state before the tick.</param>
    /// <param name="remove">Whether removal was requested before the tick.</param>
    /// <param name="completeRemoval">Whether the ordered requests queued removal completion.</param>
    private void PublishTick(ClockState previousState, bool remove, bool completeRemoval)
    {
        ExceptionDispatchInfo? failure = null;
        var completed = false;
        try
        {
            if (_running || previousState != ClockState.Stopped)
            {
                Evaluate(out completed);
            }
            else
            {
                AnimationScheduler.Get(Dispatcher).Unregister(this);
            }
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        if (remove)
        {
            if (completeRemoval && !completed)
            {
                InvokeHandlers(_completedHandlers, ref failure);
            }

            PublishRemoval(ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Advances root time or applies a pending seek.</summary>
    private void Advance()
    {
        var now = Dispatcher.TimeProvider.GetTimestamp();
        var restart = _startupPending || _beginPending;
        _startupPending = false;
        _beginPending = false;
        if (restart)
        {
            _running = true;
            _paused = false;
            _completed = false;
            _position = 0;
            DiscontinuousTimeMovement();
            DiscontinueChildren();
        }

        if (_pendingSeek.HasValue)
        {
            _running = true;
            _completed = false;
            ApplyPendingSeek();
        }
        else if (!restart && _running && !_paused)
        {
            _position = Math.Min(double.MaxValue, _position + ApplySlip(Dispatcher.TimeProvider.GetElapsedTime(_lastTimestamp, now).Ticks * _interactiveSpeed));
        }

        ApplyPendingControls();
        _lastTimestamp = now;
    }

    /// <summary>Commits requested pause, interactive speed, and stop state.</summary>
    private void ApplyPendingControls()
    {
        if (_pendingPause is { } paused)
        {
            _paused = paused;
            _pendingPause = null;
        }

        if (_pendingInteractiveSpeed is { } speed)
        {
            _interactiveSpeed = speed;
            _pendingInteractiveSpeed = null;
        }

        if (!_stopPending)
        {
            return;
        }

        _running = false;
        _stopPending = false;
    }

    /// <summary>Applies the requested root position and refreshes its anchor.</summary>
    private void ApplyPendingSeek()
    {
        if (_pendingSeek is not { } position)
        {
            return;
        }

        _position = position;
        _pendingSeek = null;
        DiscontinuousTimeMovement();
        DiscontinueChildren();
    }

    /// <summary>Resolves repeat position, reverse direction, and interpolation progress.</summary>
    /// <param name="local">The elapsed active-interval time.</param>
    /// <param name="ended">Whether the finite active interval has ended.</param>
    private void CalculateIteration(double local, bool ended)
    {
        var reverse = false;
        var speedFactor = 1D;
        if (double.IsPositiveInfinity(_iterationTicks))
        {
            _iteration = 1;
            _progress = 0;
            _currentTime = ToTimeSpan(local);
        }
        else if (_cycleTicks == 0)
        {
            _iteration = 1;
            _progress = _timeline.AutoReverse ? 0 : 1;
            _currentTime = TimeSpan.Zero;
        }
        else
        {
            var iteration = ended ? Math.Max(1, Math.Ceiling(local / _cycleTicks)) : Math.Floor(local / _cycleTicks) + 1;
            var phase = Math.Clamp(local - ((iteration - 1) * _cycleTicks), 0, _cycleTicks);
            reverse = _timeline.AutoReverse && phase > _iterationTicks;
            var forwardTicks = reverse ? _cycleTicks - phase : phase;
            _iteration = (int)Math.Min(int.MaxValue, iteration);
            var linearProgress = Math.Clamp(forwardTicks / _iterationTicks, 0, 1);
            (_progress, speedFactor) = CalculateRamp(linearProgress);
            _currentTime = ResolveRampTime(forwardTicks);
        }

        _globalSpeed = ResolveGlobalSpeed(speedFactor, reverse);
    }

    /// <summary>Resolves the reported speed independently of a zero interactive rate.</summary>
    /// <param name="speedFactor">The instantaneous acceleration multiplier.</param>
    /// <param name="reverse">Whether the current phase runs backwards.</param>
    /// <returns>The speed published with the calculated iteration.</returns>
    private double ResolveGlobalSpeed(double speedFactor, bool reverse)
    {
        if (_paused || _state == ClockState.Filling)
        {
            return 0;
        }

        return _interactiveSpeed == 0 ? _globalSpeed ?? _timeline.SpeedRatio : _timeline.SpeedRatio * _interactiveSpeed * speedFactor * (reverse ? -1 : 1);
    }

    /// <summary>Preserves unmodified tick precision when no ramps are requested.</summary>
    /// <param name="forwardTicks">The uneased forward time.</param>
    /// <returns>The eased current time.</returns>
    private TimeSpan ResolveRampTime(double forwardTicks) =>
        ToTimeSpan(_timeline.AccelerationRatio == 0 && _timeline.DecelerationRatio == 0 ? forwardTicks : _progress!.Value * _iterationTicks);

    /// <summary>Integrates the piecewise linear acceleration profile and calculates its instantaneous speed.</summary>
    /// <param name="progress">The uneased forward fraction.</param>
    /// <returns>The eased fraction and speed relative to uniform playback.</returns>
    private (double Progress, double Speed) CalculateRamp(double progress)
    {
        var acceleration = _timeline.AccelerationRatio;
        var deceleration = _timeline.DecelerationRatio;
        var maximumSpeed = 1 / (1 - ((acceleration + deceleration) / RampDivisor));
        if (acceleration > 0 && progress < acceleration)
        {
            var speed = maximumSpeed * progress / acceleration;
            return (progress * speed / RampDivisor, speed);
        }

        if (deceleration > 0 && progress > 1 - deceleration)
        {
            var remaining = 1 - progress;
            var speed = maximumSpeed * remaining / deceleration;
            return (1 - (remaining * speed / RampDivisor), speed);
        }

        return ((progress - (acceleration / RampDivisor)) * maximumSpeed, maximumSpeed);
    }

    /// <summary>Publishes the current state, time, speed, and completion transitions.</summary>
    private void Evaluate() => Evaluate(out _);

    /// <summary>Publishes timing transitions and records natural completion before its callbacks.</summary>
    /// <param name="completed">Whether this evaluation delivers natural completion.</param>
    private void Evaluate(out bool completed)
    {
        completed = false;
        var previousState = _state;
        var previousSpeed = _globalSpeed;
        var begin = _timeline.BeginTime;
        var local = Math.Clamp((_position - (begin?.Ticks ?? 0)) * _timeline.SpeedRatio, -double.MaxValue, double.MaxValue);
        var ended = HasEnded(begin.HasValue, local);
        _state = ResolveState(begin.HasValue, local, ended);
        if (_state == ClockState.Stopped)
        {
            _currentTime = null;
            _progress = null;
            _iteration = null;
            _globalSpeed = null;
            AcceptTimingMutation();
        }
        else
        {
            CalculateIteration(Math.Min(local, _activeTicks), ended);
            AcceptTimingMutation();
        }

        var complete = ended && !_completed;
        _completed = ended;
        UpdateScheduling(local, begin.HasValue);
        ExceptionDispatchInfo? failure = null;
        UpdateChildren(ref failure);

        PublishStateTransition(previousState, ref failure);
        PublishSpeedTransition(previousSpeed, ref failure);

        InvokeHandlers(_timeHandlers, ref failure);
        if (complete)
        {
            completed = true;
            InvokeHandlers(_completedHandlers, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Records accepted timing fields before any virtual or public event callback.</summary>
    private void AcceptTimingMutation()
    {
        if (!DependencyObject.HasActiveValuePublication)
        {
            return;
        }

        foreach (var handler in _timeHandlers.Snapshot)
        {
            if (handler.Target is AnimationStore.ClockBinding binding)
            {
                binding.AcceptTimingMutation(this);
            }
        }
    }

    /// <summary>Delivers a stable subscription snapshot and preserves the first failure.</summary>
    /// <param name="handlers">The cached event subscription set.</param>
    /// <param name="failure">The first callback failure, if any.</param>
    private void InvokeHandlers(ClockEvent handlers, ref ExceptionDispatchInfo? failure)
    {
        foreach (var handler in handlers.Snapshot)
        {
            try
            {
                handler(this, EventArgs.Empty);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }
    }

    /// <summary>Delivers speed callbacks after committing a speed transition.</summary>
    /// <param name="previousSpeed">The previously published speed.</param>
    /// <param name="failure">The first publication failure.</param>
    private void PublishSpeedTransition(double? previousSpeed, ref ExceptionDispatchInfo? failure)
    {
        if (Nullable.Equals(previousSpeed, _globalSpeed))
        {
            return;
        }

        try
        {
            SpeedChanged();
        }
        catch (Exception exception)
        {
            failure ??= ExceptionDispatchInfo.Capture(exception);
        }

        InvokeHandlers(_speedHandlers, ref failure);
    }

    /// <summary>Delivers state callbacks after committing a state transition.</summary>
    /// <param name="previousState">The previously published state.</param>
    /// <param name="failure">The first publication failure.</param>
    private void PublishStateTransition(ClockState previousState, ref ExceptionDispatchInfo? failure)
    {
        if (previousState == _state)
        {
            return;
        }

        if (_state == ClockState.Stopped)
        {
            try
            {
                Stopped();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        InvokeHandlers(_stateHandlers, ref failure);
    }

    /// <summary>Resolves the enabled timeline's end relative to its parent.</summary>
    /// <returns>The resolved or unresolved end duration.</returns>
    private Duration ResolveEndOfActivePeriod()
    {
        if (_timeline.BeginTime is not { } begin)
        {
            return new(TimeSpan.Zero);
        }

        var duration = _timeline.Duration == Duration.Automatic ? _naturalDuration : _timeline.Duration;
        if (duration == Duration.Automatic)
        {
            return Duration.Automatic;
        }

        var ticks = begin.Ticks + (_activeTicks / _timeline.SpeedRatio);
        return double.IsPositiveInfinity(ticks) ? Duration.Forever : new(ToTimeSpan(Math.Max(0, ticks)));
    }

    /// <summary>Determines whether this clock or its parent has reached fill.</summary>
    /// <param name="hasBegin">Whether activation is enabled.</param>
    /// <param name="local">The elapsed local ticks.</param>
    /// <returns>Whether the active interval has ended.</returns>
    private bool HasEnded(bool hasBegin, double local) => _running && hasBegin &&
        (_parent?.CurrentState == ClockState.Filling || (double.IsFinite(_activeTicks) && local >= _activeTicks));

    /// <summary>Resolves stopped, active, and filling timing states.</summary>
    /// <param name="hasBegin">Whether activation is enabled.</param>
    /// <param name="local">The time since activation.</param>
    /// <param name="ended">Whether the active interval has ended.</param>
    /// <returns>The effective playback state.</returns>
    private ClockState ResolveState(bool hasBegin, double local, bool ended)
    {
        if (!_running || !hasBegin || local < 0 || (ended && _timeline.FillBehavior == FillBehavior.Stop))
        {
            return ClockState.Stopped;
        }

        return ended ? ClockState.Filling : ClockState.Active;
    }

    /// <summary>Registers only clocks that need a subsequent timing tick.</summary>
    /// <param name="local">The elapsed active-interval time.</param>
    /// <param name="hasBegin">Whether activation is enabled.</param>
    private void UpdateScheduling(double local, bool hasBegin)
    {
        if (_parent is not null)
        {
            return;
        }

        var needsTick = HasPendingTiming || (_running && !_paused && hasBegin && local < _activeTicks);
        var scheduler = AnimationScheduler.Get(Dispatcher);
        if (needsTick)
        {
            scheduler.Register(this);
        }
        else
        {
            scheduler.Unregister(this);
        }
    }

    /// <summary>Provides owner-thread animation state.</summary>
    private sealed class ClockEvent
    {
        /// <summary>Stores the event subscription chain.</summary>
        private EventHandler? _handlers;

        /// <summary>Gets the cached subscription snapshot without allocating during a tick.</summary>
        internal EventHandler[] Snapshot { get; private set; } = [];

        /// <summary>Adds a handler and rebuilds its invocation snapshot.</summary>
        /// <param name="handler">The subscription to add or remove.</param>
        internal void Add(EventHandler? handler)
        {
            _handlers += handler;
            RefreshSnapshot();
        }

        /// <summary>Stops timing and delivers all detach requests even after callback failure.</summary>
        /// <param name="handler">The subscription to add or remove.</param>
        internal void Remove(EventHandler? handler)
        {
            _handlers -= handler;
            RefreshSnapshot();
        }

        /// <summary>Converts the event invocation list once when subscriptions change.</summary>
        private void RefreshSnapshot()
        {
            var handlers = _handlers?.GetInvocationList();
            if (handlers is null)
            {
                Snapshot = [];
                return;
            }

            var snapshot = new EventHandler[handlers.Length];
            for (var index = 0; index < handlers.Length; index++)
            {
                snapshot[index] = (EventHandler)handlers[index];
            }

            Snapshot = snapshot;
        }
    }
}
