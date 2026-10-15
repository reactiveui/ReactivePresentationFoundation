# Decorator sample validation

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

Each run needs fresh output filenames. Sample mode checks both canonical Child routes, logical/visual parent identity and mixed content order, then writes `sample.png` and `sample.json`. Dashboard mode uses the real `DashboardViewModel(8,3)`, checks a nonnull inherited model and actual operator text, edits OperatorName, verifies one owner-thread notification and a nonzero focused pixel difference, and writes `dashboard.png`, frame-before/frame-after PNGs and `dashboard.json`. Layout uses ordinary Measure/Arrange without manual invalidation.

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

The verified target is net10.0; genuine Microsoft Page/BAML compilation used reference pack 10.0.13 and passed with zero warnings/errors. Actual Linux software-Skia checks passed at 720×480 for the sample/native capture and 900×1700 for the dashboard. The real binding edit changed 934 focused pixels, and the native window closed once on owner thread 1 with actual dispatcher shutdown completion. Native Windows execution and Microsoft pixel parity were not tested. Existing catalog rendering limits outside the new Decorator frame are not covered by these checks.
