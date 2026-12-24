# System.Windows.Media.Animation observables

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media.Animation observables

These extension classes add `ObserveX()` members to [timelines](../graphics/animation.md), animations, key frames and easing functions.

[Animation](../graphics/animation.md) teaches the types. [RPF.Reactive](rpf-reactive.md) explains the method names, the values you receive, when to dispose and how to read the tables.

## Before you subscribe

A [clock](../graphics/animation-advanced.md) copies the timeline's event handlers when it is created.

> [!WARNING]
> **Watch out: subscribe before you start.** `BeginAnimation` and `Storyboard.Begin` create the clock. A later subscription to the timeline's `ObserveCompleted()` gets nothing from that run.

> [!WARNING]
> **Watch out: frozen objects.** On the portable backend, observing a property of a [frozen](../fundamentals/dependency-properties.md#freeze-an-object) object throws `InvalidOperationException`. Subscribing to its events throws on both backends.

## Timelines, storyboards and clocks

Use these to learn when an animation starts, ends or changes speed. `Completed` is declared on `Timeline` and on `Clock`, so every animation has it.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;
using System.Windows.Media.Animation;

var fade = new DoubleAnimation(1.0, 0.0, new Duration(TimeSpan.FromSeconds(1)));
fade.ObserveCompleted()
    .Subscribe(_ => status.Text = "Gone")
    .DisposeWith(_subscriptions);

// card is any element. Subscribe first, then start.
card.BeginAnimation(UIElement.OpacityProperty, fade);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md) shows.

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `TimelineObservables` | `Timeline` | `ObserveAccelerationRatio`, `ObserveAutoReverse`, `ObserveBeginTime`, `ObserveDecelerationRatio`, `ObserveDuration`, `ObserveFillBehavior`, `ObserveName`, `ObserveRepeatBehavior`, `ObserveSpeedRatio`<br>Attached: `ObserveDesiredFrameRate` | `ObserveCompleted`, `ObserveCurrentGlobalSpeedInvalidated`, `ObserveCurrentStateInvalidated`, `ObserveCurrentTimeInvalidated`, `ObserveRemoveRequested` |
| `TimelineGroupObservables` | `TimelineGroup` | `ObserveChildren` | None |
| `ParallelTimelineObservables` | `ParallelTimeline` | `ObserveSlipBehavior` | None |
| `AnimationTimelineObservables` | `AnimationTimeline` | `ObserveIsAdditive`, `ObserveIsCumulative` | None |
| `StoryboardObservables` | `Storyboard` | Attached: `ObserveTarget`, `ObserveTargetName`, `ObserveTargetProperty` | None |
| `BeginStoryboardObservables` | `BeginStoryboard` | `ObserveStoryboard` | None |
| `ClockObservables` | `Clock` | None | `ObserveCompleted`, `ObserveCurrentGlobalSpeedInvalidated`, `ObserveCurrentStateInvalidated`, `ObserveCurrentTimeInvalidated`, `ObserveRemoveRequested` |

## Animations

An animation's property observables report changes to the animation's own settings, such as `From` and `To`. They do not report the animated values. To follow those, observe the property that you animate.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Animation;

