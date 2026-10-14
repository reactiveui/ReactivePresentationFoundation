# Leaf animations

The portable animation foundation provides independently timed `DoubleAnimation` clocks and dependency-property animation on `Animatable` subclasses. A clock updates the property's effective value while preserving its underlying assignment. This is a bounded foundation for resource animation; visual-element animation integration remains separate work.

This guide describes the portable backend. Applications selecting `WindowsWpf` continue to use Microsoft WPF.

## Animate a scalar property

A concrete `Animatable` supplies its dependency property and a factory for Freezable copies:

```csharp
using System.Windows;
using System.Windows.Media.Animation;

public sealed class ScalarValue : Animatable
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ScalarValue), new(10.0));

    public double Value
    {
        get => (double)GetValue(ValueProperty)!;
        set => SetValue(ValueProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new ScalarValue();
}
```

Create and attach the clock on the target's dispatcher thread. The running UI host must service that dispatcher:

```csharp
var target = new ScalarValue();
var animation = new DoubleAnimation(100.0, new Duration(TimeSpan.FromSeconds(1)));
var clock = animation.CreateClock();
target.ApplyAnimationClock(ScalarValue.ValueProperty, clock);

// This changes the preserved base assignment while the clock remains attached.
target.Value = 20.0;
```

The replacement captures the current effective origin, initially 10. Halfway through this example's forward interval the animated value is 55, while `GetAnimationBaseValue(ScalarValue.ValueProperty)` returns 20. Removing the clock restores that current base assignment:

```csharp
clock.Controller!.Remove();
```

`BeginAnimation(property, animation)` creates and attaches a clock without exposing controls. `BeginAnimation(property, null)` removes replacement animation state. Applying animations to read-only properties or incompatible value types throws. Endpoint and output values must be finite doubles.

## Timing, handoff and control

Leaf timing supports delayed and negative begin offsets, forward duration, automatic one-second duration for fundamental animations, positive finite speed, reverse intervals, fractional/count/duration repetition, unbounded repetition, and HoldEnd or Stop filling. `DoubleAnimation` resolves explicit and implicit From/To/By endpoints and supports additive and cumulative output.

SnapshotAndReplace captures the current effective value and detaches the previous clock chain. Compose feeds each attached clock the preceding output. Stopping the sole attached clock restores the current base value while retaining its attachment. Removing an individual composed clock preserves the other clocks. Animation runs after dependency-property precedence resolution and before coercion.

A nonnull animation with `BeginTime = null` holds the current effective snapshot until removal. Compose with a null animation or null BeginTime leaves the existing chain unchanged. Local assignments made while a snapshot is held remain available when that held state is removed.

Clocks created by `CreateClock()` expose a controller. Begin, pause, resume, stop, removal, interactive speed and finite skip-to-fill operate on the creating dispatcher. `Seek` publishes on the next tick; `SeekAlignedToLastTick` publishes immediately. Duration-relative seek uses one forward iteration, including when the total repeat interval is infinite. An unresolved or infinite iteration cannot supply that seek origin, and an infinite active interval cannot skip to fill.

## Copies, freezing and lifetime

Clock descriptions are immutable Freezable snapshots. Editing the original animation after clock creation does not change that clock's parameters. `Clone()` copies base local assignments without clocks; `CloneCurrentValue()` copies effective assignments or modifier origins without clocks. An active or held value equal to the metadata default still has an animation origin and is retained by the current-value clone.

Attached clocks and held snapshots prevent freezing, including stopped attachments and output equal to the default. Remove animation state before freezing the original resource. Copies without that state can freeze when their remaining resource graph permits it. See [Freezable resources](freezable.md) for graph copying and sharing rules.

Scheduling uses one render-priority dispatcher timer per dispatcher. Elapsed monotonic time determines progress, and missed intervals do not accumulate catch-up ticks. The scheduler holds registered clocks weakly; clock callbacks hold animated targets weakly. Replacement and removal detach those callbacks. An application retaining a clock or its own event closure retains those objects normally.

A failing callback does not skip other clock subscribers or animated values in that tick. The first failure reaches the observable [dispatcher exception route](dispatcher-exceptions.md), and the timer can continue on subsequent intervals.

## Verification and remaining limits

Strict Release builds with zero warnings and errors and all 772 presentation scenarios, including 17 deterministic animation scenarios, and 84 WindowsBase scenarios pass per runtime on Linux across .NET 8–11. Coverage includes timing and control, composition/removal, coercion, clone/freeze origins, snapshot holding, weak targets/clocks/dispatchers, thread rejection, exception visibility and timer rearming. Windows and macOS runtime comparisons remain pending.

Storyboard and property-path targeting, keyframes, easing/splines, clock trees/ClockGroup/Parent, TimelineGroup and parallel timing are absent. Timeline acceleration/deceleration, Name and desired frame rates, RepeatBehaviorConverter and fundamental animated types beyond DoubleAnimation remain pending. UIElement/Visual3D entry points and shared animation storage, binding/resource-expression animation persistence are not integrated. [Forward logical MediaClock binding](media-clock-binding.md) now controls a registered native provider, with [separate actual validation](validation/media-clock-binding/README.md). Physical audio-slip coupling, synchronized clock trees and Storyboard media transport remain pending. Independent clock slipping is explicitly unsupported.

Very large timing products use double precision and can lose sub-tick detail. Exact reentrant event ordering and zero-duration/infinite-repeat edge cases still need wider reference-behavior tests. Public type/member shapes were checked against installed WPF reference metadata and selected XML/API documentation, including the [Animatable contract](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.animation.animatable). The implementation was independently authored without Microsoft implementation/private sources or guide-repository code.
