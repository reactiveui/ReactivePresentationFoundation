# Desktop content sample validation

The probe uses the current managed platform host. The older results below are historical and do not verify later changes.

After the fixture moved into validation, its source wrapper built on Fedora 45 with Portable RPF and Microsoft WPF .NET 10 references on 2026-11-18. This verifies compilation and restore, not execution or visual parity.

On 2026-11-18 a fresh Fedora 45 .NET 10 probe build succeeded. Under headless Weston with the matching Skia and HarfBuzz libraries, `sample` showed the actual fixture window, settled layout, verified its content and produced a 720×720 software capture; replacing its theme accent changed 1,436 pixels and left the independent dictionary unchanged. `dashboard` failed its existing pre-layout forward `ElementName` check: the source text was populated but the target was empty. `namescopes` failed a new stability check because two consecutive initial captures differed by 2,574 pixels; after using the second capture as baseline, swapping and restoring the registration restored its text and pixels exactly. The native observer saw a visible loaded window, captured it, and observed close and unload on the owner thread, but failed its existing requirement that `HasShutdownFinished` be true inside the `ShutdownFinished` callback. The current dispatcher sets that property after invoking the event; native WPF behavior for these observations has not been checked. These are bounded observations, not visual parity results.

The later content-owner binding fix on 2026-11-18 made `dashboard` pass under the same Fedora/Weston setup: the pre-layout name check succeeded, the model edit changed 934 pixels in each focused frame, and the theme update changed 1,792 pixels. Six dashboard content tests, nine ElementName binding tests and three popup ElementName tests also passed. The change follows the logical content-owner lookup described in the [WPF name-reference implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Data/ObjectRef.cs); it has not been run against native WPF on Windows. At that point, the initial pixel stability and native shutdown-event observations remained unresolved.

The subsequent first-frame snapping fix on 2026-11-18 made `sample`, `dashboard` and `namescopes` pass under the same Fedora/Weston setup. Consecutive initial name-scope captures were identical, swapping the source changed 711 pixels, and restoring it reproduced the baseline exactly. Four focused first-frame/cache tests and nine existing guideline/cache tests passed. This is software-rendering evidence, not a comparison with Windows WPF; the native shutdown-event observation above remains unresolved.

The current Linux bootstrap requires a Wayland compositor, including for the software capture modes. In a headless environment, wrap each probe command below with `dotnet run tools/RunUnderWeston.cs --`; use fresh output directories and the matching native library paths. Native mode currently fails as described above.

The wrappers compile the same application C#/App/Page and dashboard control sources with the actual repository SDK. Portable is the explicit default before SDK props; `RPFBackend=WindowsWpf` preserves genuine Microsoft WPF compilation. Build the repository compiler first, then the consumers:

```sh
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet build validation/DecoratorContent/DashboardSdk/DecoratorDashboard.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
dotnet build validation/DecoratorContent/Probe/DecoratorContent.Probe.csproj -c Release -p:RPFBackend=Portable -p:CopyLocalRuntimeTargetAssets=false
```

Use the .NET SDK selected by the repository and restore its targeting packs. Native rendering needs matching SkiaSharp/HarfBuzzSharp Linux libraries. Native-window mode additionally needs the current first-party native libraries and a working desktop `DISPLAY`. For external Linux assets, set `SKIA_NATIVE_DIR` and `HARFBUZZ_NATIVE_DIR` to the appropriate restored package `runtimes/linux-x64/native` directories:

```sh
export LD_LIBRARY_PATH="$PWD/artifacts/native/linux-x64:$SKIA_NATIVE_DIR:$HARFBUZZ_NATIVE_DIR${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
dotnet validation/DecoratorContent/Probe/bin/Release/net10.0/DecoratorContent.Probe.dll sample "$PWD/artifacts/decorator-sample-run"
dotnet validation/DecoratorContent/Probe/bin/Release/net10.0/DecoratorContent.Probe.dll dashboard "$PWD/artifacts/decorator-dashboard-run"
```

Each run needs fresh output filenames. Sample mode checks both canonical Child routes, Decorator logical/visual parent identity and mixed content order. It also checks a custom UserControl's inherited implicit visual/text content and explicit `CustomView.Content`, real logical Parent and logical-child enumeration, actual visual ancestry and positive arranged bounds. A fourth view uses a XAML ControlTemplate/ContentPresenter. Its ordinary `OnContentChanged` override calls base; the window records successful logical ownership, context, resource lookup and actual `FindName` lookup before requesting Measure. Root and descendant registration aliases must retain their original object identities after temporary `Name` changes, restored in `finally`. Sample mode requires the stored observations and writes `ContentPreparedBeforeMeasure` and `NamesPreparedBeforeMeasure` in `sample.json`, alongside the actual `sample.png` capture.

Dashboard mode uses the real `DashboardViewModel(8,3)`. Before Measure it requires the custom view's Content logical Parent and enumeration, inherited nonnull model, initial bound text and owner resource/brush identity. It then checks the displayed text inside both the Decorator and custom UserControl, edits OperatorName, and verifies one owner-thread notification plus nonzero focused pixel differences in both frames. It writes `dashboard.png`, `dashboard-frame-before.png`/`dashboard-frame-after.png`, `dashboard-usercontrol-before.png`/`dashboard-usercontrol-after.png` and `dashboard.json`. Layout uses ordinary Measure/Arrange without manual invalidation.

The dashboard content check also verifies the catalog's mixed text and visual panel retains all three entries and their displayed order. The focused `RPF.Dashboard.Content.Tests` TUnit project checks both append routes and the compiled dashboard markup against the current source SDK.

