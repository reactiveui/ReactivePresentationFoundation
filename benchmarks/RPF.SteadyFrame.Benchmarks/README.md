# Steady frames of common controls

This BenchmarkDotNet project measures the frames of a scene that does not change. The scene is in
`tests/RPF.Wpf.Skia.Tests/SteadyFrameScene.cs`, and the warmed allocation tests in
`tests/RPF.Wpf.Skia.Tests/SteadyFrameAllocationTests.cs` use the same scene.

The scene is a two-column `Grid` on a 480 by 720 raster. It holds a `TextBlock`, a `Button` with text, a `CheckBox`, a
`RadioButton`, an unfocused and a focused `TextBox`, two `ListBox` controls of 50 strings (one virtualizing, one not), a
closed `ComboBox`, a `Slider`, a determinate `ProgressBar`, an `Image` of a `WriteableBitmap`, an `Ellipse`, a
`Rectangle` with a gradient, a `Path`, a `StackPanel` of `Label` controls, and an `ItemsControl` with a `DataTemplate`
bound to objects. RPF does not blink the caret. `TextBoxBase` shows the caret while the box has keyboard focus, so a
focused box needs no separate blink frame.

The four workloads run after `UpdateLayout` and after the renderer has drawn the scene to an `SKCanvas`:

- `LayOut`: `UpdateLayout` with nothing invalid.
- `Render`: `SkiaVisualRenderer.Render` of the unchanged tree.
- `Frame`: the application frame without a native window: `Dispatcher` pump, `UpdateLayout` and render. The
  `PlatformWpfWindow` loop itself is not measured, because its constructor is internal to `RPF.Platform`.
- `Hover`: the pointer moves from one button to the other, then the next frame.

```sh
dotnet run -c Release -f net11.0 --project benchmarks/RPF.SteadyFrame.Benchmarks -- --filter '*' --inProcess
dotnet run -c Release -f net11.0 --project benchmarks/RPF.SteadyFrame.Benchmarks -- --trace hover 600
```

`--trace <layout|render|frame|hover> <count>` runs one workload in a loop for an EventPipe trace and prints the bytes
each operation allocated on the current thread.

## Measurements, 21 December 2026 (perf5)

Linux x64 (Ubuntu 24.04.5, Intel Xeon 2.10 GHz, 4 cores), SDK 11.0.101, .NET 10.0.16 and 11.0.1, BenchmarkDotNet
0.15.8 in-process, 6 warmup and 20 measured iterations of 250 ms. The baseline was the unchanged source at `7b722fe9`,
run in the same session. The values are means with the 99.9% error. No interval overlaps, so every result below is
conclusive.

| Workload | Runtime | Baseline | Change |
| --- | --- | --- | --- |
| LayOut | net10.0 | 182.0 ± 2.5 ns | 90.5 ± 0.5 ns |
| Render | net10.0 | 3.871 ± 0.083 ms | 2.848 ± 0.066 ms |
| Frame | net10.0 | 3.941 ± 0.066 ms | 2.894 ± 0.056 ms |
| Hover | net10.0 | 5.071 ± 0.090 ms | 3.211 ± 0.067 ms |
| LayOut | net11.0 | 179.1 ± 1.5 ns | 88.0 ± 0.6 ns |
| Render | net11.0 | 3.691 ± 0.068 ms | 2.894 ± 0.054 ms |
| Frame | net11.0 | 3.748 ± 0.042 ms | 2.863 ± 0.047 ms |
| Hover | net11.0 | 4.974 ± 0.072 ms | 3.242 ± 0.016 ms |

Bytes per operation on the current thread. The test values are the minimum over 5 interleaved rounds of 40 operations
after 20 warmup operations (`net11.0`). The trace values are the mean over 400 operations of `--trace`.

| Workload | Baseline (test) | Change (test) | Change (trace, net10.0 / net11.0) |
| --- | --- | --- | --- |
| LayOut | 96 | 0 | 0 / 0 |
| Render | 476,328 | 0 | 0.2 / 0 |
| Frame | 476,424 | 0 | 0.2 / 0 |
| Hover | 1,000,048 | below 12,000 | 7,935 / 7,828 |

EventPipe `gc-verbose` traces of the changed source sampled no allocation below the `LayOut`, `Render` and `Frame`
benchmark methods (200,000, 1,000 and 1,000 operations). The 0.2 bytes on `net10.0` is about 80 bytes over the
400 operations and does not repeat in the warmed tests.

The baseline allocations and what removed them:

- `UpdateLayout` raised `LayoutUpdated` after every call. It made a snapshot of the subscribers and a dispatcher
  processing scope. It now raises the event only after a measure or arrange ran, as the WPF `LayoutManager` does, and
  the snapshot uses a rented array. `HwndHost` relied on the extra event to build its window once a shown `Window` had
  its native window. It now builds it when the window raises `ContentRendered` after showing its native window. A
  window class that overrides `OnContentRendered` without calling the base method delays the hosted window until the
  next layout that does work.
