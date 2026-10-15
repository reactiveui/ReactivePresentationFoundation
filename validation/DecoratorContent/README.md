# Desktop content sample validation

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

Each run needs fresh output filenames. Sample mode checks both canonical Child routes, Decorator logical/visual parent identity and mixed content order. It also checks a custom UserControl's inherited implicit visual/text content and explicit `CustomView.Content`, real logical Parent and logical-child enumeration, actual visual ancestry and positive arranged bounds. A fourth view uses a XAML ControlTemplate/ContentPresenter. Its ordinary `OnContentChanged` override calls base; the window records successful logical ownership, context and resource lookup before requesting Measure. Sample mode requires that stored observation and writes it as `ContentPreparedBeforeMeasure` in `sample.json`, alongside the actual `sample.png` capture.

Dashboard mode uses the real `DashboardViewModel(8,3)`. Before Measure it requires the custom view's Content logical Parent and enumeration, inherited nonnull model, initial bound text and owner resource/brush identity. It then checks the displayed text inside both the Decorator and custom UserControl, edits OperatorName, and verifies one owner-thread notification plus nonzero focused pixel differences in both frames. It writes `dashboard.png`, `dashboard-frame-before.png`/`dashboard-frame-after.png`, `dashboard-usercontrol-before.png`/`dashboard-usercontrol-after.png` and `dashboard.json`. Layout uses ordinary Measure/Arrange without manual invalidation.

`DashboardStatusView` supplies only `CoerceValueCallback` in a parameterless DataContext metadata override. Dashboard mode also requires effective `Inherits=true` and actual model identity in the callback before Measure and after the binding edit. `metadataBefore` and `metadataAfter` record those observations and the callback count; the count and exact callback timing are not compatibility assertions.

The before-Measure template checks use the actual Content property. Current RPF FindName lookup can miss named content that has not entered the visual tree; that namescope behavior remains a separate limitation. These checks make no assertion about Microsoft native callback timing.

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

The verified target is net10.0; genuine Microsoft Page/BAML compilation used reference pack 10.0.13 and passed with zero warnings/errors, including the dashboard metadata override. The updated Portable dashboard and probe builds passed with zero warnings/errors. Their coherent runtime included all six current product families; the unchanged sample and instrumented sample binaries were replayed as regression controls. Actual Linux software-Skia checks passed at 720×720 for the four-view sample/native capture and 900×1700 for the dashboard. The sample recorded `ContentPreparedBeforeMeasure=true`. Both dashboard metadata observations reported effective inheritance and actual model identity. The real binding edit changed 934 focused pixels in each frame, and the native window closed once on owner thread 1 with actual dispatcher shutdown completion. Native Windows execution and Microsoft pixel parity were not tested. Existing catalog rendering limits outside these focused frames are not covered by these checks.
