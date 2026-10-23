# Troubleshooting and compatibility limits

[Consumer documentation](../../README.md) · [Guide index](README.md)

## Troubleshooting and compatibility limits

| Symptom / diagnostic | Action |
| --- | --- |
| SDK cannot be resolved | Check the package feed, actual SDK version and nearest `global.json`; pack before opening samples |
| `RPF0003` | Use exactly `Portable` or `WindowsWpf` for `RPFBackend` |
| `RPF0005` | Restore a complete SDK containing the .NET 10 XAML compiler; check `RPFCompilerPath` overrides |
| `RPF0006` | Native WPF needs a Windows TFM such as `net10.0-windows` |
| `RPF0008` | For a source-backed Portable executable, select a supported `win-*`, `linux-*`, or `osx-*` runtime identifier |
| `RPF0009` | Build the repository native platform assets for the selected RID before building a source-backed Portable executable |
| `RPF0002` Windows Forms interop warning | Remove or isolate Windows Forms dependencies on the portable path |
| `RPF0004` compatibility notice | Informational preview notice; inspect actual unsupported-XAML errors and missing APIs |
| Unsupported XAML or binding option | Follow the file/line diagnostic, compare the implemented subset and adapt/isolate the feature |
| XAML exception includes a line or position | Use the coordinates to inspect the markup source; see the [XamlException contract and message behavior](../xaml-exception.md) |
| Generated members unavailable in an editor | Build once; subsequent design-time evaluation includes generated members |
| Native window/render library missing | Use a package set with the target RID's assets; local partial packages may lack other architectures |
| Text renders boxes or Linux font setup fails | Install suitable fonts or set `RPF_FONT_PATH`; fallback can only display glyphs covered by installed candidate fonts |
| Precompiled control fails to load | Check API/BAML requirements and Windows interop; rebuild its source where possible |

ScrollViewer supports physical scrolling, axis visibility policies, reactive offset/extent/viewport properties, wheel input, thumb dragging and track paging. Layout clips constrain both rendering and pointer targets. FrameworkElement supports minimum/maximum dimensions, including unbounded maxima. These features are exercised by the dashboard catalog and contract/raster tests; logical scrolling, virtualization, complete scrolling events and template parity remain further work.

Further work includes complete animation/clock trees, dependency-property precedence, arbitrary markup extensions, BAML, document/printing/media/3D/effects behavior, accessibility, IME, modal windows and Windows interop. Text editing and font fallback remain incomplete. Partial lists, tabs, [menus](../desktop-menus.md), media and 3D have scoped implementations; DataGrid, tree controls and remaining controls are tracked by the [desktop compatibility roadmap](../desktop-compatibility-backlog.md) and [current control ledger](../control-compatibility.md). See [portable limits](../architecture-and-compatibility.md#portable-limits), [rendering limits](../rendering-options.md), and [scoped performance measurements](../dashboard-profile.md). Those measurements do not establish overall WPF or all-platform performance parity.

Portable `WebBrowser` uses an independently written C# reactive provider and Native AOT C# adapter around the separately licensed Rust Servo engine. `RPF.Sdk` registers the provider lazily for portable executable projects; set `RPFEnableWebBrowser` to `false` to omit it. Deploy the external engine and its dependencies separately, and set `RPF_SERVO_ENGINE_PATH` to its absolute library path. Historical genuine-engine evidence is Linux x64 and used the original Rust adapter; adapter builds do not establish engine support on every platform. See the [browser compatibility assessment](../browser-compatibility.md) for verified features and remaining gaps.

Independent visible views, retained browser tabs, C# `InvokeScript`, navigation/history, keyboard/pointer input, usable RPF controls over browser content, software WebGL and WebAudio have local Linux evidence. Native popup creation and adoption preserve the real child document, opener and security context. Portable alert/confirm/prompt callbacks support owner-thread C# responses and reactive handler-policy observation; no default graphical dialog is supplied yet. These are partial compatibility features: portable `Document` and non-null `ObjectForScripting`, complete dialog support, security/failure edge cases and remaining engine platforms still require work. Windows projects using the Microsoft WPF backend retain its COM/ActiveX browser behavior. See the [completion assessment](../browser-compatibility.md), [provider deployment guide](../../src/RPF.Browser.Servo/README.md), [popup polling measurements](../browser-benchmarks.md) and [browser investigation guide](../browser-backend.md) for exact evidence and limits.

Skia text fallback preserves complete graphemes and uses the same selected glyphs for measurement, hit testing and drawing. Windows and macOS use native font matching. The Linux runtime excludes Fontconfig and lazily checks installed Noto Sans/Serif CJK Regular/Bold collections under `/usr/share/fonts/opentype/noto` and `/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf`. Install `fonts-noto-cjk` and `fonts-noto-color-emoji` before starting the application; restart after installing fonts because missing files are cached for the process lifetime. CJK fallback uses the available regular or bold face, including for italic requests. Installed glyph coverage and emoji composition determine the result; fallback does not guarantee support for every Unicode character or emoji sequence.

Skia font-cache lookups now use typed keys to avoid temporary strings while preserving case-insensitive face identity and bounded native-face retention. Six regression scenarios cover lookup allocation, fallback reuse, concurrency and capacity. Local A/B interaction measurements reduced masked drawing by 64 managed bytes per operation and a pair of splitter drags with layout by 512 bytes; these allocation results do not establish a speed improvement or WPF performance parity.

The [retained scene allocation runner](../../benchmarks/RPF.RetainedScene.Benchmarks) verifies real resource mutation, copying/freezing, worker reads and aligned-seek invalidation. Five fresh-process A/B repeats show reduced temporary graph allocation, including clone/freeze setup from 109,232 to 99,184 managed bytes per iteration, while immutable reads and cached bounds remain at zero. All 94 WindowsBase, 794 presentation and 131 Skia tests pass per runtime across .NET 8–11. Raw results and scope are preserved; no WPF throughput or native-memory comparison is claimed.

The [retained Media3D math sample](../../samples/Media3DMathBenchmarks) checks scalar/array transforms, centered composition, quaternion interpolation and a general projective inverse against independent analytical fixtures. Strict Release compilation and all 25 batches pass on Linux .NET 10, with zero current-thread managed bytes measured inside the operations. The sample preserves raw timings and runtime/module hashes; rendering and WPF performance comparisons remain pending.

The [desktop interaction microbenchmark runner](../../benchmarks/RPF.Interaction.Benchmarks) checks retained input, layout, masked drawing commands and real dispatcher scheduling with virtual time. The [measurement record](../interaction-benchmarks.md) preserves all 72 A/B workload rows, runtime/module identities, comparison scope and allocation ranges. Native allocation, other-thread work, native input and rasterization are outside these measurements.