- `Shape.OnRender` drew `RenderedGeometry`, an unfrozen copy of the defining geometry, each time a shape recorded.
  This made the theme glyphs about 379 KB per frame, because each copy was flattened again. The shape now draws a
  private frozen copy, as WPF does.
- The renderer flattened each geometry and built its `SKPath` every frame. Frozen geometries and the mutable path and
  primitive geometries now keep their flattened figures and paths. The cache is invalidated by `Changed` and does not
  keep the geometry alive. An unfrozen `StreamGeometry` is still rebuilt each frame, because its content change does
  not raise `Changed`, which is also true in WPF.
- Frozen gradient brushes keep their shader paint for up to four bounds. A `WriteableBitmap` keeps its `SKImage`
  until it reports a change.
- Clip, transform and opacity layers no longer create a draw command or a paint for each visual. The viewport render
  scope is reused.
- `RectangleGeometry.FillContains` for a sharp rectangle without a transform no longer flattens the rectangle. This
  check runs in each hit test against a clip.
- On hover, the uniform pen of a `Border` is kept for the previous brush as well, and `UIElement.TranslatePoint`
  maps the point without creating a `MatrixTransform`.

## Allocations that remain in the hover frame

About 7.8 KB per hover on `net11.0`, sampled from 600 hovers (44 samples):

| Type | Bytes per hover | Call chain | Reason |
| --- | --- | --- | --- |
| `MouseEventArgs` | about 1,770 | `MouseDevice.RaiseHoverEvent` and `UIElement.RaiseMouseMove` from `DispatchPointerMoved` | The routed `MouseEnter`, `MouseLeave` and `MouseMove` events need their own argument objects. WPF allocates them too. |
| `Func<DependencyObject, bool>` | about 1,060 | `UIElement.SetMouseOver` and `SetMouseDirectlyOver` to `SetDerivedReadOnlyBoolean` | A closure over the new value. Cached static delegates for `true` and `false` would remove it. It was left out to keep this change small. |
| Draw commands, `DrawCommand[]`, `DrawingRecorder` | about 1,060 | `Border.OnRender` and `TextBlock.OnRender` in `UIElement.RenderDrawing` | Each button records its drawing again after its trigger changed the brushes. The commands are kept as the new drawing. |
| Trigger evaluator dictionaries, `Action<Setter>` | about 530 | `TemplateTriggerEvaluator.ApplyValues` | The template triggers of both buttons apply and remove their setters. Rewriting the trigger engine was out of scope. |
| `TextCluster[]` and its enumerator | about 530 | `TextBlock.HitInlineFragment` to `SkiaTextMeasurer.Shape` | The input hit test shapes the inline text again to find the character under the pointer. The shaping is not cached. |
| `InputHitTester`, `PointHitTestParameters`, `PointHitTestResult`, `HitTestResultCallback` | about 880 | `UIElement.HitTestInput` and `VisualTreeHelper.HitTest` | The public hit-test API needs these objects. The filter closure of `VisualTreeHelper.FilterPrecomputedDrawingSubtrees` is also made for each hit test; removing it would need its state passed through the traversal. |
| `DispatcherDelegateOperation`, `Func<object>` | about 350 | `MouseDevice.PostSynchronize` to `Dispatcher.BeginInvoke` | The hit test after layout is queued as a dispatcher operation, as WPF queues it. The `Action` is now created once per device. |
| Boxed `Boolean`, hover chain lists, `QueryCursorEventArgs` | about 710 | `SetDerivedReadOnlyBoolean`, `MouseGeometry.HoverChain` and `MouseDevice.ResolveCursor` | The value store boxes the new value. The chain and the cursor query are made for each move. |
| `Object`, `List<FrameworkElement>`, `LinkedListNode<UIElement>` | about 880 | `DependencyObject.SynchronizeFreezableChild` when a trigger value is removed or a binding refreshes, `Control.FindTemplateDeclaredElements` on `IsMouseOver`, and the layout queue node of `Border.OnPropertyChanged` | Property-system and layout-queue work for the brush change. Not changed here. |

## Where to look next

- `PlatformWpfWindow.PresentWithBitmap` creates an `SKCanvas` for each presented frame. The native loop presents
  nothing while no presentation is invalidated.
- The CPU profile of `Render` (EventPipe sampled thread time, 3,000 renders) spends 43% in
  `sk_canvas_restore_to_count`, which composites the opacity layers, and 10% in `DrawRectangle`. The profile of `Hover`
  spends 30% in the same restore call.
- A rounded rectangle or ellipse clip still builds an `SKRoundRect` for each frame. A `DrawingGroup` with opacity
  still rents a paint for each frame.
- A frozen `StreamGeometry` that is frozen while its writer is still open would keep the paths of the content it had
  at that time.

Verified on Linux. Not verified on Windows or macOS.
