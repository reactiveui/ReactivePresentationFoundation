# Performance

[Docs](README.md) > Performance

**In one line:** Recorded Windows measurements show where RPF is faster or slower than WPF.

This page compares RPF with Microsoft's Windows Presentation Foundation (WPF). It uses recorded measurements of one dashboard application on Windows.

The short answer: the newest recorded RPF build updated bound values faster than WPF, but was equal or slower at layout. Earlier builds did worse. No speed comparison with WPF exists for Linux or macOS, because WPF does not run there.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"xyChart": {"plotColorPalette": "#3A7BFF, #7A3DFF"}, "fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
xychart-beta
    title "Update bound values, newest recorded build (lower is better)"
    x-axis "Sensors and framework" ["16 WPF", "16 RPF", "64 WPF", "64 RPF", "256 WPF", "256 RPF"]
    y-axis "Mean time in microseconds" 0 --> 1000
    bar [101.83, 0, 283.80, 0, 918.50, 0]
    bar [0, 59.95, 0, 203.34, 0, 850.25]
```

Blue bars are WPF. Violet bars are RPF.

## See how RPF is built to be fast

The `WindowsWpf` [backend](getting-started/backends-and-platforms.md) is the default on Windows. The points below apply to the `Portable` backend, except where noted.

- **XAML becomes C# at build time.** The build turns the XAML files in your project into C#. See [XAML](fundamentals/xaml.md).
- **Reactive members are generated.** Members such as `ObserveText()` are written when RPF is built, so they use no [reflection](platform/native-aot-and-trimming.md). They work on both backends. See [Reactive RPF](reactive/README.md).
- **[Skia](graphics/rendering.md) does the drawing.** RPF tries the graphics card first and uses the main processor if it cannot. See [How RPF draws](graphics/rendering.md).
- **Unchanged frames aim to allocate nothing.** To allocate is to create a new object in memory, which the runtime must later free. RPF's rule is that drawing an unchanged frame allocates nothing, and tests check it for scenes of common controls. Moving the pointer and changing content can still allocate.
- **Lists virtualize.** `ListBox`, `ListView` and `DataGrid` create controls only for the items you can see. See [UI virtualization](controls/virtualization.md).

## Compare RPF with WPF

Every number here comes from one test application: an operations dashboard built from the same source for WPF and for RPF's `Portable` backend. It opens four windows and shows 16, 64 or 256 sensors. The content of each window is 1280 by 800 units.

The conditions for all tables were:

| Condition | Value |
| --- | --- |
| Operating system | Windows (version not recorded) |
| .NET | 10.0.12 |
| Garbage collector | Workstation |
| Processor setup | Fixed CPU affinity `0x554`, High Performance power mode |
| Tool | BenchmarkDotNet, 8 warmup and 20 measured iterations |
| Date | Not recorded |

Times are the mean, plus or minus the error that BenchmarkDotNet reports. A lower time is better. "Inconclusive" means the two error ranges overlap, so the test shows no difference.

The tables show four RPF builds. The WPF side was measured again for each build. The build labels give the order of the runs. "Newest" means the newest recorded comparison, not the current code, which was not measured again for this page.

### Update bound values

This workload changes the sensor data and waits until the [bindings](data/data-binding.md) have updated the screen elements. Times are in microseconds (μs).

| RPF build | Sensors | WPF | RPF | RPF result |
| --- | ---: | ---: | ---: | --- |
| Newest | 16 | 101.83 ±3.064 | 59.95 ±0.467 | Faster |
| Newest | 64 | 283.80 ±21.101 | 203.34 ±3.649 | Faster |
| Newest | 256 | 918.50 ±27.299 | 850.25 ±20.041 | Faster |
| Second newest | 16 | 100.04 ±1.565 | 82.24 ±3.316 | Faster |
| Second newest | 64 | 270.68 ±8.892 | 277.36 ±4.670 | Inconclusive |
| Second newest | 256 | 933.80 ±32.067 | 1,103.57 ±40.489 | Slower |
| Third newest | 16 | 104.48 ±4.814 | 78.18 ±2.997 | Faster |
| Third newest | 64 | 272.25 ±7.944 | 265.48 ±2.744 | Inconclusive |
| Third newest | 256 | 953.48 ±47.215 | 1,067.02 ±21.491 | Slower |
| Oldest | 16 | 110.965 ±4.9748 | 196.521 ±3.5477 | Slower |
| Oldest | 64 | 258.427 ±7.8371 | 683.085 ±18.8980 | Slower |
| Oldest | 256 | 903.479 ±15.6840 | 3,419.799 ±98.8547 | Slower |

In the newest build, RPF was about 41%, 28% and 7% faster at 16, 64 and 256 sensors.

### Lay out the window

This workload marks the [layout](fundamentals/layout.md) as out of date and runs it again. Times are in microseconds (μs).

| RPF build | Sensors | WPF | RPF | RPF result |
| --- | ---: | ---: | ---: | --- |
| Newest | 16 | 11.61 ±0.912 | 13.39 ±0.504 | Slower |
| Newest | 64 | 11.57 ±0.431 | 13.00 ±1.394 | Inconclusive |
| Newest | 256 | 12.30 ±0.600 | 13.80 ±0.295 | Slower |
| Second newest | 16 | 12.46 ±0.557 | 18.95 ±0.395 | Slower |
| Second newest | 64 | 11.91 ±1.065 | 19.23 ±0.312 | Slower |
| Second newest | 256 | 11.63 ±0.240 | 22.79 ±0.398 | Slower |
| Third newest | 16 | 11.25 ±0.315 | 19.87 ±0.226 | Slower |
| Third newest | 64 | 11.79 ±0.309 | 20.90 ±1.035 | Slower |
| Third newest | 256 | 11.48 ±0.222 | 17.89 ±0.953 | Slower |
| Oldest | 16 | 12.602 ±1.3087 | 7,761.495 ±154.0348 | Slower |
| Oldest | 64 | 10.247 ±0.2587 | 23,905.911 ±444.1962 | Slower |
| Oldest | 256 | 10.312 ±0.3464 | 90,595.523 ±1,109.5550 | Slower |

RPF never beat WPF at layout: the newest build was about 15% and 12% slower at 16 and 256 sensors.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"xyChart": {"plotColorPalette": "#3A7BFF, #7A3DFF"}, "fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
xychart-beta
    title "Lay out the window, newest recorded build (lower is better)"
    x-axis "Sensors and framework" ["16 WPF", "16 RPF", "64 WPF", "64 RPF", "256 WPF", "256 RPF"]
    y-axis "Mean time in microseconds" 0 --> 15
    bar [11.61, 0, 11.57, 0, 12.30, 0]
    bar [0, 13.39, 0, 13.00, 0, 13.80]
```

