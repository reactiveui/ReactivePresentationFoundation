# Framework initialization visual fixture

This .NET 10 validation fixture constructs a genuine portable Window through PlatformWpfBootstrap and compiles the [showcase view](../../samples/OperationsDashboard/Initialization/) with the repository compiler. The Operations Dashboard also presents the initialization lifecycle interactively. The fixture checks ordinary C# initialization order, compiled elements, two fresh DataTemplate instances, Loaded state and real native-host close/unload. The [recorded Linux run](../../docs/validation/framework-initialization/README.md) passed and includes the actual five-row window capture. Windows/macOS execution remains unvalidated.

Install the repository-selected .NET SDK, a .NET 10 runtime and Rust stable. Linux native compilation also needs the X11/Wayland development libraries described in the [repository setup](../../README.md). From the repository root, build the host native assets and then the source-project sample:

```sh
dotnet run tools/Build.cs -- native --rid linux-x64
dotnet restore validation/FrameworkInitializationVisualSample/FrameworkInitializationVisualSample.csproj -p:RpfSourceRoot=/absolute/path/to/rpf
dotnet build validation/FrameworkInitializationVisualSample/FrameworkInitializationVisualSample.csproj -c Release --no-restore -p:RpfSourceRoot=/absolute/path/to/rpf -p:TargetFrameworks=net10.0
```

Replace /absolute/path/to/rpf with this repository’s absolute path. The compiler project is built through the real project reference and generates XAML C# under obj; do not check in generated files. For this source-project build, copy artifacts/native/linux-x64/librpf_window.so beside RPF.Platform.dll in validation/FrameworkInitializationVisualSample/bin/Release/net10.0/. The actual native resolver looks beside its owning assembly, then permits normal package runtime-asset resolution. RPFNativeAssetsRoot controls native packaging inputs; setting it alone does not copy a source-project native library into the executable directory. Keep the restored SkiaSharp/HarfBuzz runtime assets with the output bundle. Record deployed managed/native hashes for reproduction.

Start from an available desktop display, supplying a fresh output directory:

```sh
dotnet validation/FrameworkInitializationVisualSample/bin/Release/net10.0/FrameworkInitializationVisualSample.dll /absolute/path/to/fresh-output-directory
```

After a genuine presented frame, ready.json gives the window title and a fresh AckName. Capture and inspect the actual desktop window, then create the empty file named by AckName inside that output directory. The acknowledgment deadline is 30 seconds. The sample writes report.json only after real close, dispatcher unload and application cleanup complete, with exact source/module/native fingerprints. It does not itself verify the screenshot; do not acknowledge a synthetic capture or infer image correctness from PresentedFrames.

The authored fixture and shared view inputs are checked in; generated sample-xaml, bin and obj outputs are excluded. This correctness fixture does not measure rendering throughput or establish full WPF compatibility.
