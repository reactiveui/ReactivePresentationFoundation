// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

#nullable disable

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Input.Manipulations;

/// <summary>Extrapolates translation, rotation, and proportional expansion over time.</summary>
public class InertiaProcessor2D
{
    /// <summary>The binary64 rounding epsilon used by the canonical kinematics.</summary>
    private const double RoundingEpsilon = 2.2204460492503131e-016;

    /// <summary>The cached initial horizontal translation settings.</summary>
    private readonly InitialState _initialTranslationX = new();

    /// <summary>The cached initial vertical translation settings.</summary>
    private readonly InitialState _initialTranslationY = new();

    /// <summary>The cached initial angular settings.</summary>
    private readonly InitialState _initialOrientation = new();

    /// <summary>The cached initial radius and expansion settings.</summary>
    private readonly InitialState _initialExpansion = new() { Value = 1 };

    /// <summary>The subscribed Delta callbacks.</summary>
    private EventHandler<Manipulation2DDeltaEventArgs> _deltaHandlers;

    /// <summary>The subscribed Completed callbacks.</summary>
    private EventHandler<Manipulation2DCompletedEventArgs> _completedHandlers;

    /// <summary>The timestamp from which the current trajectory is measured.</summary>
    private long _initialTimestamp;

    /// <summary>The timestamp of the previous successfully returned processing call.</summary>
    private long _previousTimestamp = -1;

    /// <summary>The publicly installed translation settings, possibly null.</summary>
    private InertiaTranslationBehavior2D _translationBehavior;

    /// <summary>The publicly installed rotation settings, possibly null.</summary>
    private InertiaRotationBehavior2D _rotationBehavior;

    /// <summary>The publicly installed expansion settings, possibly null.</summary>
    private InertiaExpansionBehavior2D _expansionBehavior;

    /// <summary>The translation target last accepted by the change callback.</summary>
    private double _desiredDisplacement = double.NaN;

    /// <summary>The translation deceleration last accepted by the change callback.</summary>
    private double _desiredDeceleration = double.NaN;

    /// <summary>The current horizontal trajectory.</summary>
    private ExtrapolationState _translationX;

    /// <summary>The current vertical trajectory.</summary>
    private ExtrapolationState _translationY;

    /// <summary>The current angular trajectory.</summary>
    private ExtrapolationState _orientation;

    /// <summary>The current radius trajectory.</summary>
    private ExtrapolationState _expansion;

    /// <summary>The processor lifecycle state, including the callback completion interval.</summary>
    private ProcessorState _processorState;

    /// <summary>Initializes a new instance of the <see cref="InertiaProcessor2D"/> class.</summary>
    public InertiaProcessor2D()
    {
        TranslationBehavior = new();
        RotationBehavior = new();
        ExpansionBehavior = new();
    }

