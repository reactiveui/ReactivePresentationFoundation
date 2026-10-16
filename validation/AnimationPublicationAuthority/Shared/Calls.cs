using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Animation;

public static class Calls
{
    private static Action? _valueHook;
    private static Func<object?, object?>? _coerceHook;
    private static bool _throwCoerce;
    private static bool _throwTime;

    public static string Run(string scenario)
    {
        try
        {
            return scenario switch
            {
                "accepted-replacement" => CoercionProducer(scenario, false, false, false),
                "accepted-replacement-refresh-throws" => CoercionProducer(scenario, true, false, false),
                "accepted-removal-refresh-throws" => CoercionProducer(scenario, true, true, false),
                "rejected-incompatible-clock" => CoercionProducer(scenario, false, false, true),
                "accepted-inner-during-clock-value" => ValueAttempt(false),
                "rejected-inner-during-clock-value" => ValueAttempt(true),
                "clock-accepted-before-time-notification" => ClockBeforeNotification(),
                "thread-and-shared-clock-lifetime" => ThreadAndLifetime(),
                _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
            };
        }
        finally
        {
            _valueHook = null;
            _coerceHook = null;
            _throwCoerce = false;
            _throwTime = false;
        }
    }

    private static AnimationClock Constant(double value) => new ConstantAnimation { Output = value, Duration = new Duration(TimeSpan.FromSeconds(1)) }.CreateClock();

