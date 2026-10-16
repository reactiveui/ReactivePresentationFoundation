using System.Text.Json;
using System.Windows;
using System.Windows.Media.Animation;

public static class Calls
{
    private static Action? _valueHook;
    private static Func<bool>? _validationHook;
    private static bool _countObsolete;
    private static int _obsoleteCallbacks;

    public static string Run(string scenario)
    {
        try { return Observe(scenario); }
        finally { _valueHook = null; _validationHook = null; _countObsolete = false; _obsoleteCallbacks = 0; }
    }

    private static AnimationClock Constant(double value) => new ConstantAnimation { Output = value, Duration = new Duration(TimeSpan.FromSeconds(1)) }.CreateClock();

    private static string Observe(string scenario)
    {
        var owner = new Owner();
        var other = new Owner();
        owner.ApplyAnimationClock(Owner.ValueProperty, Constant(20D));
        owner.ApplyAnimationClock(Owner.ValueProperty, Constant(15D), HandoffBehavior.Compose);
        var rejected = scenario.Contains("rejected", StringComparison.Ordinal);
        var unrelated = scenario.StartsWith("unrelated", StringComparison.Ordinal);
        var validation = scenario.StartsWith("validation", StringComparison.Ordinal);
        var removal = scenario == "detach-removal";
        var compose = scenario == "same-list-compose" || validation;
        string? nestedError = null;
        double? innerObserved = null;
        string? outerError = null;
        string? outerMessage = null;
        void Mutate()
        {
            try
            {
                if (rejected) owner.ApplyAnimationClock(Owner.ValueProperty, new WrongAnimation().CreateClock(), HandoffBehavior.Compose);
                else if (scenario == "unrelated-owner") other.ApplyAnimationClock(Owner.ValueProperty, Constant(40D));
                else if (scenario == "unrelated-property") owner.ApplyAnimationClock(Owner.OtherProperty, Constant(40D));
                else owner.ApplyAnimationClock(Owner.ValueProperty, removal ? null : Constant(40D), compose ? HandoffBehavior.Compose : HandoffBehavior.SnapshotAndReplace);
            }
            catch (Exception exception) { nestedError = exception.GetType().FullName; }
            innerObserved = owner.Value;
            _countObsolete = !compose && !rejected && !unrelated;
        }
        if (validation)
        {
            _valueHook = () => _validationHook = () => { Mutate(); return rejected; };
        }
        else _valueHook = Mutate;
        try { owner.CoerceValue(Owner.ValueProperty); }
        catch (Exception exception) { outerError = exception.GetType().FullName; outerMessage = exception.Message; }
        var cached = owner.Value;
        var obsoleteCallbacks = _obsoleteCallbacks;
        _countObsolete = false;
        owner.CoerceValue(Owner.ValueProperty);
        var refreshed = owner.Value;
        var expected = rejected || unrelated ? 15D : removal ? 10D : 40D;
        var controlValid = refreshed == expected && (rejected ? nestedError == typeof(ArgumentException).FullName : nestedError is null);
        var violation = !rejected && !unrelated && (outerError is not null || obsoleteCallbacks != 0);
        var result = JsonSerializer.Serialize(new { scenario, innerObserved, cached, refreshed, expected, nestedError, outerError, outerMessage, obsoleteCallbacks, proposedBoundaryViolation = violation, controlValid, animated = owner.HasAnimatedProperties, ownerThread = Environment.CurrentManagedThreadId, nativeWpfExecuted = false });
        owner.BeginAnimation(Owner.ValueProperty, null);
        owner.BeginAnimation(Owner.OtherProperty, null);
        other.BeginAnimation(Owner.ValueProperty, null);
        return result;
    }

    private sealed class Owner : Animatable
    {
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("ReentrantValue", typeof(double), typeof(Owner), new PropertyMetadata(10D), Validate);
        internal static readonly DependencyProperty OtherProperty = DependencyProperty.Register("OtherValue", typeof(double), typeof(Owner), new PropertyMetadata(10D));
        internal double Value => (double)GetValue(ValueProperty);
        protected override Freezable CreateInstanceCore() => new Owner();
        private static bool Validate(object value)
        {
            var hook = _validationHook;
            _validationHook = null;
            return hook?.Invoke() ?? true;
        }
    }

    private sealed class ConstantAnimation : AnimationTimeline
    {
        private static readonly DependencyProperty OutputProperty = DependencyProperty.Register("ReentrantOutput", typeof(double), typeof(ConstantAnimation), new PropertyMetadata(0D));
        internal double Output { get => (double)GetValue(OutputProperty); set => SetValue(OutputProperty, value); }
        public override Type TargetPropertyType => typeof(double);
        protected override Freezable CreateInstanceCore() => new ConstantAnimation();
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock)
        {
            var hook = _valueHook;
            _valueHook = null;
            hook?.Invoke();
            if (_countObsolete && Output == 15D) { _obsoleteCallbacks++; throw new ProbeFailure(); }
            return Output;
        }
    }

    private sealed class WrongAnimation : AnimationTimeline
    {
        public override Type TargetPropertyType => typeof(string);
        protected override Freezable CreateInstanceCore() => new WrongAnimation();
        public override object GetCurrentValue(object defaultOriginValue, object defaultDestinationValue, AnimationClock animationClock) => "invalid";
    }

    private sealed class ProbeFailure : Exception;
}