    /// <summary>Occurs after an extrapolation step while motion continues.</summary>
    public event EventHandler<Manipulation2DDeltaEventArgs> Delta
    {
        add
        {
            EventHandler<Manipulation2DDeltaEventArgs> previous;
            EventHandler<Manipulation2DDeltaEventArgs> current = _deltaHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DDeltaEventArgs>)Delegate.Combine(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _deltaHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
        remove
        {
            EventHandler<Manipulation2DDeltaEventArgs> previous;
            EventHandler<Manipulation2DDeltaEventArgs> current = _deltaHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DDeltaEventArgs>)Delegate.Remove(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _deltaHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
    }

    /// <summary>Occurs when extrapolation finishes or is explicitly completed.</summary>
    public event EventHandler<Manipulation2DCompletedEventArgs> Completed
    {
        add
        {
            EventHandler<Manipulation2DCompletedEventArgs> previous;
            EventHandler<Manipulation2DCompletedEventArgs> current = _completedHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DCompletedEventArgs>)Delegate.Combine(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _completedHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
        remove
        {
            EventHandler<Manipulation2DCompletedEventArgs> previous;
            EventHandler<Manipulation2DCompletedEventArgs> current = _completedHandlers;
            do
            {
                previous = current;
                var updated = (EventHandler<Manipulation2DCompletedEventArgs>)Delegate.Remove(previous, value);
                current = System.Threading.Interlocked.CompareExchange(ref _completedHandlers, updated, previous);
            }
            while (!ReferenceEquals(current, previous));
        }
    }

    /// <summary>Identifies whether a dimension is absent, active, or stopped.</summary>
    private enum ExtrapolationResult
    {
        /// <summary>No initial velocity was supplied.</summary>
        Skip,

        /// <summary>The dimension is still extrapolating.</summary>
        Continue,

        /// <summary>The trajectory reached its duration or radius bound.</summary>
        Stop,
    }

    /// <summary>Tracks initialization and the public event completion interval.</summary>
    private enum ProcessorState
    {
        /// <summary>Settings need preparation before processing.</summary>
        NotInitialized,

        /// <summary>Motion may continue and initial settings are locked.</summary>
        Running,

        /// <summary>Completion is being delivered, possibly interrupted by an exception.</summary>
        Completing,

        /// <summary>Processing finished successfully.</summary>
        Completed,
    }

    /// <summary>Gets or sets the initial horizontal origin.</summary>
    public float InitialOriginX
    {
        get => (float)_initialTranslationX.Value;
        set
        {
            CheckNotRunning(nameof(InitialOriginX));
            InertiaValidation.CheckFinite(value, nameof(InitialOriginX));
            Reset();
            _initialTranslationX.Value = value;
        }
    }

    /// <summary>Gets or sets the initial vertical origin.</summary>
    public float InitialOriginY
    {
        get => (float)_initialTranslationY.Value;
        set
        {
            CheckNotRunning(nameof(InitialOriginY));
            InertiaValidation.CheckFinite(value, nameof(InitialOriginY));
            Reset();
            _initialTranslationY.Value = value;
        }
    }

    /// <summary>Gets whether extrapolation is currently running.</summary>
    public bool IsRunning => _processorState == ProcessorState.Running;

    /// <summary>Gets or sets translation settings; null selects internal defaults.</summary>
    public InertiaTranslationBehavior2D TranslationBehavior
    {
        get => _translationBehavior;
        set => SetBehavior(ref _translationBehavior, value, OnTranslationChanged, nameof(TranslationBehavior));
    }

    /// <summary>Gets or sets rotation settings; null selects internal defaults.</summary>
    public InertiaRotationBehavior2D RotationBehavior
    {
        get => _rotationBehavior;
        set => SetBehavior(ref _rotationBehavior, value, OnRotationChanged, nameof(RotationBehavior));
    }

    /// <summary>Gets or sets expansion settings; null selects internal defaults.</summary>
    public InertiaExpansionBehavior2D ExpansionBehavior
    {
        get => _expansionBehavior;
        set => SetBehavior(ref _expansionBehavior, value, OnExpansionChanged, nameof(ExpansionBehavior));
    }

    /// <summary>Processes a timestamp expressed in 100-nanosecond ticks.</summary>
    /// <param name="timestamp">The timestamp to extrapolate.</param>
    /// <returns>Whether extrapolation continues.</returns>
    public bool Process(long timestamp) => Process(timestamp, false);

    /// <summary>Processes a final timestamp and completes extrapolation.</summary>
    /// <param name="timestamp">The final timestamp.</param>
    public void Complete(long timestamp) => _ = Process(timestamp, true);

    /// <summary>Installs a translation, rotation, or expansion behavior.</summary>
    /// <param name="parameters">The behavior to install.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void SetParameters(InertiaParameters2D parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (parameters is InertiaTranslationBehavior2D translation)
        {
            TranslationBehavior = translation;
            return;
        }

        if (parameters is InertiaRotationBehavior2D rotation)
        {
            RotationBehavior = rotation;
            return;
        }

        // The base constructor is internal; these three sealed types exhaust public inputs.
        ExpansionBehavior = (InertiaExpansionBehavior2D)parameters;
    }

    /// <summary>Constructs cumulative public values without intermediate float rounding.</summary>
    /// <param name="x">The horizontal sample.</param>
    /// <param name="y">The vertical sample.</param>
    /// <param name="rotation">The angular sample.</param>
    /// <param name="expansion">The radius sample.</param>
    /// <param name="scale">The cumulative radius ratio.</param>
    /// <returns>The cumulative transform.</returns>
    private static ManipulationDelta2D Cumulative(
        in ExtrapolatedValue x,
        in ExtrapolatedValue y,
        in ExtrapolatedValue rotation,
        in ExtrapolatedValue expansion,
        double scale) =>
        new((float)x.Total, (float)y.Total, (float)rotation.Total, (float)scale, (float)scale, (float)expansion.Total, (float)expansion.Total);

    /// <summary>Applies the canonical absolute rounding threshold.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>Whether the absolute magnitude is at most binary64 rounding epsilon.</returns>
    private static bool IsZero(double value) => Math.Abs(value) <= RoundingEpsilon;

    /// <summary>Handles an unspecified or negligible vector component.</summary>
    /// <param name="value">The velocity component.</param>
    /// <param name="scale">The requested target magnitude.</param>
    /// <returns>NaN, zero, or the requested magnitude.</returns>
    private static double ScaleValue(double value, double scale)
    {
        if (double.IsNaN(value))
        {
            return double.NaN;
        }

        return IsZero(value) ? 0 : scale;
    }

    /// <summary>Projects the requested magnitude along the initial velocity vector.</summary>
    /// <param name="length">The requested nonnegative magnitude.</param>
    /// <param name="x">The horizontal velocity.</param>
    /// <param name="y">The vertical velocity.</param>
    /// <param name="resultX">The absolute horizontal component.</param>
    /// <param name="resultY">The absolute vertical component.</param>
    private static void GetAbsoluteVector(double length, double x, double y, out double resultX, out double resultY)
    {
        if (!double.IsNaN(x) && !double.IsNaN(y) && !IsZero(x) && !IsZero(y))
        {
            double scale = length / Math.Sqrt((x * x) + (y * y));
            resultX = Math.Abs(x * scale);
            resultY = Math.Abs(y * scale);
        }
        else
        {
            resultX = ScaleValue(x, length);
            resultY = ScaleValue(y, length);
        }
    }

    /// <summary>Invalidates prepared motion and restores the timestamp sentinel.</summary>
    private void Reset()
    {
        if (_processorState == ProcessorState.NotInitialized)
        {
            return;
        }

        _processorState = ProcessorState.NotInitialized;
        _previousTimestamp = unchecked(_initialTimestamp - 1);
    }

    /// <summary>Rejects changes that may not update cached settings while running.</summary>
    /// <param name="propertyName">The setting displayed in the exception.</param>
    private void CheckNotRunning(string propertyName)
    {
        if (!IsRunning)
        {
            return;
        }

        throw InertiaValidation.CannotChange(propertyName);
    }

    /// <summary>Moves the change subscription and resets motion before applying new settings.</summary>
    /// <typeparam name="T">The concrete behavior type.</typeparam>
    /// <param name="current">The installed behavior reference.</param>
    /// <param name="value">The behavior to install, possibly null.</param>
    /// <param name="handler">The cached-settings callback.</param>
    /// <param name="propertyName">The setting displayed in the notification.</param>
    private void SetBehavior<T>(ref T current, T value, Action<InertiaParameters2D, string> handler, string propertyName)
        where T : InertiaParameters2D
    {
        if (ReferenceEquals(current, value))
        {
            return;
        }

        if (current is not null)
        {
            current.Changed -= handler;
            current = null;
        }

        Reset();
        if (value is not null)
        {
            current = value;
            current.Changed += handler;
        }

        handler(current, propertyName);
    }

    /// <summary>Updates cached translation settings after a permitted notification.</summary>
    /// <param name="parameters">The installed behavior, or null for defaults.</param>
    /// <param name="propertyName">The changed setting.</param>
    private void OnTranslationChanged(InertiaParameters2D parameters, string propertyName)
    {
        CheckNotRunning(propertyName);
        Reset();
        var behavior = (InertiaTranslationBehavior2D)parameters ?? new InertiaTranslationBehavior2D();
        _desiredDeceleration = behavior.DesiredDeceleration;
        _desiredDisplacement = behavior.DesiredDisplacement;
        _initialTranslationX.Velocity = behavior.InitialVelocityX;
        _initialTranslationY.Velocity = behavior.InitialVelocityY;
    }

    /// <summary>Updates cached rotation settings after a permitted notification.</summary>
    /// <param name="parameters">The installed behavior, or null for defaults.</param>
    /// <param name="propertyName">The changed setting.</param>
    private void OnRotationChanged(InertiaParameters2D parameters, string propertyName)
    {
        CheckNotRunning(propertyName);
        Reset();
        var behavior = (InertiaRotationBehavior2D)parameters ?? new InertiaRotationBehavior2D();
        _initialOrientation.AbsoluteDeceleration = behavior.DesiredDeceleration;
        _initialOrientation.AbsoluteOffset = behavior.DesiredRotation;
        _initialOrientation.Velocity = behavior.InitialVelocity;
    }

    /// <summary>Updates cached expansion settings after a permitted notification.</summary>
    /// <param name="parameters">The installed behavior, or null for defaults.</param>
    /// <param name="propertyName">The changed setting.</param>
    private void OnExpansionChanged(InertiaParameters2D parameters, string propertyName)
    {
        CheckNotRunning(propertyName);
        Reset();
        var behavior = (InertiaExpansionBehavior2D)parameters ?? new InertiaExpansionBehavior2D();
        _initialExpansion.Value = behavior.InitialRadius;
        _initialExpansion.AbsoluteDeceleration = behavior.DesiredDeceleration;
        _initialExpansion.AbsoluteOffset = behavior.DesiredExpansionX;
        _initialExpansion.Velocity = behavior.InitialVelocityX;
    }

    /// <summary>Runs validation, initialization, extrapolation, and the lifecycle transition.</summary>
    /// <param name="timestamp">The requested timestamp.</param>
    /// <param name="forceCompleted">Whether to finish after this sample.</param>
    /// <returns>Whether this processing call reports continuing motion.</returns>
    private bool Process(long timestamp, bool forceCompleted)
    {
        if (_processorState == ProcessorState.NotInitialized)
        {
            _translationBehavior?.CheckValid();
            _expansionBehavior?.CheckValid();
            _rotationBehavior?.CheckValid();

            // Preserve the distinct previous/initial timestamp sentinel, including first timestamp zero.
            if (_previousTimestamp != _initialTimestamp && timestamp != _initialTimestamp)
            {
                Reset();
                _initialTimestamp = timestamp;
                _previousTimestamp = timestamp;
            }

            Prepare();
            _processorState = ProcessorState.Running;
        }
        else if (_processorState != ProcessorState.Running)
        {
            return false;
        }

        if (unchecked(timestamp - _previousTimestamp) < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timestamp), timestamp, "Timestamp values must not decrease.");
        }

        bool result = ExtrapolateAndRaiseEvents(timestamp, forceCompleted);

        // Exceptions from events intentionally prevent both of these updates.
        _previousTimestamp = timestamp;
        if (!result)
        {
            _processorState = ProcessorState.Completed;
        }

        return result;
    }

