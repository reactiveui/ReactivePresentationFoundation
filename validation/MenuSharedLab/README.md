# Shared menu lab compilation and SDK Page pipeline

The library fixtures compile the same 14 XAML/C# source files used by the portable menu measurement runner. The Microsoft fixture uses genuine `Microsoft.NET.Sdk` Windows desktop targeting and WPF page generation; the direct portable fixture references the current product projects and invokes the current RPF XAML compiler with an explicit Page manifest. Both link the canonical files directly, without copies or alternate menu implementations, and import the sample's established consumer build policy through `Directory.Build.props`. The benchmark and product/test projects keep their normal full repository analyzer policy. `MainWindow.Menu.cs` is included by the same wildcard already used by the OperationsDashboard interaction lab.

```sh
dotnet build validation/MenuSharedLab/MenuSharedLab.Wpf.csproj -c Release -p:EnableWindowsTargeting=true -m:1 -p:UseSharedCompilation=false --disable-build-servers
```

The additional `SourceSdk/MenuSharedLab.SourceSdk.csproj` imports the actual source `ReactiveUI.RPF.Sdk` props and targets. Its `Page` item links the same canonical `InteractionWindow.xaml`; the SDK evaluates the manifest and generates the actual partial. The `Portable` and `WindowsWpf` backends compile the same shared files. Local project references replace package dependencies for source admission; this does not test a packaged SDK swap. Build the current XAML compiler first, then:

```sh
dotnet build validation/MenuSharedLab/SourceSdk/MenuSharedLab.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:EnableWindowsTargeting=true -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet build validation/MenuSharedLab/SourceSdk/MenuSharedLab.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RPFRuntimeTargetFrameworks=net10.0 -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet build validation/MenuSharedLab/SourceSdk/Probe/MenuSharedLab.SourceSdk.Probe.csproj -c Release -f net10.0 -p:RPFBackend=Portable -p:RPFRuntimeTargetFrameworks=net10.0 -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet validation/MenuSharedLab/SourceSdk/Probe/bin/Release/net10.0/MenuSharedLab.SourceSdk.Probe.dll artifacts/menu-sdk-run1
```

The SDK probe links the measurement runner's exact three C# files and the same managed popup host. It executes the SDK-generated shared window, nested popups, actual application visibility toggle, owner-thread/reentry checks and lifetime checks. Its executable retains all repository analyzers.

Microsoft WPF libraries contain the actual generated Page/BAML but are not executed on Linux. These fixtures do not validate Microsoft WPF output pixels, complete dashboard startup, native payload packaging or an SDK-only application migration. The direct portable consumer and the SDK pipeline are recorded separately.