On 2026-11-18 the dashboard wrapper built against Portable RPF and Microsoft WPF .NET 10 references on Fedora 45, and four focused TUnit cases passed there. The cases cover implicit and explicit custom decorator markup and the child's logical and visual parent, plus implicit visual, explicit visual and text user-control content, its logical ownership, context, resources and content-change hook. This did not execute WPF on Windows or compare rendered output.

The custom view has a real ContentPresenter template, leaving its logical Content without a visual parent during the before-Measure name checks. An earlier visible Decorator text binds through `ElementName` to the later named text inside that Content; the source retains its direct inherited-model binding. The probe verifies root/descendant registration identities and original aliases after temporary `Name` changes, then records `namesBefore=true`. Both bound texts must follow the actual model edit.

`DashboardStatusView` supplies only `CoerceValueCallback` in a parameterless DataContext metadata override. Dashboard mode also requires effective `Inherits=true` and actual model identity in the callback before Measure and after the binding edit. `metadataBefore` and `metadataAfter` record those observations and the callback count; the count and exact callback timing are not compatibility assertions.

The sample and dashboard share one physical `ShiftThemeDictionary.xaml` and code-behind, compiled into each consumer assembly. Its real ResourceDictionary subclass calls generated `InitializeComponent`; each consumer explicitly constructs and merges its own instance. Before Measure, verification requires the existing frame's `DynamicResource` brushes to be the exact keyed objects. The probe calls the real instance's `SetAccent` method, checks replacement-brush identity and focused pixel change, requires an independently constructed dictionary to remain unchanged, and restores the palette in `finally`. Its canonical `OnGettingValue` override calls base and counts requests. The probe checks `consumerRequests` during the update before its own direct resource lookup, proving dispatch from actual brush consumers without asserting an exact callback count. It writes `sample-theme-before.png`/`sample-theme-after.png` and `dashboard-theme-before.png`/`dashboard-theme-after.png`, plus `themeObservation` and the instance's own `themeUpdates` count. No dictionary `Source` URI is used.

The before-Measure template checks use public `FindName` for registered Page names, with independent actual Content and child identity checks. They cover these compiled Page sources rather than general runtime-XAML or cross-template namescope behavior, and make no assertion about Microsoft native callback timing.

Native validation is opt-in instrumentation rather than the normal consumer binary:

```sh
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RPFDecoratorNativeProbe=true -p:CopyLocalRuntimeTargetAssets=false
dotnet validation/DecoratorContent/Probe/bin/Release/net10.0/DecoratorContent.Probe.dll native "$PWD/artifacts/decorator-native-run" "$PWD/validation/DecoratorContent/SourceSdk/bin/native/Release/net10.0/DecoratorContent.SourceSdk.dll"
```

This variant automatically uses separate `obj/native` and `bin/native` paths. It retains the shared App/Page and generated SDK entry point, adding only validation observer sources. Its BCL-only initializer rejects the default load context before entering typed UI code. The actual application context installs an owner dispatcher timer, captures one visible loaded Rust-hosted window, requests Close and Shutdown, then checks unloaded/closed state in the real ShutdownFinished callback. Receipts include actual actor paths/hashes/context identities and owner/tick/close/final thread IDs. The readiness deadline is 14 seconds; the owning process supervisor enforces 15 seconds plus a bounded one-second kill/reaping wait. It retains raw stdout/stderr, writes `native.png`, `native.json` and `native-supervisor.json`, and fails on timeout or failed observations.

For genuine Microsoft WPF compilation, isolate outputs from Portable builds:

```sh
dotnet build validation/DecoratorContent/SourceSdk/DecoratorContent.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:ArtifactsPath="$PWD/artifacts/decorator-wpf-sample" -p:UseArtifactsOutput=true
dotnet build validation/DecoratorContent/DashboardSdk/DecoratorDashboard.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:ArtifactsPath="$PWD/artifacts/decorator-wpf-dashboard" -p:UseArtifactsOutput=true
```

The verified target is net10.0; genuine Microsoft Page/BAML compilation used reference pack 10.0.13 and passed with zero warnings/errors for both shared sample and dashboard, including the classed dictionary. Fresh Portable sample, dashboard, probe and instrumented sample builds also passed with zero warnings/errors against the guarded CLI and coherent six-family product runtime. Actual Linux software-Skia checks passed at 720×720 for the four-view sample/native capture and 900×1700 for the dashboard. Before-Measure content/name/theme checks and both dashboard metadata observations passed. Accent replacement changed 1,436 sample pixels and 1,792 dashboard pixels while independent dictionaries remained unchanged. After palette restoration, all seven original captures retained identical bytes. The real binding edit changed 934 focused pixels in each frame, and the native window closed once on owner thread 1 with actual dispatcher shutdown completion. Native Windows execution and Microsoft pixel parity were not tested. Existing catalog rendering limits outside these focused frames are not covered by these checks.

The subsequent [resource-hook integration](../../docs/validation/resource-value-hooks/README.md#root-integration) rebuilt the shared sample/dashboard and probe, compiled both consumers against genuine Microsoft WPF references, and repeated software-Skia validation on the actual integrated hook runtime. Sample and dashboard observed eight and 12 consumer requests respectively, preserving the prior accent-pixel differences and all four theme image bytes. This follow-up did not repeat the native-window lifecycle run.

The [namescope integration](../../docs/validation/name-scopes/README.md#root-integration) adds a `namescopes` observation mode. Run the staged `DecoratorContent.Probe.dll` with `namescopes /new/output/directory`, using the same coherent product/native-asset staging as the other modes. It checks two actual dashboard catalogs, live registration swaps, focused pixels and exact restoration, generated aliases, stable ownership and wrong-thread rejection. Its source is C#; the recorded genuine WPF build compiles the same updated dashboard sources.