    /// <summary>Projects vector settings into scalar trajectories and checks for supplied velocity.</summary>
    private void Prepare()
    {
        if (!double.IsNaN(_desiredDisplacement))
        {
            GetAbsoluteVector(_desiredDisplacement, _initialTranslationX.Velocity, _initialTranslationY.Velocity, out double x, out double y);
            _initialTranslationX.AbsoluteOffset = Math.Abs(x);
            _initialTranslationY.AbsoluteOffset = Math.Abs(y);
            _initialTranslationX.AbsoluteDeceleration = double.NaN;
            _initialTranslationY.AbsoluteDeceleration = double.NaN;
        }
        else if (!double.IsNaN(_desiredDeceleration))
        {
            GetAbsoluteVector(_desiredDeceleration, _initialTranslationX.Velocity, _initialTranslationY.Velocity, out double x, out double y);
            _initialTranslationX.AbsoluteDeceleration = Math.Abs(x);
            _initialTranslationY.AbsoluteDeceleration = Math.Abs(y);
            _initialTranslationX.AbsoluteOffset = double.NaN;
            _initialTranslationY.AbsoluteOffset = double.NaN;
        }

        _translationX = new(_initialTranslationX, false);
        _translationY = new(_initialTranslationY, false);
        _orientation = new(_initialOrientation, false);
        _expansion = new(_initialExpansion, true);
        CheckHasVelocity();
    }

