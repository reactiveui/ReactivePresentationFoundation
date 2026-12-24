# ProgressBar

[Docs](../README.md) > [Controls](README.md) > ProgressBar

**In one line:** a `ProgressBar` shows how much of a long task is done.

The user cannot change it.

## Show progress

```xml
<ProgressBar x:Name="Progress" Height="20" Value="30" />
```

The range is 0 to 100 unless you change `Minimum` and `Maximum`.

![Two progress bars. With Value 30, the bar is filled for 30 percent of its width. With IsIndeterminate True, a block moves along the bar.](../images/controls/progress-bar-modes.jpg)

## Update it from an async task

`Progress<double>` sends each report back to the UI thread for you.

```xml
<StackPanel>
    <ProgressBar x:Name="Progress" Height="20" />
    <Button Content="Copy" Click="OnStart" />
</StackPanel>
```

```csharp
private async void OnStart(object sender, RoutedEventArgs e)
{
    var report = new Progress<double>(percent => Progress.Value = percent);
    await CopyFilesAsync(report);
}

private static async Task CopyFilesAsync(IProgress<double> report)
{
    for (int step = 1; step <= 10; step++)
    {
        await Task.Delay(200).ConfigureAwait(false);   // stands in for real work
        report.Report(step * 10);
    }
}
```

> [!WARNING]
> **Watch out: frozen window.** Never wait for the task with `.Result` or `.Wait()`. That freezes the window.

## Show that work is happening

Set `IsIndeterminate` when you do not know how long a task takes. The bar then shows a moving block.

```xml
<ProgressBar Height="20" IsIndeterminate="True" />
```

Turn it off when you know the value. `IsIndeterminate` does not change `Value`.

## Stand it upright

```xml
<ProgressBar Orientation="Vertical" Width="20" Height="120" Value="60" />
```

## Members you use most

| Member | What it does |
| --- | --- |
| `Value` | The amount done. |
| `Minimum`, `Maximum` | The range. |
| `IsIndeterminate` | Shows activity with no amount. |
| `Orientation` | `Horizontal` or `Vertical`. |
| `Foreground` | The color of the filled part. |

## Observe progress reactively

This example shows the percentage in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

IDisposable progress = Progress.ObserveValue()
    .Subscribe(value => Title = $"{value:0}% done");
Closed += (_, _) => progress.Dispose();
```

`ObserveIsIndeterminate()` watches that property.

## Go deeper

See the [`ProgressBar` reference row](../reference/system-windows-controls.md).

### How it works

`ProgressBar` sets the `Width` of `PART_Indicator` to a share of the width of `PART_Track`. The share is `(Value - Minimum) / (Maximum - Minimum)`.

RPF computes it again when the value, range, orientation, mode or track size changes. The share is 1 when the bar is indeterminate, or when `Maximum` is not above `Minimum`.

A vertical bar in the default theme turns the whole template by -90 degrees. So the code always sets `Width`. A custom vertical template must turn itself the same way.

### Every option

| Member | Type | Default | Effect |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | Lower bound. |
| `Maximum` | `double` | `100` | Upper bound. Never below `Minimum`. |
| `Value` | `double` | `0` | Held between the bounds. Binds two ways by default. |
| `SmallChange`, `LargeChange` | `double` | `0.1`, `1` | Inherited. The bar does not use them. |
| `IsIndeterminate` | `bool` | `false` | Shows activity. |
| `Orientation` | `Orientation` | `Horizontal` | Direction of the fill. |
| `ValueChanged` | routed event | | Bubbles. Raised when the held value changes. |

`Focusable` is `false`.

### Exceptions and edge cases

| Input | Result |
| --- | --- |
| `NaN` or infinity for a range property | `ArgumentException`. |
| `Value` outside the range | Shown at the nearest bound. |
| Range widened later | The value you set shows again. |
| `Maximum` below `Minimum` | `Maximum` is raised to `Minimum`. |

### Threading

Set `Value` on the UI thread. `Progress<T>` in the example above does that for you.

### Extend or replace it

| Template part | Type | Use |
| --- | --- | --- |
| `PART_Track` | `FrameworkElement` | The full length. |
| `PART_Indicator` | `FrameworkElement` | The filled part. RPF sets its width. |
| `PART_GlowRect` | `FrameworkElement` | Optional moving glow. |

The visual states are `Determinate` and `Indeterminate`. The default theme animates the `Indeterminate` state. A hidden bar uses `Determinate`, so it does not animate.

UI Automation gets a read-only range value pattern. The pattern is missing while the bar is indeterminate.

### Source

- `src/RPF.PresentationFramework/ProgressBar.cs`
- `schema/range-base.cs.template` (the `RangeBase` class)
- `src/RPF.PresentationFramework.Aero2/Themes/Aero2/ProgressBarStyles.cs`

## See also

- [Slider](slider.md)
