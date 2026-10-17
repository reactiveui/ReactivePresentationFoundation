using System.Windows;
using System.Windows.Media.Animation;

public static class Probe
{
    public static AnimationException VerifyLiveFailure(bool secondProperty = false, bool compose = false, Exception? failure = null)
    {
        var state = new State { Failure = failure ?? new InvalidOperationException("animation sentinel") };
        var target = new Target();
        var property = secondProperty ? Target.OtherProperty : Target.ValueProperty;
        var clock = new FaultAnimation(state).CreateClock();
        if (compose) target.ApplyAnimationClock(property, new FaultAnimation(new State()).CreateClock());
        target.ApplyAnimationClock(property, clock, compose ? HandoffBehavior.Compose : HandoffBehavior.SnapshotAndReplace);
        state.Throw = true;
        var exception = Capture(() => clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(250), TimeSeekOrigin.BeginTime));
        if (exception is not AnimationException wrapped) throw new InvalidOperationException("Live animation fault was not wrapped.", exception);
        Caller.Verify(wrapped, clock, property, target, state.Failure);
        return wrapped;
    }

    public static Exception Capture(Action action)
    {
        try { action(); }
        catch (Exception exception) { return exception; }
        throw new InvalidOperationException("Expected a failure.");
    }

    public sealed class State
    {
        public bool Throw;
        public Exception Failure = new InvalidOperationException("sentinel");
    }

    public sealed class FaultAnimation(State state) : AnimationTimeline
    {
        public override Type TargetPropertyType => typeof(double);
        public override object GetCurrentValue(object origin, object destination, AnimationClock clock)
        {
            if (state.Throw) throw state.Failure;
            return (clock.CurrentProgress ?? 0d) + 1d;
        }
        protected override Freezable CreateInstanceCore() => new FaultAnimation(state);
    }

    public sealed class Target : Animatable
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(double), typeof(Target), new global::System.Windows.PropertyMetadata(0d));
        public static readonly DependencyProperty OtherProperty = DependencyProperty.Register("Other", typeof(double), typeof(Target), new global::System.Windows.PropertyMetadata(0d));
        protected override Freezable CreateInstanceCore() => new Target();
    }
}