    /// <summary>Rejects a prepared trajectory without any supplied velocity.</summary>
    private void CheckHasVelocity()
    {
        if (_translationX.Result != ExtrapolationResult.Skip || _translationY.Result != ExtrapolationResult.Skip ||
            _orientation.Result != ExtrapolationResult.Skip || _expansion.Result != ExtrapolationResult.Skip)
        {
            return;
        }

        throw new InvalidOperationException(
            "At least one of the following must be specified: linear velocity (TranslationBehavior.InitialVelocityX or TranslationBehavior.InitialVelocityY), " +
            "angular velocity (RotationBehavior.InitialVelocity), or expansion velocity (ExpansionBehavior.InitialVelocityX or ExpansionBehavior.InitialVelocityY).");
    }

    /// <summary>Advances all dimensions before invoking the appropriate public event.</summary>
    /// <param name="timestamp">The requested timestamp.</param>
    /// <param name="forceCompleted">Whether completion was explicitly requested.</param>
    /// <returns>Whether this sample continues extrapolation.</returns>
    private bool ExtrapolateAndRaiseEvents(long timestamp, bool forceCompleted)
    {
        long elapsed = unchecked(timestamp - _initialTimestamp);
        if (elapsed < 0)
        {
            elapsed = long.MaxValue;
            forceCompleted = true;
        }

        ExtrapolatedValue x = _translationX.Advance(elapsed);
        ExtrapolatedValue y = _translationY.Advance(elapsed);
        ExtrapolatedValue rotation = _orientation.Advance(elapsed);
        ExtrapolatedValue expansion = _expansion.Advance(elapsed);
        bool completed = forceCompleted ||
            (x.Result != ExtrapolationResult.Continue && y.Result != ExtrapolationResult.Continue &&
             rotation.Result != ExtrapolationResult.Continue && expansion.Result != ExtrapolationResult.Continue);

        if (completed)
        {
            _processorState = ProcessorState.Completing;
            RaiseCompleted(x, y, rotation, expansion);
        }
        else
        {
            RaiseDelta(x, y, rotation, expansion);
        }

        return !completed;
    }