Blue bars are WPF. Violet bars are RPF.

### Draw to an image without the graphics card

This workload draws the content of all four windows into one image on the main processor. WPF uses `RenderTargetBitmap`. RPF uses a Skia image surface. Only the oldest build has this comparison. Times are in milliseconds (ms).

| RPF build | Sensors | WPF | RPF | RPF result |
| --- | ---: | ---: | ---: | --- |
| Oldest | 16 | 79.4038 ±1.7344 | 2.9629 ±0.0141 | Faster |
| Oldest | 64 | 81.3956 ±0.9231 | 5.3459 ±0.1194 | Faster |
| Oldest | 256 | 88.2957 ±0.6041 | 15.4819 ±0.1873 | Faster |

RPF drew the image about 5.7 to 26.8 times faster, but this does not show how fast either framework draws a window on screen.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"xyChart": {"plotColorPalette": "#3A7BFF, #7A3DFF"}, "fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
xychart-beta
    title "Draw to an image on the main processor, oldest build (lower is better)"
    x-axis "Sensors and framework" ["16 WPF", "16 RPF", "64 WPF", "64 RPF", "256 WPF", "256 RPF"]
    y-axis "Mean time in milliseconds" 0 --> 100
    bar [79.4038, 0, 81.3956, 0, 88.2957, 0]
    bar [0, 2.9629, 0, 5.3459, 0, 15.4819]
```

Blue bars are WPF. Violet bars are RPF.

## Compare with other frameworks

- **Avalonia:** no speed comparison between RPF and Avalonia is recorded.
- **Uno Platform:** no comparison between RPF and Uno Platform is recorded.
- **WinUI:** no comparison between RPF and WinUI is recorded.
- **.NET Multi-platform App UI (.NET MAUI):** no comparison between RPF and .NET MAUI is recorded.

## Know what these numbers leave out

- **One application.** A dashboard is not your application. Text editing, large lists, animation and startup time were not compared with WPF.
- **One machine setup.** The processor and memory were not recorded. Another computer can give other results.
- **Windows and .NET 10 only.** Nothing here measures Linux, macOS or .NET 11.
- **No graphics card.** The drawing test used the main processor. A WPF window normally draws with the graphics card, and RPF can too. That path was not compared.
- **Not the same pixels.** Fonts and default themes differ between the two, so they do not draw exactly the same picture.
- **Not exactly the same steps.** Each framework signals the end of a binding update in its own way, and that cost is inside the time. Each time also includes the small cost of sending the work to the UI thread.
- **No memory comparison.** No matching per-operation memory figures for WPF and RPF are recorded.
- **A development preview.** RPF is still changing. Some WPF behavior is partial, and speed can move in either direction between versions.

> [!IMPORTANT]
> **Limit: these results cover only the `Portable` backend.** With the default `WindowsWpf` backend on Windows, your application runs on Microsoft's WPF.

## Measure your own application

Your own application is the test that matters. [Measure performance](contribute/measure-performance.md) explains how to run a benchmark, compare two results and find where memory is allocated.

The RPF repository has benchmark projects under `benchmarks/`. These are useful starting points:

| Project | What it measures |
| --- | --- |
| `RPF.Dashboard.Benchmarks` | The WPF and RPF dashboard comparison on this page. It needs both dashboard builds. |
| `RPF.SteadyFrame.Benchmarks` | Frames of a window with common controls that does not change. |
| `RPF.HotPaths.Benchmarks` | Work that runs often, such as drawing and command checks. |
| `RPF.TextLayout.Benchmarks` | Text layout. |
| `RPF.PropertySystem.Benchmarks` | [Dependency properties](fundamentals/dependency-properties.md). |
| `RPF.Reactive.Benchmarks` | The reactive members. |

## See also

- [How RPF draws](graphics/rendering.md)
- [UI virtualization](controls/virtualization.md)
- [Data binding](data/data-binding.md)
- [Layout](fundamentals/layout.md)
