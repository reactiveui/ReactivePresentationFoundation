// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Provides real owner, timeline and dispatcher participants for authority tests.</summary>
public sealed partial class AnimationPublicationAuthorityTests
{
    /// <summary>Defines the untouched raw base.</summary>
    private const double BaseValue = 10D;

    /// <summary>Defines the prior animation result.</summary>
    private const double OldValue = 20D;

    /// <summary>Defines the accepted nested result.</summary>
    private const double InnerValue = 30D;

    /// <summary>Defines the older outer animation result.</summary>
    private const double NewValue = 40D;

    /// <summary>Defines the value that only an obsolete outer coercer can produce.</summary>
    private const double OuterSentinel = 25D;

    /// <summary>Defines the middle of a one-second iteration.</summary>
    private const int HalfIterationMilliseconds = 500;

    /// <summary>Defines the corresponding public progress.</summary>
    private const double HalfProgress = .5D;

    /// <summary>Defines the corresponding animation output.</summary>
    private const double HalfValue = 50D;

    /// <summary>Defines the interpolation comparison tolerance.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>Bounds isolated scenario completion without retaining a blocked foreground thread.</summary>
    private const int OwnerThreadSeconds = 10;

    /// <summary>Stores one custom-value callback, cleared before invoking application work.</summary>
    private static Action? _valueHook;

    /// <summary>Observes callbacks that must not run after their attachment was removed.</summary>
    private static Action<double>? _completedValueHook;

    /// <summary>Runs one real dependency-property validation callback.</summary>
    private static Func<bool>? _validationHook;

    /// <summary>Controls the explicit pre-notification clock failure.</summary>
    private static bool _throwTime;

    /// <summary>Runs one callback from the public virtual animation type getter.</summary>
    private static Action? _typeHook;

    /// <summary>Runs one callback before the public virtual clock time getter returns.</summary>
    private static Action? _timeHook;

    /// <summary>Creates a real immutable clock description.</summary>
    /// <param name="value">The constant output.</param>
    /// <returns>The description.</returns>
    private static ConstantAnimation Animation(double value) => new() { Output = value, Duration = TimeSpan.FromSeconds(1) };

    /// <summary>Creates a constant clock activated through the public synchronous controller entry point.</summary>
    /// <param name="value">The constant output.</param>
    /// <returns>The clock.</returns>
    private static AnimationClock Clock(double value)
    {
        var clock = Animation(value).CreateClock();
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        return clock;
    }

    /// <summary>Compares deterministic animation values without exact floating-point equality.</summary>
    /// <param name="actual">The observed value.</param>
    /// <param name="expected">The required value.</param>
    /// <returns>Whether the values agree within tolerance.</returns>
    private static bool Equal(double actual, double expected) => Math.Abs(actual - expected) < Tolerance;

    /// <summary>Arms one callback for the isolated owner-thread scenario.</summary>
    /// <param name="hook">The callback.</param>
    private static void SetValueHook(Action hook) => _valueHook = hook;

    /// <summary>Arms observation after a custom value was calculated.</summary>
    /// <param name="hook">The observer.</param>
    private static void SetCompletedValueHook(Action<double> hook) => _completedValueHook = hook;

    /// <summary>Arms one actual validation callback.</summary>
    /// <param name="hook">The callback.</param>
    private static void SetValidationHook(Func<bool> hook) => _validationHook = hook;

    /// <summary>Controls the explicit clock failure for the isolated scenario.</summary>
    /// <param name="value">Whether to throw.</param>
    private static void SetTimeFailure(bool value) => _throwTime = value;

    /// <summary>Arms one type-getter callback.</summary>
    /// <param name="hook">The callback.</param>
    private static void SetTypeHook(Action hook) => _typeHook = hook;

    /// <summary>Arms one clock-time callback.</summary>
    /// <param name="hook">The callback.</param>
    private static void SetTimeHook(Action hook) => _timeHook = hook;