    /// <summary>Delivers the completed sample after snapshotting the subscribed callbacks.</summary>
    /// <param name="x">The horizontal sample.</param>
    /// <param name="y">The vertical sample.</param>
    /// <param name="rotation">The angular sample.</param>
    /// <param name="expansion">The radius sample.</param>
    private void RaiseCompleted(in ExtrapolatedValue x, in ExtrapolatedValue y, in ExtrapolatedValue rotation, in ExtrapolatedValue expansion)
    {
        EventHandler<Manipulation2DCompletedEventArgs> handler = _completedHandlers;
        if (handler is null)
        {
            return;
        }

        double scale = _expansion.Result == ExtrapolationResult.Skip ? 1 : expansion.Value / _expansion.InitialValue;
        ManipulationDelta2D total = Cumulative(x, y, rotation, expansion, scale);
        handler(this, new((float)x.Value, (float)y.Value, GetVelocities(), total));
    }

    /// <summary>Delivers the delta sample after snapshotting the subscribed callbacks.</summary>
    /// <param name="x">The horizontal sample.</param>
    /// <param name="y">The vertical sample.</param>
    /// <param name="rotation">The angular sample.</param>
    /// <param name="expansion">The radius sample.</param>
    private void RaiseDelta(in ExtrapolatedValue x, in ExtrapolatedValue y, in ExtrapolatedValue rotation, in ExtrapolatedValue expansion)
    {
        EventHandler<Manipulation2DDeltaEventArgs> handler = _deltaHandlers;
        if (handler is null)
        {
            return;
        }

        double scale = 1;
        double scaleDelta = 1;
        if (_expansion.Result != ExtrapolationResult.Skip)
        {
            scale *= expansion.Value / _expansion.InitialValue;
            if (!IsZero(expansion.Delta))
            {
                double previous = expansion.Value - expansion.Delta;
                scaleDelta = expansion.Value / previous;
            }
        }

        ManipulationDelta2D delta = new((float)x.Delta, (float)y.Delta, (float)rotation.Delta, (float)scaleDelta, (float)scaleDelta, (float)expansion.Delta, (float)expansion.Delta);
        ManipulationDelta2D total = Cumulative(x, y, rotation, expansion, scale);
        handler(this, new((float)x.Value, (float)y.Value, GetVelocities(), delta, total));
    }