    private static string CoercionProducer(string scenario, bool failRefresh, bool remove, bool reject)
    {
        var owner = new Owner();
        var oldClock = Constant(20D);
        owner.ApplyAnimationClock(Owner.ValueProperty, oldClock);
        var candidate = reject ? new WrongTypeAnimation().CreateClock() : Constant(40D);
        string? nestedError = null;
        double? insideCached = null;
        var insideAnimated = false;
        _coerceHook = value =>
        {
            _throwCoerce = failRefresh;
            try
            {
                owner.ApplyAnimationClock(Owner.ValueProperty, remove ? null : candidate);
            }
            catch (Exception exception)
            {
                nestedError = exception.GetType().FullName;
            }
            finally
            {
                _throwCoerce = false;
            }
            insideCached = owner.Value;
            insideAnimated = owner.HasAnimatedProperties;
            return reject ? value : 25D;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var cached = owner.Value;
        var animated = owner.HasAnimatedProperties;
        var baseValue = (double)owner.GetAnimationBaseValue(Owner.ValueProperty)!;
        owner.CoerceValue(Owner.ValueProperty);
        var refreshed = owner.Value;
        var output = JsonSerializer.Serialize(new
        {
            scenario, cached, refreshed, baseValue, animated, insideCached, insideAnimated, nestedError,
            oldClockValue = (double)oldClock.GetCurrentValue(0D, 0D),
            candidateClockValue = reject ? (double?)null : (double)candidate.GetCurrentValue(0D, 0D),
            obsoleteOuterCandidate = reject ? (double?)null : 25D,
            proposedBoundaryViolation = !reject && cached == 25D,
            controlValid = reject ? nestedError == typeof(ArgumentException).FullName && cached == 20D && refreshed == 20D && animated : refreshed == (remove ? 10D : 40D) && animated != remove,
            ownerThread = Environment.CurrentManagedThreadId,
            nativeWpfExecuted = false,
        });
        owner.BeginAnimation(Owner.ValueProperty, null);
        return output;
    }

    private static string ValueAttempt(bool reject)
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Constant(20D));
        var inner = reject ? new WrongTypeAnimation().CreateClock() : Constant(30D);
        var outer = Constant(40D);
        string? nestedError = null;
        double? innerObserved = null;
        _valueHook = () =>
        {
            try
            {
                owner.ApplyAnimationClock(Owner.ValueProperty, inner);
            }
            catch (Exception exception)
            {
                nestedError = exception.GetType().FullName;
            }
            innerObserved = owner.Value;
        };
        owner.ApplyAnimationClock(Owner.ValueProperty, outer);
        var cached = owner.Value;
        owner.CoerceValue(Owner.ValueProperty);
        var refreshed = owner.Value;
        var output = JsonSerializer.Serialize(new
        {
            scenario = reject ? "rejected-inner-during-clock-value" : "accepted-inner-during-clock-value",
            innerObserved, cached, refreshed, nestedError,
            proposedExpected = reject ? 40D : 30D,
            proposedBoundaryViolation = !reject && innerObserved == 30D && refreshed != 30D,
            controlValid = reject ? nestedError == typeof(ArgumentException).FullName && refreshed == 40D : innerObserved == 30D,
            ownerThread = Environment.CurrentManagedThreadId,
            nativeWpfExecuted = false,
        });
        owner.BeginAnimation(Owner.ValueProperty, null);
        return output;
    }

    private static string ClockBeforeNotification()
    {
        var owner = new Owner();
        var clock = new ThrowingTimeAnimation { Duration = new Duration(TimeSpan.FromSeconds(1)) }.CreateClock();
        owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        var notifications = 0;
        clock.CurrentTimeInvalidated += (_, _) => notifications++;
        string? error = null;
        _coerceHook = value =>
        {
            _throwTime = true;
            try
            {
                clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(500), TimeSeekOrigin.BeginTime);
            }
            catch (Exception exception)
            {
                error = exception.GetType().FullName;
            }
            finally
            {
                _throwTime = false;
            }
            return 25D;
        };
        owner.CoerceValue(Owner.ValueProperty);
        var cached = owner.Value;
        var progress = clock.CurrentProgress;
        var clockValue = (double)clock.GetCurrentValue(0D, 0D);
        var eventsBeforeRefresh = notifications;
        owner.CoerceValue(Owner.ValueProperty);
        var refreshed = owner.Value;
        var output = JsonSerializer.Serialize(new
        {
            scenario = "clock-accepted-before-time-notification", cached, refreshed, progress, clockValue,
            eventsBeforeRefresh, error,
            obsoleteOuterCandidate = 25D,
            proposedBoundaryViolation = cached == 25D,
            controlValid = error == typeof(ProbeFailure).FullName && progress == 0.5D && clockValue == 50D && eventsBeforeRefresh == 0,
            ownerThread = Environment.CurrentManagedThreadId,
            nativeWpfExecuted = false,
        });
        owner.BeginAnimation(Owner.ValueProperty, null);
        return output;
    }

    private static string ThreadAndLifetime()
    {
        var clock = Constant(40D);
        var live = new Owner();
        live.ApplyAnimationClock(Owner.ValueProperty, clock);
        var dead = CreateWeakOwner(clock);
        string? foreignError = null;
        var thread = new Thread(() =>
        {
            try { _ = live.Value; }
            catch (Exception exception) { foreignError = exception.GetType().FullName; }
        });
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(5));
        for (var index = 0; index < 3; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        var collected = !dead.IsAlive;
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(500), TimeSeekOrigin.BeginTime);
        var liveValue = live.Value;
        var output = JsonSerializer.Serialize(new
        {
            scenario = "thread-and-shared-clock-lifetime", joined, foreignError, deadOwnerCollected = collected,
            liveValue, liveAnimated = live.HasAnimatedProperties,
            proposedBoundaryViolation = false,
            controlValid = joined && foreignError == typeof(InvalidOperationException).FullName && collected && liveValue == 40D && live.HasAnimatedProperties,
            ownerThread = Environment.CurrentManagedThreadId,
            nativeWpfExecuted = false,
        });
        live.BeginAnimation(Owner.ValueProperty, null);
        GC.KeepAlive(clock);
        return output;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateWeakOwner(AnimationClock clock)
    {
        var owner = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        return new WeakReference(owner);
    }

    private sealed class Owner : Animatable
    {
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("ProducerProbeValue", typeof(double), typeof(Owner), new PropertyMetadata(10D, null, Coerce));
        internal double Value => (double)GetValue(ValueProperty);
        protected override Freezable CreateInstanceCore() => new Owner();
        private static object? Coerce(DependencyObject owner, object? value)
        {
            if (_throwCoerce) throw new ProbeFailure();
            var hook = _coerceHook;
            _coerceHook = null;
            return hook is null ? value : hook(value);
        }
    }

    private sealed class ConstantAnimation : AnimationTimeline
    {
        private static readonly DependencyProperty OutputProperty = DependencyProperty.Register("ProducerProbeOutput", typeof(double), typeof(ConstantAnimation), new PropertyMetadata(0D));
        internal double Output { get => (double)GetValue(OutputProperty); set => SetValue(OutputProperty, value); }
        public override Type TargetPropertyType => typeof(double);
        protected override Freezable CreateInstanceCore() => new ConstantAnimation();
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            var hook = _valueHook;
            _valueHook = null;
            hook?.Invoke();
            return Output;
        }
    }

    private sealed class WrongTypeAnimation : AnimationTimeline
    {
        public override Type TargetPropertyType => typeof(string);
        protected override Freezable CreateInstanceCore() => new WrongTypeAnimation();
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => "wrong type";
    }

    private sealed class ThrowingTimeAnimation : AnimationTimeline
    {
        public override Type TargetPropertyType => typeof(double);
        protected override Freezable CreateInstanceCore() => new ThrowingTimeAnimation();
        protected override Clock AllocateClock() => new ThrowingTimeClock(this);
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => (animationClock.CurrentProgress ?? 0D) * 100D;
    }

    private sealed class ThrowingTimeClock(AnimationTimeline timeline) : AnimationClock(timeline)
    {
        protected override TimeSpan GetCurrentTimeCore()
        {
            if (_throwTime) throw new ProbeFailure();
            return base.GetCurrentTimeCore();
        }
    }

    private sealed class ProbeFailure : Exception;
}
