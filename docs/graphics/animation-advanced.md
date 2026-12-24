# Advanced animation

[Docs](../README.md) > [Graphics](README.md) > Advanced animation

**In one line:** add key frames, easing, paths, clocks and your own animation types.

Read [Animation](animation.md) first. This page also covers code that runs on every frame.

> [!IMPORTANT]
> **Limit: create key frames, easing and path animations in C#.** The portable XAML compiler does not accept them yet.

## Move through several values

A key frame is a value that the animation must reach at a set time.

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

var steps = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(3) };
steps.KeyFrames.Add(new LinearDoubleKeyFrame(100, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1))));
steps.KeyFrames.Add(new DiscreteDoubleKeyFrame(200, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2))));
steps.KeyFrames.Add(new SplineDoubleKeyFrame(
    300, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3)), new KeySpline(0.6, 0, 0.4, 1)));

box.BeginAnimation(Canvas.LeftProperty, steps);
```

| Key frame | How it reaches the value |
| --- | --- |
| `Linear...` | At a steady speed. |
| `Discrete...` | It jumps at the key time. |
| `Spline...` | Along a speed curve set by `KeySpline`. |
| `Easing...` | With an easing function. |

There are key frame types for other value types too, such as `ColorAnimationUsingKeyFrames` and `ObjectAnimationUsingKeyFrames`. The object version can switch `Visibility` or swap a brush.

## Speed up and slow down

An easing function is a rule that changes the speed during an animation.

```csharp
var grow = new DoubleAnimation(300, TimeSpan.FromSeconds(1))
{
    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
};
box.BeginAnimation(FrameworkElement.WidthProperty, grow);
```

| Easing function | Feel |
| --- | --- |
| `QuadraticEase`, `CubicEase`, `QuarticEase`, `QuinticEase` | Gentle to sharp acceleration. |
| `SineEase`, `CircleEase`, `ExponentialEase`, `PowerEase` | Other curve shapes. |
| `BackEase` | Overshoots, then returns. |
| `BounceEase` | Bounces at the end. |
| `ElasticEase` | Springs back and forth. |

`EasingMode` is `EaseIn` (change the start), `EaseOut` (change the end) or `EaseInOut`.

`AccelerationRatio` and `DecelerationRatio` give a simple speed-up or slow-down without an easing function.

## Move along a path

Path animations follow a `PathGeometry`. See [Geometry](geometry.md).

```csharp
using System.Windows.Media;

var route = PathGeometry.CreateFromGeometry(Geometry.Parse("M 0,100 C 100,0 200,200 300,100"));

var move = new PointAnimationUsingPath
{
    PathGeometry = route,
    Duration = TimeSpan.FromSeconds(3),
};
dot.BeginAnimation(EllipseGeometry.CenterProperty, move);
```

`dot` is an `EllipseGeometry` in a `Path` shape. See [Shapes](shapes.md).

| Type | Animates |
| --- | --- |
| `DoubleAnimationUsingPath` | One number: `Source` picks `X`, `Y` or `Angle`. |
| `PointAnimationUsingPath` | A `Point`. |
| `MatrixAnimationUsingPath` | A `Matrix`. `DoesRotateWithTangent` turns the object to face the way it moves. |

## Control a running animation

A clock is the running copy of an animation. A timeline is the description: its duration, repeat and other timing. One timeline can create many clocks.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    timeline(["1. Timeline: the description"]):::view
    clock(["2. Clock: the running copy"]):::model
    property(["3. The property changes on screen"]):::view
    timeline -->|"CreateClock"| clock
    clock -->|"ApplyAnimationClock"| property
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

```csharp
var timeline = new DoubleAnimation(0, 200, TimeSpan.FromSeconds(4));
AnimationClock clock = timeline.CreateClock();
box.ApplyAnimationClock(Canvas.LeftProperty, clock);