    /// <summary>Captures velocity using the previous successful timestamp.</summary>
    /// <returns>An immutable eager velocity object, or the shared zero instance for an unset timestamp.</returns>
    private ManipulationVelocities2D GetVelocities()
    {
        // Called only while building event arguments, before user callbacks can mutate state.
        long elapsed = unchecked(_previousTimestamp - _initialTimestamp);
        return elapsed < 0
            ? ManipulationVelocities2D.Zero
            : new(_translationX.GetVelocity(elapsed), _translationY.GetVelocity(elapsed), _orientation.GetVelocity(elapsed), _expansion.GetVelocity(elapsed));
    }

    /// <summary>Captures one scalar sample without exposing mutable processor state.</summary>
    private readonly struct ExtrapolatedValue
    {
        /// <summary>Initializes a new instance of the <see cref="ExtrapolatedValue"/> struct.</summary>
        /// <param name="value">The sampled position or radius.</param>
        /// <param name="delta">The offset from the previous sample.</param>
        /// <param name="total">The offset from the initial sample.</param>
        /// <param name="result">The resulting scalar motion status.</param>
        internal ExtrapolatedValue(double value, double delta, double total, ExtrapolationResult result)
        {
            Value = value;
            Delta = delta;
            Total = total;
            Result = result;
        }

        /// <summary>Gets the sampled position or radius.</summary>
        internal double Value { get; }

        /// <summary>Gets the offset from the preceding sample.</summary>
        internal double Delta { get; }

        /// <summary>Gets the offset from the initial sample.</summary>
        internal double Total { get; }

        /// <summary>Gets the resulting scalar motion status.</summary>
        internal ExtrapolationResult Result { get; }
    }

    /// <summary>Stores settings accepted by the processor change callbacks.</summary>
    private sealed class InitialState
    {
        /// <summary>Gets or sets the initial velocity in units per millisecond.</summary>
        internal double Velocity { get; set; } = double.NaN;

        /// <summary>Gets or sets the initial position or radius.</summary>
        internal double Value { get; set; }

        /// <summary>Gets or sets the requested absolute displacement.</summary>
        internal double AbsoluteOffset { get; set; } = double.NaN;

        /// <summary>Gets or sets the requested absolute deceleration.</summary>
        internal double AbsoluteDeceleration { get; set; } = double.NaN;
    }

    /// <summary>Owns a scalar trajectory snapshot and its previous emitted value.</summary>
    private sealed class ExtrapolationState
    {
        /// <summary>The number of timestamp ticks in one millisecond.</summary>
        private const double TicksPerMillisecond = 10_000;

        /// <summary>The velocity conversion from milliseconds to timestamp ticks.</summary>
        private const double MillisecondsPerTick = 1.0 / TicksPerMillisecond;

        /// <summary>The acceleration conversion from milliseconds squared to timestamp ticks squared.</summary>
        private const double MillisecondsPerTickSquared = MillisecondsPerTick * MillisecondsPerTick;

        /// <summary>The velocity multiplier used to recover the stopping duration.</summary>
        private const int StoppingDurationMultiplier = 2;

        /// <summary>The constant acceleration integration factor.</summary>
        private const double HalfAcceleration = 0.5;

        /// <summary>Whether the physical radius lower bound applies.</summary>
        private readonly bool _isExpansion;

        /// <summary>The initial velocity in units per timestamp tick.</summary>
        private readonly double _initialVelocity;

        /// <summary>The signed total displacement.</summary>
        private readonly double _offset;

        /// <summary>The nonnegative deceleration in units per tick squared.</summary>
        private readonly double _absoluteDeceleration;

        /// <summary>The time at which unbounded extrapolation finishes.</summary>
        private readonly double _duration;

        /// <summary>The value produced by the preceding sample.</summary>
        private double _previousValue;