// fade is a DoubleAnimation that you have not frozen.
fade.ObserveTo()
    .Subscribe(to => status.Text = $"Fades to {to}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `ByteAnimationObservables` | `ByteAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `ColorAnimationObservables` | `ColorAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `DecimalAnimationObservables` | `DecimalAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `DoubleAnimationObservables` | `DoubleAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `DoubleAnimationUsingPathObservables` | `DoubleAnimationUsingPath` | `ObservePathGeometry`, `ObserveSource` | None |
| `Int16AnimationObservables` | `Int16Animation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `Int32AnimationObservables` | `Int32Animation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `Int64AnimationObservables` | `Int64Animation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `MatrixAnimationUsingPathObservables` | `MatrixAnimationUsingPath` | `ObserveDoesRotateWithTangent`, `ObserveIsAngleCumulative`, `ObserveIsOffsetCumulative`, `ObservePathGeometry` | None |
| `Point3DAnimationObservables` | `Point3DAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `PointAnimationObservables` | `PointAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `PointAnimationUsingPathObservables` | `PointAnimationUsingPath` | `ObservePathGeometry` | None |
| `QuaternionAnimationObservables` | `QuaternionAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo`, `ObserveUseShortestPath` | None |
| `RectAnimationObservables` | `RectAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `Rotation3DAnimationObservables` | `Rotation3DAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `SingleAnimationObservables` | `SingleAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `SizeAnimationObservables` | `SizeAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `ThicknessAnimationObservables` | `ThicknessAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `Vector3DAnimationObservables` | `Vector3DAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |
| `VectorAnimationObservables` | `VectorAnimation` | `ObserveBy`, `ObserveEasingFunction`, `ObserveFrom`, `ObserveTo` | None |

## Key frames

The name of a [key frame](../graphics/animation-advanced.md) says how it moves from the previous stop. `Spline` follows a curve, `Easing` uses an easing function and `Linear` moves at a steady speed.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Animation;

// stop is a DoubleKeyFrame.
stop.ObserveValue()
    .Subscribe(value => status.Text = $"Stop at {value}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `BooleanKeyFrameObservables` | `BooleanKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `ByteKeyFrameObservables` | `ByteKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `CharKeyFrameObservables` | `CharKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `ColorKeyFrameObservables` | `ColorKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `DecimalKeyFrameObservables` | `DecimalKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `DoubleKeyFrameObservables` | `DoubleKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `Int16KeyFrameObservables` | `Int16KeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `Int32KeyFrameObservables` | `Int32KeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `Int64KeyFrameObservables` | `Int64KeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `MatrixKeyFrameObservables` | `MatrixKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `ObjectKeyFrameObservables` | `ObjectKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `Point3DKeyFrameObservables` | `Point3DKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `PointKeyFrameObservables` | `PointKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `QuaternionKeyFrameObservables` | `QuaternionKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `RectKeyFrameObservables` | `RectKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `Rotation3DKeyFrameObservables` | `Rotation3DKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `SingleKeyFrameObservables` | `SingleKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `SizeKeyFrameObservables` | `SizeKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `StringKeyFrameObservables` | `StringKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `ThicknessKeyFrameObservables` | `ThicknessKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `Vector3DKeyFrameObservables` | `Vector3DKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `VectorKeyFrameObservables` | `VectorKeyFrame` | `ObserveKeyTime`, `ObserveValue` | None |
| `LinearQuaternionKeyFrameObservables` | `LinearQuaternionKeyFrame` | `ObserveUseShortestPath` | None |

### Easing key frames

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Animation;

// frame is an EasingDoubleKeyFrame.
frame.ObserveEasingFunction()
    .Subscribe(ease => status.Text = ease?.GetType().Name ?? "Steady")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `EasingByteKeyFrameObservables` | `EasingByteKeyFrame` | `ObserveEasingFunction` | None |
| `EasingColorKeyFrameObservables` | `EasingColorKeyFrame` | `ObserveEasingFunction` | None |
| `EasingDecimalKeyFrameObservables` | `EasingDecimalKeyFrame` | `ObserveEasingFunction` | None |
| `EasingDoubleKeyFrameObservables` | `EasingDoubleKeyFrame` | `ObserveEasingFunction` | None |
| `EasingInt16KeyFrameObservables` | `EasingInt16KeyFrame` | `ObserveEasingFunction` | None |
| `EasingInt32KeyFrameObservables` | `EasingInt32KeyFrame` | `ObserveEasingFunction` | None |
| `EasingInt64KeyFrameObservables` | `EasingInt64KeyFrame` | `ObserveEasingFunction` | None |
| `EasingPoint3DKeyFrameObservables` | `EasingPoint3DKeyFrame` | `ObserveEasingFunction` | None |
| `EasingPointKeyFrameObservables` | `EasingPointKeyFrame` | `ObserveEasingFunction` | None |
| `EasingQuaternionKeyFrameObservables` | `EasingQuaternionKeyFrame` | `ObserveEasingFunction`, `ObserveUseShortestPath` | None |
| `EasingRectKeyFrameObservables` | `EasingRectKeyFrame` | `ObserveEasingFunction` | None |
| `EasingRotation3DKeyFrameObservables` | `EasingRotation3DKeyFrame` | `ObserveEasingFunction` | None |
| `EasingSingleKeyFrameObservables` | `EasingSingleKeyFrame` | `ObserveEasingFunction` | None |
| `EasingSizeKeyFrameObservables` | `EasingSizeKeyFrame` | `ObserveEasingFunction` | None |
| `EasingThicknessKeyFrameObservables` | `EasingThicknessKeyFrame` | `ObserveEasingFunction` | None |
| `EasingVector3DKeyFrameObservables` | `EasingVector3DKeyFrame` | `ObserveEasingFunction` | None |
| `EasingVectorKeyFrameObservables` | `EasingVectorKeyFrame` | `ObserveEasingFunction` | None |

### Spline key frames

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Animation;

// frame is a SplineDoubleKeyFrame.
frame.ObserveKeySpline()
    .Subscribe(spline => status.Text = spline.ToString())
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `SplineByteKeyFrameObservables` | `SplineByteKeyFrame` | `ObserveKeySpline` | None |
| `SplineColorKeyFrameObservables` | `SplineColorKeyFrame` | `ObserveKeySpline` | None |
| `SplineDecimalKeyFrameObservables` | `SplineDecimalKeyFrame` | `ObserveKeySpline` | None |
| `SplineDoubleKeyFrameObservables` | `SplineDoubleKeyFrame` | `ObserveKeySpline` | None |
| `SplineInt16KeyFrameObservables` | `SplineInt16KeyFrame` | `ObserveKeySpline` | None |
| `SplineInt32KeyFrameObservables` | `SplineInt32KeyFrame` | `ObserveKeySpline` | None |
| `SplineInt64KeyFrameObservables` | `SplineInt64KeyFrame` | `ObserveKeySpline` | None |
| `SplinePoint3DKeyFrameObservables` | `SplinePoint3DKeyFrame` | `ObserveKeySpline` | None |
| `SplinePointKeyFrameObservables` | `SplinePointKeyFrame` | `ObserveKeySpline` | None |
| `SplineQuaternionKeyFrameObservables` | `SplineQuaternionKeyFrame` | `ObserveKeySpline`, `ObserveUseShortestPath` | None |
| `SplineRectKeyFrameObservables` | `SplineRectKeyFrame` | `ObserveKeySpline` | None |
| `SplineRotation3DKeyFrameObservables` | `SplineRotation3DKeyFrame` | `ObserveKeySpline` | None |
| `SplineSingleKeyFrameObservables` | `SplineSingleKeyFrame` | `ObserveKeySpline` | None |
| `SplineSizeKeyFrameObservables` | `SplineSizeKeyFrame` | `ObserveKeySpline` | None |
| `SplineThicknessKeyFrameObservables` | `SplineThicknessKeyFrame` | `ObserveKeySpline` | None |
| `SplineVector3DKeyFrameObservables` | `SplineVector3DKeyFrame` | `ObserveKeySpline` | None |
| `SplineVectorKeyFrameObservables` | `SplineVectorKeyFrame` | `ObserveKeySpline` | None |

## Easing functions

These report changes to the settings of an [easing function](../graphics/animation-advanced.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Animation;

// bounce is a BounceEase.
bounce.ObserveBounces()
    .Subscribe(count => status.Text = $"{count} bounces")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `EasingFunctionBaseObservables` | `EasingFunctionBase` | `ObserveEasingMode` | None |
| `BackEaseObservables` | `BackEase` | `ObserveAmplitude` | None |
| `BounceEaseObservables` | `BounceEase` | `ObserveBounces`, `ObserveBounciness` | None |
| `ElasticEaseObservables` | `ElasticEase` | `ObserveOscillations`, `ObserveSpringiness` | None |
| `ExponentialEaseObservables` | `ExponentialEase` | `ObserveExponent` | None |
| `PowerEaseObservables` | `PowerEase` | `ObservePower` | None |

## See also

- [RPF.Reactive overview](rpf-reactive.md)
- [Advanced animation](../graphics/animation-advanced.md)
- [System.Windows.Media.Animation types](system-windows-media-animation.md)