clock.Controller!.Pause();
clock.Controller.Seek(TimeSpan.FromSeconds(2), TimeSeekOrigin.BeginTime);
clock.Controller.Resume();
clock.Controller.Remove();   // the property returns to its own value
```

> [!WARNING]
> **Watch out: changing an animation after you start it does nothing.** The clock works from a frozen copy of the timeline. Start the animation again to use the change.

The controller also has `Stop`, `SkipToFill` and `SpeedRatio`. When a storyboard starts with `isControllable: true`, use its `Pause`, `Resume` and `Seek` methods.

`Timeline.SetDesiredFrameRate(timeline, 30)` asks for fewer updates for a busy scene.

## Choose what happens when animations overlap

`BeginAnimation` takes a `HandoffBehavior`.

| Value | Result |
| --- | --- |
| `SnapshotAndReplace` | The default. The new animation replaces the old one from the current value. |
| `Compose` | The new animation joins the old ones. |

## Run code on every frame

`CompositionTarget.Rendering` is a static event that fires before each frame. Use it for physics or games, where each frame depends on the last. For movement with a known start and end, use an [animation](animation.md) instead.

> [!WARNING]
> **Watch out: a forgotten subscription keeps running.** The application keeps drawing while you are subscribed. Dispose the subscription to stop it.

This example moves a ball a little on each frame.

```csharp
using ReactiveUI.Primitives;

var shift = new TranslateTransform();
ball.RenderTransform = shift;

IDisposable frames = CompositionTarget.ObserveRendering()
    .Subscribe(_ => shift.X += 2);

// Stop the callbacks when you no longer need them.
frames.Dispose();
```

On the `Portable` backend, the event fires about every 16 milliseconds. Use the elapsed time, not a count of frames, to keep movement even.

## Write your own animation type

Few applications need this. Try an easing function or key frames first.

Derive from the base class for the value type. Override `GetCurrentValueCore` to compute the value and `CreateInstanceCore` to make a copy.

```csharp
using System.Windows;
using System.Windows.Media.Animation;

public sealed class WaveAnimation : DoubleAnimationBase
{
    protected override double GetCurrentValueCore(
        double defaultOriginValue,
        double defaultDestinationValue,
        AnimationClock animationClock)
    {
        double progress = animationClock.CurrentProgress ?? 0;
        return defaultOriginValue + (Math.Sin(progress * Math.PI * 2) * 40);
    }

    protected override Freezable CreateInstanceCore() => new WaveAnimation();
}
```

```csharp
box.BeginAnimation(Canvas.LeftProperty,
    new WaveAnimation { Duration = TimeSpan.FromSeconds(2), RepeatBehavior = RepeatBehavior.Forever });
```

If your type has its own settings, declare them as dependency properties. Then copies keep them.

## Go deeper

### How it works

Each scheduled [`Clock`](../reference/system-windows-media-animation.md) is ticked by the dispatcher's animation scheduler. The scheduler holds clocks through weak references. The object that is animated keeps its own clock alive.

A tick runs in this order:

1. Skip the clock if its `DesiredFrameRate` says the last update was too recent.
2. Apply a pending begin or seek.
3. Add the elapsed time, times the controller's speed.
4. Apply pending pause, speed and stop requests.
5. Work out the state, the progress and the events.

`ClockController` calls such as `Pause`, `Resume`, `Stop` and `Seek` wait for the next tick. `SeekAlignedToLastTick` takes effect at once.

With `HandoffBehavior.Compose`, each clock receives the value from the one before it.

If an event handler throws, the scheduler still ticks the other clocks. It then rethrows the first exception.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Seek` with a negative time | `ArgumentOutOfRangeException`. |
| `Seek` from `Duration` when the duration is unknown or endless | `InvalidOperationException`. |
| `SkipToFill` on a clock that repeats forever | `InvalidOperationException`. |
| A controller speed that is negative or not finite | `ArgumentOutOfRangeException`. |
| `ParallelTimeline` with `SlipBehavior.Slip` that is not a simple root | `NotSupportedException`. |

A slipping timeline cannot use `AutoReverse`, `AccelerationRatio` or `DecelerationRatio`.

### Performance

- `Timeline.SetDesiredFrameRate` works on the scheduled root clock only. A value on a storyboard child is not read.
- The value must be `null` or above `0`.
- `CompositionTarget.Rendering` has its own 16 millisecond timer, separate from the animation timer. The two are not ordered.

### Differences from WPF

- The frame clock is a dispatcher timer. Neither timer is tied to screen refresh.

### Source

- `src/RPF.PresentationCore/Animation/AnimationScheduler.cs`
- `src/RPF.PresentationCore/Animation/Clock.cs`
- `src/RPF.PresentationCore/Animation/ClockController.cs`
- `src/RPF.PresentationCore/Animation/ClockGroup.cs`
- `src/RPF.PresentationCore/Media/RenderingScheduler.cs`

## See also

- [Animation](animation.md)
- [Geometry](geometry.md)
- [3D graphics](3d.md), where cameras and transforms can be animated