        /// <summary>Initializes a new instance of the <see cref="ExtrapolationState"/> class.</summary>
        /// <param name="initial">The settings to snapshot.</param>
        /// <param name="isExpansion">Whether to apply the radius lower bound.</param>
        internal ExtrapolationState(InitialState initial, bool isExpansion)
        {
            // Copy all consumed scalar inputs, so callbacks cannot alter an existing trajectory.
            _isExpansion = isExpansion;
            _initialVelocity = initial.Velocity * MillisecondsPerTick;
            InitialValue = initial.Value;
            _offset = initial.Velocity < 0 ? -initial.AbsoluteOffset : initial.AbsoluteOffset;
            _absoluteDeceleration = initial.AbsoluteDeceleration * MillisecondsPerTickSquared;
            _previousValue = InitialValue;
            Result = double.IsNaN(_initialVelocity) ? ExtrapolationResult.Skip : ExtrapolationResult.Continue;
            if (Result == ExtrapolationResult.Skip)
            {
                return;
            }

            if (IsZero(_initialVelocity))
            {
                _initialVelocity = 0;
                _duration = 0;
                _offset = 0;
                _absoluteDeceleration = 0;
                return;
            }

            if (!double.IsNaN(_offset))
            {
                _offset = NormalizeOffset(_offset);

                _duration = StoppingDurationMultiplier * Math.Abs(_offset / _initialVelocity);
                if (IsZero(_duration))
                {
                    _duration = 0;
                    _absoluteDeceleration = double.PositiveInfinity;
                }
                else
                {
                    _absoluteDeceleration = Math.Abs(_initialVelocity) / _duration;
                }
            }

            if (IsZero(_absoluteDeceleration))
            {
                _absoluteDeceleration = 0;
                _duration = double.PositiveInfinity;
                _offset = _initialVelocity > 0 ? double.PositiveInfinity : double.NegativeInfinity;
            }
            else if (double.IsNaN(_offset))
            {
                _duration = Math.Abs(_initialVelocity) / _absoluteDeceleration;
                _offset = _initialVelocity * _duration * HalfAcceleration;
            }
        }

        /// <summary>Gets the initial position or radius snapshot.</summary>
        internal double InitialValue { get; }

        /// <summary>Gets the current scalar motion status.</summary>
        internal ExtrapolationResult Result { get; private set; }

        /// <summary>Gets deceleration with the initial velocity's direction.</summary>
        private double Deceleration => _initialVelocity < 0 ? -_absoluteDeceleration : _absoluteDeceleration;

        /// <summary>Calculates velocity at the prior timestamp for an active dimension.</summary>
        /// <param name="elapsed">Ticks since initialization.</param>
        /// <returns>The scalar velocity in units per millisecond.</returns>
        internal float GetVelocity(long elapsed)
        {
            if (Result != ExtrapolationResult.Continue)
            {
                return 0;
            }

            double value = _initialVelocity - (Deceleration * elapsed);
            value *= TicksPerMillisecond;
            return (float)value;
        }

        /// <summary>Samples the trajectory and commits its scalar state before event delivery.</summary>
        /// <param name="elapsed">Ticks since initialization.</param>
        /// <returns>The position, incremental offset, cumulative offset, and motion status.</returns>
        [SuppressMessage("Compatibility", "SST1473", Justification = "The canonical clamp detection compares exact double values and must retain its NaN behavior.")]
        internal ExtrapolatedValue Advance(double elapsed)
        {
            if (Result == ExtrapolationResult.Skip)
            {
                return new(InitialValue, 0, 0, ExtrapolationResult.Skip);
            }

            if (Result == ExtrapolationResult.Stop)
            {
                return new(_previousValue, 0, _previousValue - InitialValue, ExtrapolationResult.Stop);
            }

            ExtrapolationResult action = ExtrapolationResult.Continue;
            double value = double.NaN;
            if (elapsed >= _duration)
            {
                value = Limit(InitialValue + _offset);
                elapsed = _duration;
                action = ExtrapolationResult.Stop;
            }

            if (double.IsNaN(value))
            {
                value = InitialValue + ((_initialVelocity - (Deceleration * elapsed * HalfAcceleration)) * elapsed);
                double limited = Limit(value);
                if (limited != value)
                {
                    value = limited;
                    action = ExtrapolationResult.Stop;
                }
            }

            var result = new ExtrapolatedValue(value, value - _previousValue, value - InitialValue, action);
            _previousValue = value;
            Result = action;
            return result;
        }

        /// <summary>Applies the canonical negligible-offset threshold.</summary>
        /// <param name="offset">The signed requested displacement.</param>
        /// <returns>Zero for a negligible offset, or the original displacement.</returns>
        private static double NormalizeOffset(double offset) => IsZero(offset) ? 0 : offset;

        /// <summary>Clamps only the public expansion radius constraint.</summary>
        /// <param name="value">The extrapolated radius or unbounded coordinate.</param>
        /// <returns>The value after applying the radius lower bound.</returns>
        private double Limit(double value) => _isExpansion && value < 1 ? 1 : value;
    }
}
