# Animation

[Docs](../README.md) > [Graphics](README.md) > Animation

**In one line:** an animation changes a property value smoothly over time.

You say where to start, where to end and how long it takes. WPF works out the values in between.

Animations are the usual WPF way to create movement. Use `BeginAnimation` to animate one property from code. Use a [storyboard](#run-animations-together-with-a-storyboard) to control several animations as one.

> [!NOTE]
> **Only dependency properties can be animated.** `Opacity`, `Width` and `Angle` are examples.

> [!IMPORTANT]
> **Limit: create storyboards in C#.** The portable XAML compiler accepts only `DoubleAnimation` resources. It does not accept storyboards, other animation types or event triggers yet.

## Fade something in

```csharp
using System.Windows;
using System.Windows.Media.Animation;

var fade = new DoubleAnimation
{
    From = 0,
    To = 1,
    Duration = TimeSpan.FromMilliseconds(500),
};

panel.BeginAnimation(UIElement.OpacityProperty, fade);
```

Call `BeginAnimation` on the UI thread. It returns at once and the animation runs while your code continues.

## Declare an animation in XAML

You can store a `DoubleAnimation` in XAML as a resource. Start it from code.

```xml
<Grid x:Name="Root" Loaded="OnLoaded">
  <Grid.Resources>
    <DoubleAnimation x:Key="FadeIn" From="0" To="1" Duration="0:0:0.5" />
  </Grid.Resources>
</Grid>
```

```csharp
private void OnLoaded(object? sender, RoutedEventArgs e) =>
    Root.BeginAnimation(UIElement.OpacityProperty, (DoubleAnimation)Root.FindResource("FadeIn"));
```

Durations are written as `hours:minutes:seconds`.

## Match the animation to the value type

| Value type | Animation | Example property |
| --- | --- | --- |
| `double` | `DoubleAnimation` | `Opacity`, `Width`, `Angle` |
| `Color` | `ColorAnimation` | `SolidColorBrush.Color` |
| `Point` | `PointAnimation` | `EllipseGeometry.Center` |
| `Thickness` | `ThicknessAnimation` | `Margin` |

To change the color of a background, animate the brush.

```csharp
var brush = new SolidColorBrush(Colors.White);
panel.Background = brush;
brush.BeginAnimation(SolidColorBrush.ColorProperty,
    new ColorAnimation(Colors.Orange, TimeSpan.FromSeconds(1)));
```

> [!WARNING]
> **Watch out: ready-made brushes are [frozen](../fundamentals/dependency-properties.md).** Animating a brush such as `Brushes.White` throws `InvalidOperationException`. Create your own `SolidColorBrush`.

## Set the timing

| Property | What it does |
| --- | --- |
| `Duration` | How long one run takes. |
| `BeginTime` | A delay before it starts. |
| `From`, `To`, `By` | Start value, end value or amount to add. |
| `AutoReverse` | Run back to the start after reaching the end. |
| `RepeatBehavior` | Repeat a count of times, for a length of time or `Forever`. |
| `FillBehavior` | What happens at the end. |
| `SpeedRatio` | Play faster or slower. |

If you leave out `From`, the animation starts at the current value.

```csharp
var pulse = new DoubleAnimation(1.0, 0.3, TimeSpan.FromSeconds(0.8))
{
    AutoReverse = true,
    RepeatBehavior = RepeatBehavior.Forever,
};
```

![A value rises in a straight line from From to To over one Duration. AutoReverse then brings it back to From over a second Duration.](../images/graphics/animated-value-with-auto-reverse.jpg)

`FillBehavior.HoldEnd` is the default. The property stays at the final value. `FillBehavior.Stop` lets the property return to its own value.

> [!WARNING]
> **Watch out: a later set seems to do nothing.** A finished animation still holds its final value. Stop the animation before you set the property in code.

To stop it, pass `null`:

```csharp
panel.BeginAnimation(UIElement.OpacityProperty, null);
```

## Run animations together with a storyboard

A storyboard is a group of animations that you start and stop together.

```csharp
var slide = new DoubleAnimation(-100, 0, TimeSpan.FromSeconds(0.4));
Storyboard.SetTarget(slide, title);
Storyboard.SetTargetProperty(slide, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));

var appear = new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.4));
Storyboard.SetTarget(appear, title);
Storyboard.SetTargetProperty(appear, new PropertyPath(UIElement.OpacityProperty));

title.RenderTransform = new TranslateTransform();
var intro = new Storyboard { Children = { slide, appear } };

intro.Begin(this, isControllable: true);
intro.Pause(this);
intro.Resume(this);
intro.Stop(this);
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
stateDiagram-v2
    [*] --> Stopped
    Stopped --> Running: Begin
    Running --> Paused: Pause
    Paused --> Running: Resume
    Running --> Stopped: Stop
    Paused --> Stopped: Stop
```

Pass `isControllable: true` if you want to pause, resume, seek or stop it later. See [Transforms](transforms.md) for `TranslateTransform`.

## Know when it finishes

This example shows a message when a box reaches its new width. Subscribe before you start the animation.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Media.Animation;

var move = new DoubleAnimation(300, TimeSpan.FromSeconds(1));
IDisposable subscription = move.ObserveCompleted()
    .Subscribe(_ => status.Text = "Arrived");
box.BeginAnimation(FrameworkElement.WidthProperty, move);

// Later, when the view closes:
subscription.Dispose();
```

In plain C#, the `Completed` event does the same job.

## Limits

These apply to the `Portable` backend.

- Animations update about 60 times each second on a timer. They are not tied to the refresh of the screen.
- A storyboard cannot drive media playback. See [Media playback](media-playback.md).

## Go deeper

### How it works

1. `BeginAnimation` makes a clock from your animation. [`Clock`](../reference/system-windows-media-animation.md) holds the running state.
2. The clock registers with one scheduler per dispatcher.
3. The scheduler runs a 16 millisecond `DispatcherTimer` at `Render` priority.
4. Each tick measures real elapsed time, so a slow tick does not slow the animation.
5. The new value is written to the property, and the window is drawn again if needed.

The timer stops when no clock needs it.

A storyboard creates a clock tree that mirrors its timelines. The root clock is scheduled. Child clocks take their time from the root.

`Storyboard.Begin` matches each direct child to a target and a property. It then applies that child's clock.

> [!WARNING]
> **Watch out: a storyboard inside a storyboard animates nothing.** Only direct animation children are applied to targets. A nested `Storyboard` or `ParallelTimeline` runs on the clock but sets no values.

> [!WARNING]
> **Watch out: a target that does not resolve is skipped silently.** A wrong `TargetName` or property path raises no error.

### Every option

| Property | Default |
| --- | --- |
| `BeginTime` | `0` |
| `Duration` | `Automatic`, which is 1 second for an animation |
| `FillBehavior` | `HoldEnd` |
| `RepeatBehavior` | Once |
| `AutoReverse` | `false` |
| `SpeedRatio` | `1`. It must be finite and above `0`. |

See [`Storyboard`](../reference/system-windows-media-animation.md) for `Pause`, `Resume`, `Seek`, `SkipToFill` and `SetSpeedRatio`. These do nothing unless you began with `isControllable: true`.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| The animation type does not match the property | `ArgumentException`. |
| A read-only property, or one that forbids animation | `ArgumentException`. |
| An unknown `HandoffBehavior` | `ArgumentOutOfRangeException`. |
| The dispatcher has shut down | `InvalidOperationException`. |
| `BeginTime` set to `null` | The animation does not run. |

### Threading

Start and control animations on the UI thread of the target.

### Differences from WPF

- Ticks come from a dispatcher timer, not from a render thread. A busy UI thread delays animation.
- Nested storyboards and unresolved targets behave as shown in the warnings above.

### Source

- `src/RPF.PresentationCore/Animation/AnimationScheduler.cs`
- `src/RPF.PresentationCore/Animation/Clock.cs`
- `src/RPF.PresentationCore/Animation/AnimationStore.cs`
- `src/RPF.PresentationFramework/Animation/Storyboard.cs`

## See also

- [Advanced animation](animation-advanced.md), for key frames, easing, paths, clocks and your own animation types
- [Transforms](transforms.md)
- [Brushes and pens](brushes.md)
- [Styles and triggers](../fundamentals/styles-and-triggers.md)
