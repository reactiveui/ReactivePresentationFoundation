# System.Windows.Media.Animation

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media.Animation

This namespace holds the types that change property values over time. Start with [Animation](../graphics/animation.md). Then read [Advanced animation](../graphics/animation-advanced.md) for key frames, easing, paths and clocks.

A [timeline, a clock and a storyboard](../graphics/animation.md) are the three main ideas here. Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

On this page:

- [Timelines](#timelines)
- [Clocks](#clocks)
- [From-to animations](#from-to-animations)
- [Key-frame animations](#key-frame-animations)
- [Key frames](#key-frames)
- [Path animations](#path-animations)
- [Easing functions](#easing-functions)
- [Storyboards and trigger actions](#storyboards-and-trigger-actions)
- [Collections and supporting types](#collections-and-supporting-types)

## Timelines

Every animation and storyboard is a timeline. The members in the first row work on all of them.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Timeline` | abstract class | Holds the timing that all animations share. | `Duration`, `BeginTime`, `AutoReverse`, `RepeatBehavior`, `FillBehavior`, `SpeedRatio`, `AccelerationRatio`, `DecelerationRatio`, `Name`, `Completed`, `CreateClock`, `Clone`, `SetDesiredFrameRate` |
| `AnimationTimeline` | abstract class | Is the base for every timeline that produces a value. | `TargetPropertyType`, `IsDestinationDefault`, `GetCurrentValue`, `CreateClock` |
| `TimelineGroup` | abstract class | Is a timeline that holds child timelines. | `Children`, `CreateClock` |
| `ParallelTimeline` | class | Runs its children side by side, each from its own `BeginTime`. | `Children`, `SlipBehavior` |

<details>
<summary><code>Timeline</code> members</summary>

Changing a frozen timeline throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `BeginTime` | property | `TimeSpan?` | When it starts. Default zero. `null` means it does not start by itself. |
| `Duration` | property | `Duration` | The length of one run. Default `Automatic`. |
| `RepeatBehavior` | property | `RepeatBehavior` | How often it runs. Default once. |
| `AutoReverse` | property | `bool` | Plays backward after playing forward. Default `false`. |
| `FillBehavior` | property | `FillBehavior` | Keeps or drops the end value. Default `HoldEnd`. |
| `SpeedRatio` | property | `double` | Speed, default 1. A value of 0, less or non-finite throws `ArgumentException`. |
| `AccelerationRatio`, `DecelerationRatio` | property | `double` | Parts of the duration spent speeding up and slowing down. Default 0, range 0 to 1. A sum over 1 throws `InvalidOperationException` when the timeline is frozen or started. |
| `Name` | property | `string` | A name for finding the timeline. Default `null`. |
| `Completed` | event | `EventHandler` | Fires when the clock finishes. |
| `CurrentStateInvalidated`, `CurrentTimeInvalidated`, `CurrentGlobalSpeedInvalidated` | event | `CurrentStateInvalidated`: `EventHandler`<br>`CurrentTimeInvalidated`: `EventHandler`<br>`CurrentGlobalSpeedInvalidated`: `EventHandler` | Fire when the clock's state, time or speed changes. |
| `RemoveRequested` | event | `EventHandler` | Fires when `Remove` is called on the clock. |
| `CreateClock` | method | `Clock CreateClock()`<br>`Clock CreateClock(bool hasControllableRoot)` | Makes a running clock. `true` adds a `ClockController`. |
| `GetDesiredFrameRate`, `SetDesiredFrameRate` | method | `static int? GetDesiredFrameRate(Timeline timeline)`<br>`static void SetDesiredFrameRate(Timeline timeline, int? desiredFrameRate)` | Read or ask for a frame rate. Default `null`. A value of 0 or less throws `ArgumentException`. A `null` timeline throws `ArgumentNullException`. The attached property identifier is `DesiredFrameRateProperty`. |
| `AllocateClock` | protected method | `Clock AllocateClock()` | Makes the clock object. Override it for a custom clock type. |
| `GetNaturalDuration`, `GetNaturalDurationCore` | protected method | `Duration GetNaturalDuration(Clock clock)`<br>`Duration GetNaturalDurationCore(Clock clock)` | Give the length that `Automatic` means. `GetNaturalDuration` throws `ArgumentNullException` for a `null` clock. |

</details>

<details>
<summary><code>TimelineGroup</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Children` | property | `TimelineCollection` | The child timelines. Empty by default. |
| `CreateClock` | method | `ClockGroup CreateClock()` | Makes a clock with one child clock for each child. |
| `AllocateClock` | protected method | `Clock AllocateClock()` | Makes the `ClockGroup`. |
| `AddChild` | protected method | `void AddChild(object child)` | Adds a child from XAML. Throws `ArgumentException` for an object that is not a `Timeline`. |
| `AddText` | protected method | `void AddText(string childText)` | Handles text in XAML. Throws `InvalidOperationException` for text. |

</details>

`AnimationTimeline` declares the dependency property identifiers `IsAdditiveProperty` and `IsCumulativeProperty` (`static DependencyProperty`, both `false` by default). Animation classes share them.

The default timing is:

| Member | Default |
| --- | --- |
| `BeginTime` | Zero, so it starts at once. |
| `Duration` | Automatic. A from-to or path animation then lasts 1 second. |
| `RepeatBehavior` | Run once. |
| `AutoReverse` | `false`. |
| `FillBehavior` | `HoldEnd`. |
| `SpeedRatio` | 1. It must be greater than 0. |

`AccelerationRatio` and `DecelerationRatio` are parts of the duration spent speeding up and slowing down. Each is from 0 to 1. Their sum must not be more than 1, or starting the timeline throws `InvalidOperationException`.

> [!WARNING]
> **Watch out: a clock copies the timeline.** Starting an animation copies its settings and its event handlers. Set properties and subscribe to `Completed` before you call `BeginAnimation` or `Begin`. Later changes do nothing to the running copy.

The `sender` of a timeline event is the clock, not the animation object.

> [!WARNING]
> **Watch out: a `null` begin time.** A clock with `BeginTime = null` does not start by itself. Call `Begin` on its `ClockController`.

## Clocks

A clock reports where a running timeline is now. You get one from `CreateClock`. See [Control a running animation](../graphics/animation-advanced.md#control-a-running-animation).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Clock` | class | Tracks the progress of one running timeline. | `CurrentState`, `CurrentTime`, `CurrentProgress`, `CurrentIteration`, `CurrentGlobalSpeed`, `IsPaused`, `NaturalDuration`, `Controller`, `Parent`, `Timeline`, `Completed` |
| `AnimationClock` | class | Is the clock of an animation, so it can also give the current value. | `GetCurrentValue`, `Timeline` |
| `ClockGroup` | class | Is the clock of a timeline group, with one child clock for each child timeline. | `Children`, `Timeline` |
| `ClockController` | sealed class | Starts, pauses and moves a clock. | `Begin`, `Pause`, `Resume`, `Seek`, `SeekAlignedToLastTick`, `SkipToFill`, `Stop`, `Remove`, `SpeedRatio` |
| `ClockState` | enum | Says whether a clock is running, holding its end value or stopped. | Values: `Active`, `Filling`, `Stopped` |
| `TimeSeekOrigin` | enum | Says where a seek offset is measured from. | Values: `BeginTime`, `Duration` |

<details>
<summary><code>Clock</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `CurrentState` | property | `ClockState` (read-only) | `Active`, `Filling` or `Stopped`. A new clock is `Stopped`. |
| `CurrentTime`, `CurrentProgress`, `CurrentIteration`, `CurrentGlobalSpeed` | property | `CurrentTime`: `TimeSpan?` (read-only)<br>`CurrentProgress`: `double?` (read-only)<br>`CurrentIteration`: `int?` (read-only)<br>`CurrentGlobalSpeed`: `double?` (read-only) | Where the clock is. Each is `null` while stopped. |
| `IsPaused` | property | `bool` (read-only) | Says if the clock is paused. |
| `NaturalDuration` | property | `Duration` (read-only) | The length of one run. |
| `Controller` | property | `ClockController?` (read-only) | Starts and moves the clock. `null` if the clock was not made controllable. |
| `HasControllableRoot` | property | `bool` (read-only) | Says if the top clock has a controller. |
| `Parent`, `Timeline` | property | `Parent`: `Clock?` (read-only)<br>`Timeline`: `Timeline` (read-only) | The parent clock, and the timeline this clock runs. |
| `Completed`, `RemoveRequested` | event | `Completed`: `EventHandler`<br>`RemoveRequested`: `EventHandler` | Fire when the clock finishes, or when removal is asked for. |
| `CurrentStateInvalidated`, `CurrentTimeInvalidated`, `CurrentGlobalSpeedInvalidated` | event | `CurrentStateInvalidated`: `EventHandler`<br>`CurrentTimeInvalidated`: `EventHandler`<br>`CurrentGlobalSpeedInvalidated`: `EventHandler` | Fire when the state, time or speed changes. |
| `CurrentGlobalTime` | protected property | `TimeSpan` (read-only) | The time of the top clock. |
| `GetCanSlip` | protected method | `bool GetCanSlip()` | Return `true` when the clock may fall behind, as media clocks do. Default `false`. Starting such a clock on a timeline with reverse or speed ramps throws `NotSupportedException`. |
| `GetCurrentTimeCore` | protected method | `TimeSpan GetCurrentTimeCore()` | Override to supply your own time for a clock that can slip. The base `GetCurrentTimeCore` throws `InvalidOperationException` while the clock is stopped. |
| `DiscontinuousTimeMovement` | protected method | `void DiscontinuousTimeMovement()` | Runs after a jump in time, such as a seek. |
| `SpeedChanged` | protected method | `void SpeedChanged()` | Runs after the speed changes. |
| `Stopped` | protected method | `void Stopped()` | Runs after the clock stops. |

</details>

Most controller calls take effect on the next animation update, not at once. `SeekAlignedToLastTick` takes effect at once. `ClockController.SpeedRatio` can be 0, which holds the clock still.

`Stop` makes the property return to its own value. You can call `Begin` to run the clock again. `Remove` stops the clock and also raises `RemoveRequested`, which detaches it from the property.

> [!WARNING]
> **Watch out: skipping an endless animation.** `SkipToFill` throws `InvalidOperationException` when the timeline repeats forever, because it has no end. Call `Stop` instead.

## From-to animations

A from-to animation moves one value from a start to an end. It is the simplest choice. Use [key frames](#key-frame-animations) when the value must pass through several points.

All the classes that do not end in `Base` share these members:

| Member | What it does |
| --- | --- |
| `From` | The start value. The default is `null`, which starts at the current value. |
| `To` | The end value. It wins over `By`. The default is `null`, which means no end value is set. |
| `By` | An amount to add to the start value. The default is `null`. With only `By`, the start is the current value. |
| `EasingFunction` | Changes the speed. The default is `null`, which means no easing. See [Easing functions](#easing-functions). |
| `IsAdditive` | When you set `From` and `To` or `By`, adds the result to the current value. |
| `IsCumulative` | Each repeat continues from where the last one ended. |

Their constructors take nothing, `(to, duration)` or `(from, to, duration)`. The last two forms can also take a `FillBehavior`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ByteAnimation` | class | Animates a `byte`. | Shared members |
| `Int16Animation` | class | Animates a `short`. | Shared members |
| `Int32Animation` | class | Animates an `int`. | Shared members |
| `Int64Animation` | class | Animates a `long`. | Shared members |
| `SingleAnimation` | class | Animates a `float`. | Shared members |
| `DoubleAnimation` | class | Animates a `double`, such as `Opacity` or `Width`. | Shared members |
| `DecimalAnimation` | class | Animates a `decimal`. | Shared members |
| `ColorAnimation` | class | Animates a `Color`. | Shared members |
| `PointAnimation` | class | Animates a `Point`. | Shared members |
| `SizeAnimation` | class | Animates a `Size`. | Shared members |
| `RectAnimation` | class | Animates a `Rect`, a rectangle. | Shared members |
| `ThicknessAnimation` | class | Animates a `Thickness`, such as `Margin`. | Shared members |
| `VectorAnimation` | class | Animates a `Vector`, a 2D direction and length. | Shared members |
| `Point3DAnimation` | class | Animates a `Point3D`. | Shared members |
| `Vector3DAnimation` | class | Animates a `Vector3D`. | Shared members |
| `Rotation3DAnimation` | class | Animates a `Rotation3D`, a turn in 3D. | Shared members |
| `QuaternionAnimation` | class | Animates a `Quaternion`, another way to store a 3D turn. | Shared members, plus `UseShortestPath` (default `true`) |

There are no from-to classes for `bool`, `char`, `string`, `Matrix` or `object`. Use key frames for those.

### Animation base classes

Each value type has an abstract base class. A dependency property accepts any animation of its type through this base. Derive from one to [write your own animation type](../graphics/animation-advanced.md#write-your-own-animation-type). All have `GetCurrentValue`, `GetCurrentValueCore`, `TargetPropertyType` and `Clone`.

The `object` form of `GetCurrentValue` throws `ArgumentException` when a default value has the wrong type for the class.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BooleanAnimationBase` | abstract class | Base for `bool` animations. | Shared members |
| `ByteAnimationBase` | abstract class | Base for `byte` animations. | Shared members |
| `CharAnimationBase` | abstract class | Base for `char` animations. | Shared members |
| `ColorAnimationBase` | abstract class | Base for `Color` animations. | Shared members |
| `DecimalAnimationBase` | abstract class | Base for `decimal` animations. | Shared members |
| `DoubleAnimationBase` | abstract class | Base for `double` animations. | Shared members |
| `Int16AnimationBase` | abstract class | Base for `short` animations. | Shared members |
| `Int32AnimationBase` | abstract class | Base for `int` animations. | Shared members |
| `Int64AnimationBase` | abstract class | Base for `long` animations. | Shared members |
| `MatrixAnimationBase` | abstract class | Base for `Matrix` animations. | Shared members |
| `ObjectAnimationBase` | abstract class | Base for animations of any object. | Shared members |
| `Point3DAnimationBase` | abstract class | Base for `Point3D` animations. | Shared members |
| `PointAnimationBase` | abstract class | Base for `Point` animations. | Shared members |
| `QuaternionAnimationBase` | abstract class | Base for `Quaternion` animations. | Shared members |
| `RectAnimationBase` | abstract class | Base for `Rect` animations. | Shared members |
| `Rotation3DAnimationBase` | abstract class | Base for `Rotation3D` animations. | Shared members |
| `SingleAnimationBase` | abstract class | Base for `float` animations. | Shared members |
| `SizeAnimationBase` | abstract class | Base for `Size` animations. | Shared members |
| `StringAnimationBase` | abstract class | Base for `string` animations. | Shared members |
| `ThicknessAnimationBase` | abstract class | Base for `Thickness` animations. | Shared members |
| `Vector3DAnimationBase` | abstract class | Base for `Vector3D` animations. | Shared members |
| `VectorAnimationBase` | abstract class | Base for `Vector` animations. | Shared members |

## Key-frame animations

A key frame is a value that the animation must reach at a set time. A key-frame animation holds a list of them in `KeyFrames`. See [Move through several values](../graphics/animation-advanced.md#move-through-several-values).

All the classes have `KeyFrames`. The classes for numbers, colors, points, sizes and 3D values also have `IsAdditive` and `IsCumulative`. Those for `bool`, `char`, `string`, `Matrix` and `object` do not, and they take only discrete key frames.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BooleanAnimationUsingKeyFrames` | class | Switches a `bool` at set times. | `KeyFrames` |
| `ByteAnimationUsingKeyFrames` | class | Animates a `byte` through several values. | Shared members |
| `CharAnimationUsingKeyFrames` | class | Changes a `char` at set times. | `KeyFrames` |
| `ColorAnimationUsingKeyFrames` | class | Animates a `Color` through several colors. | Shared members |
| `DecimalAnimationUsingKeyFrames` | class | Animates a `decimal` through several values. | Shared members |
| `DoubleAnimationUsingKeyFrames` | class | Animates a `double` through several values. | Shared members |
| `Int16AnimationUsingKeyFrames` | class | Animates a `short` through several values. | Shared members |
| `Int32AnimationUsingKeyFrames` | class | Animates an `int` through several values. | Shared members |
| `Int64AnimationUsingKeyFrames` | class | Animates a `long` through several values. | Shared members |
| `MatrixAnimationUsingKeyFrames` | class | Swaps a `Matrix` at set times. | `KeyFrames` |
| `ObjectAnimationUsingKeyFrames` | class | Swaps any object at set times, such as a `Visibility` value or a brush. | `KeyFrames` |
| `Point3DAnimationUsingKeyFrames` | class | Animates a `Point3D` through several points. | Shared members |
| `PointAnimationUsingKeyFrames` | class | Animates a `Point` through several points. | Shared members |
| `QuaternionAnimationUsingKeyFrames` | class | Animates a `Quaternion` through several turns. | Shared members |
| `RectAnimationUsingKeyFrames` | class | Animates a `Rect` through several rectangles. | Shared members |
| `Rotation3DAnimationUsingKeyFrames` | class | Animates a `Rotation3D` through several turns. | Shared members |
| `SingleAnimationUsingKeyFrames` | class | Animates a `float` through several values. | Shared members |
| `SizeAnimationUsingKeyFrames` | class | Animates a `Size` through several sizes. | Shared members |
| `StringAnimationUsingKeyFrames` | class | Changes a `string` at set times. | `KeyFrames` |
| `ThicknessAnimationUsingKeyFrames` | class | Animates a `Thickness` through several values. | Shared members |
| `Vector3DAnimationUsingKeyFrames` | class | Animates a `Vector3D` through several values. | Shared members |
| `VectorAnimationUsingKeyFrames` | class | Animates a `Vector` through several values. | Shared members |

<details>
<summary>Members every <code>...AnimationUsingKeyFrames</code> class has</summary>

The signatures below show `DoubleAnimationUsingKeyFrames`. Each class uses its own value type.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `KeyFrames` | property | `DoubleKeyFrameCollection` | The frame list. Setting `null` throws `ArgumentNullException`. |
| `AddChild` | protected method | `void AddChild(object child)` | Adds a frame from XAML. Throws `ArgumentException` for a frame of another type. |
| `AddText` | protected method | `void AddText(string childText)` | Handles text in XAML. Throws `InvalidOperationException` for text. |

</details>

With an automatic `Duration`, the animation ends at the latest `KeyTime` given as a `TimeSpan`. With no such time, it lasts 1 second. You can add frames in any order, because time decides the order.

> [!WARNING]
> **Watch out: a duration shorter than the frames.** A `Duration` that ends before the last key time cuts off the later frames. Leave `Duration` unset unless you use percent key times.

## Key frames

Choose a key frame class by how the value should move towards it:

| Name starts with | How the value reaches the frame | Extra member |
| --- | --- | --- |
| `Discrete` | It jumps at the key time. | None |
| `Linear` | At a steady speed. | None |
| `Spline` | Along a speed curve. | `KeySpline` |
| `Easing` | With an [easing function](#easing-functions). | `EasingFunction` |

Every key frame has `KeyTime`, `Value` and `InterpolateValue`. Constructors take nothing, `(value)` or `(value, keyTime)`. `Spline` frames can also take a `KeySpline`, and `Easing` frames an easing function.

- `InterpolateValue` throws `ArgumentOutOfRangeException` when the progress is below 0 or above 1.
- The `KeySpline` default on a `Spline` frame is a straight line, so the speed is steady.
- The `EasingFunction` default on an `Easing` frame is `null`, so the speed is steady.

The abstract classes below are the item types of the key-frame lists. Derive from one only if the four kinds above do not fit.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BooleanKeyFrame` | abstract class | Base for `bool` key frames. The `Value` default is `false`. | `KeyTime`, `Value` |
| `ByteKeyFrame` | abstract class | Base for `byte` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `CharKeyFrame` | abstract class | Base for `char` key frames. The `Value` default is `'\0'`, the null character. | `KeyTime`, `Value` |
| `ColorKeyFrame` | abstract class | Base for `Color` key frames. The `Value` default is transparent black. | `KeyTime`, `Value` |
| `DecimalKeyFrame` | abstract class | Base for `decimal` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `DoubleKeyFrame` | abstract class | Base for `double` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `Int16KeyFrame` | abstract class | Base for `short` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `Int32KeyFrame` | abstract class | Base for `int` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `Int64KeyFrame` | abstract class | Base for `long` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `MatrixKeyFrame` | abstract class | Base for `Matrix` key frames. The `Value` default is `Matrix.Identity`. | `KeyTime`, `Value` |
| `ObjectKeyFrame` | abstract class | Base for object key frames. The `Value` default is `null`. | `KeyTime`, `Value` |
| `Point3DKeyFrame` | abstract class | Base for `Point3D` key frames. The `Value` default is (0, 0, 0). | `KeyTime`, `Value` |
| `PointKeyFrame` | abstract class | Base for `Point` key frames. The `Value` default is (0, 0). | `KeyTime`, `Value` |
| `QuaternionKeyFrame` | abstract class | Base for `Quaternion` key frames. The `Value` default is `Quaternion.Identity`. | `KeyTime`, `Value` |
| `RectKeyFrame` | abstract class | Base for `Rect` key frames. The `Value` default is a zero-size rectangle at (0, 0). | `KeyTime`, `Value` |
| `Rotation3DKeyFrame` | abstract class | Base for `Rotation3D` key frames. The `Value` default is `Rotation3D.Identity`. | `KeyTime`, `Value` |
| `SingleKeyFrame` | abstract class | Base for `float` key frames. The `Value` default is `0`. | `KeyTime`, `Value` |
| `SizeKeyFrame` | abstract class | Base for `Size` key frames. The `Value` default is zero width and height. | `KeyTime`, `Value` |
| `StringKeyFrame` | abstract class | Base for `string` key frames. The `Value` default is an empty string. | `KeyTime`, `Value` |
| `ThicknessKeyFrame` | abstract class | Base for `Thickness` key frames. The `Value` default is zero on all sides. | `KeyTime`, `Value` |
| `Vector3DKeyFrame` | abstract class | Base for `Vector3D` key frames. The `Value` default is (0, 0, 0). | `KeyTime`, `Value` |
| `VectorKeyFrame` | abstract class | Base for `Vector` key frames. The `Value` default is (0, 0). | `KeyTime`, `Value` |

### Discrete key frames

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DiscreteBooleanKeyFrame` | class | Jumps to a `bool` value. | Shared members |
| `DiscreteByteKeyFrame` | class | Jumps to a `byte` value. | Shared members |
| `DiscreteCharKeyFrame` | class | Jumps to a `char` value. | Shared members |
| `DiscreteColorKeyFrame` | class | Jumps to a `Color`. | Shared members |
| `DiscreteDecimalKeyFrame` | class | Jumps to a `decimal` value. | Shared members |
| `DiscreteDoubleKeyFrame` | class | Jumps to a `double` value. | Shared members |
| `DiscreteInt16KeyFrame` | class | Jumps to a `short` value. | Shared members |
| `DiscreteInt32KeyFrame` | class | Jumps to an `int` value. | Shared members |
| `DiscreteInt64KeyFrame` | class | Jumps to a `long` value. | Shared members |
| `DiscreteMatrixKeyFrame` | class | Jumps to a `Matrix`. | Shared members |
| `DiscreteObjectKeyFrame` | class | Jumps to an object. | Shared members |
| `DiscretePoint3DKeyFrame` | class | Jumps to a `Point3D`. | Shared members |
| `DiscretePointKeyFrame` | class | Jumps to a `Point`. | Shared members |
| `DiscreteQuaternionKeyFrame` | class | Jumps to a `Quaternion`. | Shared members |
| `DiscreteRectKeyFrame` | class | Jumps to a `Rect`. | Shared members |
| `DiscreteRotation3DKeyFrame` | class | Jumps to a `Rotation3D`. | Shared members |
| `DiscreteSingleKeyFrame` | class | Jumps to a `float` value. | Shared members |
| `DiscreteSizeKeyFrame` | class | Jumps to a `Size`. | Shared members |
| `DiscreteStringKeyFrame` | class | Jumps to a `string`. | Shared members |
| `DiscreteThicknessKeyFrame` | class | Jumps to a `Thickness`. | Shared members |
| `DiscreteVector3DKeyFrame` | class | Jumps to a `Vector3D`. | Shared members |
| `DiscreteVectorKeyFrame` | class | Jumps to a `Vector`. | Shared members |

### Linear key frames

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `LinearByteKeyFrame` | class | Moves steadily to a `byte`. | Shared members |
| `LinearColorKeyFrame` | class | Moves steadily to a `Color`. | Shared members |
| `LinearDecimalKeyFrame` | class | Moves steadily to a `decimal`. | Shared members |
| `LinearDoubleKeyFrame` | class | Moves steadily to a `double`. | Shared members |
| `LinearInt16KeyFrame` | class | Moves steadily to a `short`. | Shared members |
| `LinearInt32KeyFrame` | class | Moves steadily to an `int`. | Shared members |
| `LinearInt64KeyFrame` | class | Moves steadily to a `long`. | Shared members |
| `LinearPoint3DKeyFrame` | class | Moves steadily to a `Point3D`. | Shared members |
| `LinearPointKeyFrame` | class | Moves steadily to a `Point`. | Shared members |
| `LinearQuaternionKeyFrame` | class | Turns steadily to a `Quaternion`. | Shared members, `UseShortestPath` |
| `LinearRectKeyFrame` | class | Moves steadily to a `Rect`. | Shared members |
| `LinearRotation3DKeyFrame` | class | Turns steadily to a `Rotation3D`. | Shared members |
| `LinearSingleKeyFrame` | class | Moves steadily to a `float`. | Shared members |
| `LinearSizeKeyFrame` | class | Moves steadily to a `Size`. | Shared members |
| `LinearThicknessKeyFrame` | class | Moves steadily to a `Thickness`. | Shared members |
| `LinearVector3DKeyFrame` | class | Moves steadily to a `Vector3D`. | Shared members |
| `LinearVectorKeyFrame` | class | Moves steadily to a `Vector`. | Shared members |

### Spline key frames

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `SplineByteKeyFrame` | class | Follows a speed curve to a `byte`. | `KeySpline` |
| `SplineColorKeyFrame` | class | Follows a speed curve to a `Color`. | `KeySpline` |
| `SplineDecimalKeyFrame` | class | Follows a speed curve to a `decimal`. | `KeySpline` |
| `SplineDoubleKeyFrame` | class | Follows a speed curve to a `double`. | `KeySpline` |
| `SplineInt16KeyFrame` | class | Follows a speed curve to a `short`. | `KeySpline` |
| `SplineInt32KeyFrame` | class | Follows a speed curve to an `int`. | `KeySpline` |
| `SplineInt64KeyFrame` | class | Follows a speed curve to a `long`. | `KeySpline` |
| `SplinePoint3DKeyFrame` | class | Follows a speed curve to a `Point3D`. | `KeySpline` |
| `SplinePointKeyFrame` | class | Follows a speed curve to a `Point`. | `KeySpline` |
| `SplineQuaternionKeyFrame` | class | Follows a speed curve to a `Quaternion`. | `KeySpline`, `UseShortestPath` |
| `SplineRectKeyFrame` | class | Follows a speed curve to a `Rect`. | `KeySpline` |
| `SplineRotation3DKeyFrame` | class | Follows a speed curve to a `Rotation3D`. | `KeySpline` |
| `SplineSingleKeyFrame` | class | Follows a speed curve to a `float`. | `KeySpline` |
| `SplineSizeKeyFrame` | class | Follows a speed curve to a `Size`. | `KeySpline` |
| `SplineThicknessKeyFrame` | class | Follows a speed curve to a `Thickness`. | `KeySpline` |
| `SplineVector3DKeyFrame` | class | Follows a speed curve to a `Vector3D`. | `KeySpline` |
| `SplineVectorKeyFrame` | class | Follows a speed curve to a `Vector`. | `KeySpline` |

### Easing key frames

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `EasingByteKeyFrame` | class | Eases to a `byte`. | `EasingFunction` |
| `EasingColorKeyFrame` | class | Eases to a `Color`. | `EasingFunction` |
| `EasingDecimalKeyFrame` | class | Eases to a `decimal`. | `EasingFunction` |
| `EasingDoubleKeyFrame` | class | Eases to a `double`. | `EasingFunction` |
| `EasingInt16KeyFrame` | class | Eases to a `short`. | `EasingFunction` |
| `EasingInt32KeyFrame` | class | Eases to an `int`. | `EasingFunction` |
| `EasingInt64KeyFrame` | class | Eases to a `long`. | `EasingFunction` |
| `EasingPoint3DKeyFrame` | class | Eases to a `Point3D`. | `EasingFunction` |
| `EasingPointKeyFrame` | class | Eases to a `Point`. | `EasingFunction` |
| `EasingQuaternionKeyFrame` | class | Eases to a `Quaternion`. | `EasingFunction`, `UseShortestPath` |
| `EasingRectKeyFrame` | class | Eases to a `Rect`. | `EasingFunction` |
| `EasingRotation3DKeyFrame` | class | Eases to a `Rotation3D`. | `EasingFunction` |
| `EasingSingleKeyFrame` | class | Eases to a `float`. | `EasingFunction` |
| `EasingSizeKeyFrame` | class | Eases to a `Size`. | `EasingFunction` |
| `EasingThicknessKeyFrame` | class | Eases to a `Thickness`. | `EasingFunction` |
| `EasingVector3DKeyFrame` | class | Eases to a `Vector3D`. | `EasingFunction` |
| `EasingVectorKeyFrame` | class | Eases to a `Vector`. | `EasingFunction` |

## Path animations

A path animation follows the shape of a `PathGeometry`. Set `PathGeometry` and a `Duration`. See [Move along a path](../graphics/animation-advanced.md#move-along-a-path) and [Geometry](../graphics/geometry.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DoubleAnimationUsingPath` | class | Gives one number from the path: the x position, the y position or the angle. | `PathGeometry`, `Source`, `IsAdditive`, `IsCumulative` |
| `PointAnimationUsingPath` | class | Moves a `Point` along the path. | `PathGeometry`, `IsAdditive`, `IsCumulative` |
| `MatrixAnimationUsingPath` | class | Moves, and can also turn, an object along the path. | `PathGeometry`, `DoesRotateWithTangent`, `IsAdditive`, `IsOffsetCumulative`, `IsAngleCumulative` |
| `PathAnimationSource` | enum | Picks the number that `DoubleAnimationUsingPath` reads. | Values: `X`, `Y`, `Angle` |

<details>
<summary>Path animation properties</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `PathGeometry` | property | `PathGeometry` | The path to follow, on all three classes. The default is `null`. |
| `DoubleAnimationUsingPath.Source` | property | `PathAnimationSource` | Which number to read. The default is `X`. |
| `MatrixAnimationUsingPath.DoesRotateWithTangent` | property | `bool` | Turns the object to follow the path. The default is `false`. |
| `MatrixAnimationUsingPath.IsOffsetCumulative` | property | `bool` | Carries the position over to the next repeat. The default is `false`. |
| `MatrixAnimationUsingPath.IsAngleCumulative` | property | `bool` | Carries the angle over to the next repeat. The default is `false`. |

</details>

Path animations have no `EasingFunction`. Use `AccelerationRatio` and `DecelerationRatio` to speed up and slow down.

## Easing functions

An easing function is a rule that changes the speed during an animation. Set it on a from-to animation or on an `Easing` key frame.

```csharp
var drop = new DoubleAnimation(0, 300, TimeSpan.FromSeconds(1))
{
    EasingFunction = new BounceEase { Bounces = 2, EasingMode = EasingMode.EaseOut },
};
box.BeginAnimation(Canvas.TopProperty, drop);
```

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IEasingFunction` | interface | Is the contract for any easing function. | `Ease` |
| `EasingFunctionBase` | abstract class | Is the base for the built-in and custom easing functions. | `EasingMode`, `Ease`, `EaseInCore` |
| `EasingMode` | enum | Says which end of the animation the curve shapes. | Values: `EaseIn`, `EaseOut`, `EaseInOut` |
| `QuadraticEase` | class | Follows time to the power of 2. | `EasingMode` |
| `CubicEase` | class | Follows time to the power of 3. | `EasingMode` |
| `QuarticEase` | class | Follows time to the power of 4. | `EasingMode` |
| `QuinticEase` | class | Follows time to the power of 5. | `EasingMode` |
| `PowerEase` | class | Follows time to a power that you pick. | `Power` (default 2) |
| `ExponentialEase` | class | Follows an exponential curve, where the speed grows by a ratio. | `Exponent` (default 2) |
| `SineEase` | class | Changes speed gently, along a wave curve. | `EasingMode` |
| `CircleEase` | class | Follows a quarter circle. | `EasingMode` |
| `BackEase` | class | Pulls back a little past one end before it settles. | `Amplitude` (default 1) |
| `BounceEase` | class | Bounces like a ball. | `Bounces` (default 3), `Bounciness` (default 2) |
| `ElasticEase` | class | Swings like a spring. | `Oscillations` (default 3), `Springiness` (default 3) |

> [!NOTE]
> **The default `EasingMode` is `EaseOut`.** It shapes the end of the animation.

To write your own, derive from `EasingFunctionBase`. Override `EaseInCore` to turn a time from 0 to 1 into a progress value. Override `CreateInstanceCore` to make copies.

## Storyboards and trigger actions

Each animation in a storyboard names its target object and property. See [Run animations together](../graphics/animation.md#run-animations-together-with-a-storyboard).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Storyboard` | class | Starts several animations on their targets and controls them as one. | `Children`, `SetTarget`, `SetTargetName`, `SetTargetProperty`, `Begin`, `Pause`, `Resume`, `Seek`, `Stop`, `Remove`, `SkipToFill`, `SetSpeedRatio`, `GetCurrentState`, `GetCurrentTime`, `GetCurrentProgress` |
| `BeginStoryboard` | sealed class | Is a trigger action that begins a storyboard. | `Storyboard`, `Name`, `HandoffBehavior` |
| `ControllableStoryboardAction` | abstract class | Is the base for actions that control a storyboard already begun. | `BeginStoryboardName` |
| `PauseStoryboard` | sealed class | Pauses it. | `BeginStoryboardName` |
| `ResumeStoryboard` | sealed class | Continues it after a pause. | `BeginStoryboardName` |
| `StopStoryboard` | sealed class | Stops it. | `BeginStoryboardName` |
| `RemoveStoryboard` | sealed class | Removes it from its targets. | `BeginStoryboardName` |
| `SeekStoryboard` | sealed class | Jumps to a time. | `Offset`, `Origin` |
| `SkipStoryboardToFill` | sealed class | Jumps to the end. | `BeginStoryboardName` |
| `SetStoryboardSpeedRatio` | sealed class | Plays it faster or slower. | `SpeedRatio` |

<details>
<summary><code>Storyboard</code> members</summary>

Pass `containingObject` to the same methods you began it on. Control methods do nothing unless you began with `isControllable` set to `true`. Then getters that return a plain value give 0, `false` or `Stopped`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Begin` | method | `void Begin()` and overloads with `containingObject`, `frameworkTemplate`, `handoffBehavior` and `isControllable` | Starts the animations. Default handoff `SnapshotAndReplace`, not controllable. `Begin` throws `InvalidOperationException` when a numbered path such as `(0)` does not point to a dependency property. |
| `Pause`, `Resume`, `Stop`, `Remove`, `SkipToFill` | method | `void Pause()`, or `void Pause(FrameworkElement or FrameworkContentElement containingObject)`, and so on | Control playback. |
| `Seek`, `SeekAlignedToLastTick` | method | `(TimeSpan offset [, TimeSeekOrigin origin])`, or `(containingObject, offset, origin)` | Jump to a time. The first moves on the next update and the second at once. The origin defaults to `BeginTime`. |
| `SetSpeedRatio` | method | `void SetSpeedRatio([containingObject,] double speedRatio)` | Changes the speed. |
| `GetCurrentState`, `GetCurrentTime`, `GetCurrentProgress` | method | `ClockState`, `TimeSpan` or `double`, with an optional `containingObject` that makes the last two nullable | Read the clock. |
| `GetCurrentIteration`, `GetCurrentGlobalSpeed`, `GetIsPaused` | method | `int`, `double` or `bool`, with an optional `containingObject` | Read the clock. |
| `SetTarget`, `GetTarget`, `SetTargetName`, `GetTargetName`, `SetTargetProperty`, `GetTargetProperty` | method | `static` attached accessors on a `DependencyObject`: `DependencyObject?`, `string?`, `PropertyPath?` | Name what an animation changes. All default to `null`. They throw `ArgumentNullException` for a `null` element. |
| `TargetProperty`, `TargetNameProperty` | field | `static DependencyProperty` | Identifiers of the `Target` and `TargetName` attached properties. |

</details>

Give `BeginStoryboard` a `Name`. A control action finds it by that name on the same element. See [Styles and triggers](../fundamentals/styles-and-triggers.md).

```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

var dim = new DoubleAnimation(0.5, TimeSpan.FromSeconds(0.2));
Storyboard.SetTargetProperty(dim, new PropertyPath(UIElement.OpacityProperty));

var enter = new EventTrigger(UIElement.MouseEnterEvent);
enter.Actions.Add(new BeginStoryboard { Name = "Dim", Storyboard = new Storyboard { Children = { dim } } });

var leave = new EventTrigger(UIElement.MouseLeaveEvent);
leave.Actions.Add(new StopStoryboard { BeginStoryboardName = "Dim" });

button.Style = new Style(typeof(Button)) { Triggers = { enter, leave } };
```

With no target set, the animation changes the element that the storyboard begins on.

> [!IMPORTANT]
> **Limit: element triggers do not run.** On the `Portable` backend, an `EventTrigger` in an element's own `Triggers` collection never fires. Put it in a `Style` or a template, as above, or subscribe to the event and call `Begin`.

> [!IMPORTANT]
> **Limit: nested groups do not animate.** On the `Portable` backend, `Storyboard` applies only its direct child animations. Animations inside a child `ParallelTimeline` or `Storyboard` change nothing. Add every animation straight to `Children`.

Two more traps concern how you start a storyboard and how you name its target.

> [!WARNING]
> **Watch out: controls that do nothing.** `Begin` without `isControllable: true` gives you no way to pause or stop later. `Pause`, `Stop` and `Seek` then do nothing. `BeginStoryboard` is always controllable.

> [!WARNING]
> **Watch out: a wrong target is silent.** On the `Portable` backend, a target name or property that is not found is usually skipped with no error. In a nested property path, put each step in parentheses, such as `(UIElement.RenderTransform).(TranslateTransform.X)`.

`TranslateTransform.X` and `TranslateTransform.Y` have a default of `0`.

Storyboards animate `UIElement`, `ContentElement` and `Animatable` objects, such as brushes and transforms. Other targets are skipped.

Pass the same element to `Pause`, `Stop` and the `GetCurrent...` methods that you passed to `Begin`. After you begin with no element, use the forms with no element.

## Collections and supporting types

### Animatable objects and property handover

`UIElement`, `ContentElement` and `Animatable` objects accept animations. A handoff behavior says what happens to an animation that is already running on the property.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IAnimatable` | interface | Is implemented by objects whose properties can be animated. | `BeginAnimation`, `ApplyAnimationClock`, `GetAnimationBaseValue`, `HasAnimatedProperties` |
| `Animatable` | abstract class | Is the base for freezable objects that can be animated, such as brushes. | `BeginAnimation`, `ApplyAnimationClock`, `Clone` |
| `HandoffBehavior` | enum | Says whether a new animation replaces the old one or joins it. | Values: `SnapshotAndReplace`, `Compose` |
| `FillBehavior` | enum | Says whether the property keeps the end value. | Values: `HoldEnd`, `Stop` |
| `SlipBehavior` | enum | Says whether a parallel timeline grows or waits when media falls behind. | Values: `Grow`, `Slip` |

`GetAnimationBaseValue` gives the value the property has without the animation.

The `SlipBehavior` default on `ParallelTimeline` is `Grow`.

`SlipBehavior.Slip` is rarely needed. It works only on the top timeline, with no reverse, no speed-up or slow-down and no repeat duration. Other use throws `NotSupportedException`. On the `Portable` backend, storyboards do not drive [media playback](../graphics/media-playback.md).

### Timing values

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RepeatBehavior` | struct | Says how many times, or for how long, a timeline repeats. | `new RepeatBehavior(count)`, `new RepeatBehavior(TimeSpan)`, `Forever`, `HasCount`, `Count`, `HasDuration`, `Duration` |
| `KeyTime` | struct | Says when a key frame is reached. | `FromTimeSpan`, `FromPercent`, `Uniform`, `Paced`, `Type`, `TimeSpan`, `Percent` |
| `KeyTimeType` | enum | Says which kind of `KeyTime` it is. | Values: `Uniform`, `Percent`, `TimeSpan`, `Paced` |
| `KeySpline` | class | Sets the speed curve of a spline key frame with two control points. | `ControlPoint1`, `ControlPoint2`, `GetSplineProgress` |

A `TimeSpan` converts to a `KeyTime` on its own. A percent is a number from 0.0 to 1.0 of the duration. `Uniform` is the default and gives frames equal time. `Paced` gives bigger changes more time, to keep the speed steady.

`Count` and `Duration` on `RepeatBehavior` throw `InvalidOperationException` when the value is of another kind. Check `HasCount` or `HasDuration` first.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `RepeatBehavior` | constructor | `(double count)`<br>`(TimeSpan duration)` | The `RepeatBehavior` constructor throws `ArgumentOutOfRangeException` for a negative or non-finite count, or a negative duration. |
| `FromTimeSpan` | method | `static KeyTime (TimeSpan timeSpan)` | `FromTimeSpan` throws `ArgumentOutOfRangeException` for a negative time. |
| `FromPercent` | method | `static KeyTime (double percent)` | `FromPercent` throws `ArgumentOutOfRangeException` below 0.0 or above 1.0. |
| `TimeSpan` | property | `TimeSpan`, get only | `KeyTime.TimeSpan` throws `InvalidOperationException` for another kind of key time. |
| `Percent` | property | `double`, get only | `KeyTime.Percent` throws `InvalidOperationException` for another kind of key time. |
| `KeySpline` | constructor | `(Point, Point)` or `(x1, y1, x2, y2)` | The `KeySpline` constructor throws `ArgumentException` when a control point's x value is outside 0 to 1. |
| `ControlPoint1` | property | `Point` | First control point. Setting `ControlPoint1` throws `ArgumentException` when x is outside 0 to 1. |
| `ControlPoint2` | property | `Point` | Second control point. Setting `ControlPoint2` throws `ArgumentException` when x is outside 0 to 1. |

### Collections

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `TimelineCollection` | sealed class | Holds the children of a timeline group. | `Add`, `Insert`, `Remove`, `Count`, indexer |
| `ClockCollection` | class | Lists the child clocks of a clock group. It is read-only, so `Add`, `Remove` and `Clear` throw `NotSupportedException`. | `Count`, indexer, `Contains` |
| `IKeyFrame` | interface | Gives the time and value of any key frame. | `KeyTime`, `Value` |
| `IKeyFrameAnimation` | interface | Gives the frame list of any key-frame animation. | `KeyFrames` |
| `IAnimation` | interface | Gets an animated value without knowing the value type. | `GetCurrentValue` |

Each value type has its own key-frame list. All have `Add`, `Insert`, `Remove`, `RemoveAt`, `Clear`, `Count`, an indexer (`[int index]`) and a shared frozen `Empty` list.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `BooleanKeyFrameCollection` | class | Holds `bool` key frames. | Shared members |
| `ByteKeyFrameCollection` | class | Holds `byte` key frames. | Shared members |
| `CharKeyFrameCollection` | class | Holds `char` key frames. | Shared members |
| `ColorKeyFrameCollection` | class | Holds `Color` key frames. | Shared members |
| `DecimalKeyFrameCollection` | class | Holds `decimal` key frames. | Shared members |
| `DoubleKeyFrameCollection` | class | Holds `double` key frames. | Shared members |
| `Int16KeyFrameCollection` | class | Holds `short` key frames. | Shared members |
| `Int32KeyFrameCollection` | class | Holds `int` key frames. | Shared members |
| `Int64KeyFrameCollection` | class | Holds `long` key frames. | Shared members |
| `MatrixKeyFrameCollection` | class | Holds `Matrix` key frames. | Shared members |
| `ObjectKeyFrameCollection` | class | Holds object key frames. | Shared members |
| `Point3DKeyFrameCollection` | class | Holds `Point3D` key frames. | Shared members |
| `PointKeyFrameCollection` | class | Holds `Point` key frames. | Shared members |
| `QuaternionKeyFrameCollection` | class | Holds `Quaternion` key frames. | Shared members |
| `RectKeyFrameCollection` | class | Holds `Rect` key frames. | Shared members |
| `Rotation3DKeyFrameCollection` | class | Holds `Rotation3D` key frames. | Shared members |
| `SingleKeyFrameCollection` | class | Holds `float` key frames. | Shared members |
| `SizeKeyFrameCollection` | class | Holds `Size` key frames. | Shared members |
| `StringKeyFrameCollection` | class | Holds `string` key frames. | Shared members |
| `ThicknessKeyFrameCollection` | class | Holds `Thickness` key frames. | Shared members |
| `Vector3DKeyFrameCollection` | class | Holds `Vector3D` key frames. | Shared members |
| `VectorKeyFrameCollection` | class | Holds `Vector` key frames. | Shared members |

On every key-frame list, `Insert` throws `ArgumentOutOfRangeException` for a bad index. Through `IList`, `Add` and `Insert` throw `ArgumentException` for a frame of another type.

<details>
<summary><code>TimelineCollection</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TimelineCollection` | constructor | `(IEnumerable<Timeline> collection)` | The `TimelineCollection` constructor throws `ArgumentException` for a `null` entry. |
| `Add` | method | `void (Timeline value)` | `TimelineCollection.Add` throws `ArgumentException` for `null`. `IList.Add` also throws it for another type. |
| `Insert` | method | `void (int index, Timeline value)` | `TimelineCollection.Insert` throws `ArgumentException` for `null` or another type, and `ArgumentOutOfRangeException` for a bad index. |
| `CopyTo` | method | `void (Timeline[] array, int index)` | `CopyTo` throws `ArgumentOutOfRangeException` when the index is negative or the array is too small. Through `ICollection`, it throws `ArgumentException` for an array of the wrong shape or type. |

</details>

### Errors and text conversion

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `AnimationException` | sealed class | Is thrown when putting an animated value on a property fails. | `Clock`, `Property`, `Target`, `InnerException` |
| `RepeatBehaviorConverter` | sealed class | Turns text such as `Forever`, `3x` or `0:0:5` into a `RepeatBehavior`. | `ConvertFrom`, `ConvertTo` |

`BeginAnimation` throws `ArgumentException` when the property is read-only, forbids animation or has a different value type.
