# ScrollViewer content margins

When a `ScrollContentPresenter` scrolls its own content, it offsets the content's assigned layout slot. A content element's margin is applied by that element during arrangement; using its already arranged bounds as another layout slot applied the margin a second time and could clip its contents.

The folder chooser workspace in the Operations Dashboard exposed the problem with a 16-pixel panel margin. On Windows, the RPF panel previously had a `(32, 32)` offset and a 639-pixel layout clip despite a 667.7-pixel text allocation. Genuine WPF 11 placed the panel at `(16, 16)` without a layout clip; after scrolling 24 pixels it placed the panel at `(16, -8)`. The updated RPF presenter uses the assigned slot, and the showcase using locally rebuilt framework assemblies placed the panel at `(16, 16)` without a clip. The formerly cut-off explanations were visible in that Windows check. This is a focused observation, not a claim of complete visual parity.

The `ScrollPresenterMarginTests` regression checks the margin, clip, scrolling and return to the origin. On Windows .NET 11, it failed against the original presenter and passed with the change. The broader `Scroll*` presentation suite passed 73 tests on Windows and Fedora 45 under .NET 11; the Windows coverage report covered all lines and branches of `ArrangeScrolledContent`. The Windows visual check used the existing packaged showcase with locally rebuilt framework assemblies temporarily substituted, rather than a newly packed SDK.

A separate two-axis check used a 400-by-400 child with the same margin in a 100-by-100 viewer. Genuine WPF 11 reported the panel at `(16, 16)` initially, `(-8, -8)` after scrolling both axes by 24 pixels, and `(16, 16)` after `ScrollToHome`, without a panel layout clip. Both focused RPF margin tests passed on Windows and Fedora 45 under .NET 11 with the same offsets and clip expectations.

On Fedora 45, the same workspace was opened under nested Weston with the Pixman software renderer and synthetic pointer input. Its long explanations wrapped within the panel without the horizontal cutoff observed on Windows before the fix. This observation also used the existing packaged showcase with locally rebuilt framework assemblies temporarily substituted; the original assemblies were restored and byte-checked afterward. It covers this workspace at one window size and does not establish complete WPF visual parity. macOS execution was not part of this check.

## Scrolling measurements

`ScrollPresenterMarginBenchmarks` alternates a pixel scroll between the origin and 200 pixels in a 640-by-440 viewport, with a 16-pixel content margin and 32 or 256 child borders. On Windows 11, BenchmarkDotNet 0.15.8 ran each version sequentially in process, with six warmups and 15 measurements. The error is the reported 99.9% confidence-interval half-width:

| Runtime | Children | Original | Updated |
| --- | ---: | ---: | ---: |
| .NET 10.0.15 | 32 | 425.8 ± 41.42 μs | 230.5 ± 1.65 μs |
| .NET 10.0.15 | 256 | 1,375.3 ± 7.67 μs | 295.3 ± 10.88 μs |
| .NET 11.0.0 | 32 | 367.2 ± 2.97 μs | 286.6 ± 46.12 μs |
| .NET 11.0.0 | 256 | 1,337.0 ± 9.42 μs | 276.0 ± 3.30 μs |

Separate EventPipe sampled-thread and `gc-verbose` captures covered both versions on both runtimes. The .NET 11 capture's largest sampled application allocation groups included `List<FrameworkElement>` in `Control.FindTemplateDeclaredElements` and `ValuePublicationPhase` in `DependencyObject.SetExpressionValue`; the original also sampled `SizeChangedEventArgs` in `FrameworkElement.OnRenderSizeChanged`. The .NET 11 CPU report included waits and harness activity; among reported application frames, `OnRenderSizeChanged` accounted for 1.42% exclusive and 1.48% inclusive in the original, while `FindTemplateDeclaredElements` accounted for 3.21% exclusive and inclusive in the updated run. These whole-process samples include setup, calibration and benchmark infrastructure. The profiler chose different operation counts, so the sampled byte totals are not comparable per-operation allocation rates and do not establish zero allocations.