    /// <summary>Checks a behavioral requirement.</summary>
    /// <param name="condition">Whether the requirement holds.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Requires an original exception without swallowing an unexpected failure.</summary>
    /// <typeparam name="TException">The required exception type.</typeparam>
    /// <param name="action">The throwing action.</param>
    private static void Expect<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException("The required exception was not thrown.");
    }

    /// <summary>Runs a scenario on its own live owner thread and closes its public dispatcher.</summary>
    /// <param name="action">The scenario.</param>
    private static void Run(Action action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                _valueHook = null;
                _completedValueHook = null;
                _validationHook = null;
                _throwTime = false;
                _typeHook = null;
                _timeHook = null;
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(OwnerThreadSeconds)), "The isolated owner thread must finish within its deadline.");
        failure?.Throw();
    }

    /// <summary>Provides one real animated property and controlled application callbacks.</summary>
    private sealed class Owner : Animatable
    {
        /// <summary>Identifies the animated value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "AnimationAuthorityValue",
            typeof(double),
            typeof(Owner),
            new(BaseValue, null, Coerce));

        /// <summary>Gets the public effective value.</summary>
        internal double Value => (double)GetValue(ValueProperty);

        /// <summary>Gets or sets one origin read callback.</summary>
        internal Action? ReadHook { get; set; }

        /// <summary>Gets or sets one coercion callback.</summary>
        internal Func<object?, object?>? CoerceHook { get; set; }

        /// <summary>Gets or sets whether nested coercion must fail.</summary>
        internal bool ThrowCoercion { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Owner();

        /// <inheritdoc/>
        protected override object? GetValueCore(DependencyProperty dp)
        {
            var hook = ReadHook;
            ReadHook = null;
            hook?.Invoke();
            return base.GetValueCore(dp);
        }

        /// <summary>Runs application coercion after real animation evaluation.</summary>
        /// <param name="target">The property owner.</param>
        /// <param name="value">The animated candidate.</param>
        /// <returns>The application candidate.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            var owner = (Owner)target;
            if (owner.ThrowCoercion)
            {
                throw new ProbeFailure();
            }

            var hook = owner.CoerceHook;
            owner.CoerceHook = null;
            return hook is null ? value : hook(value);
        }
    }

    /// <summary>Returns a constant through the genuine custom-animation extension point.</summary>
    private sealed class ConstantAnimation : AnimationTimeline
    {
        /// <summary>Identifies the cloned output.</summary>
        private static readonly DependencyProperty OutputProperty = DependencyProperty.Register("AnimationAuthorityOutput", typeof(double), typeof(ConstantAnimation), new(0D));

        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(double);

        /// <summary>Gets or sets the immutable snapshot's output.</summary>
        internal double Output { get => (double)GetValue(OutputProperty); set => SetValue(OutputProperty, value); }

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            var hook = _valueHook;
            _valueHook = null;
            hook?.Invoke();
            _completedValueHook?.Invoke(Output);
            return Output;
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ConstantAnimation();
    }

    /// <summary>Provides a real rejected clock type.</summary>
    private sealed class StringAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(string);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => string.Empty;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new StringAnimation();
    }

    /// <summary>Exposes public progress before the custom current-time callback returns.</summary>
    private sealed class TimeAnimation : AnimationTimeline
    {
        /// <inheritdoc/>
        public override Type TargetPropertyType => typeof(double);

        /// <inheritdoc/>
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) =>
            (animationClock.CurrentProgress ?? 0D) * (HalfValue / HalfProgress);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new TimeAnimation();

        /// <inheritdoc/>
        protected override Clock AllocateClock() => new TimeClock(this);
    }

    /// <summary>Throws before any public time notification.</summary>
    /// <param name="timeline">The source description.</param>
    private sealed class TimeClock(AnimationTimeline timeline) : AnimationClock(timeline)
    {
        /// <inheritdoc/>
        protected override TimeSpan GetCurrentTimeCore()
        {
            var hook = _timeHook;
            _timeHook = null;
            hook?.Invoke();
            return _throwTime ? throw new ProbeFailure() : base.GetCurrentTimeCore();
        }
    }

    /// <summary>Identifies the original application failure.</summary>
    private sealed class ProbeFailure : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeFailure"/> class.</summary>
        public ProbeFailure()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ProbeFailure"/> class.</summary>
        /// <param name="message">The failure explanation.</param>
        public ProbeFailure(string message)
            : base(message)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ProbeFailure"/> class.</summary>
        /// <param name="message">The failure explanation.</param>
        /// <param name="innerException">The original failure.</param>
        public ProbeFailure(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
