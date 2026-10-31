# RPF migration sample

A minimal WPF-style application: `MainWindow.xaml` with code-behind, `App.xaml` merging `Themes/Migration.xaml` (brushes and styles), and a Click handler that updates a bound property through `INotifyPropertyChanged`.

The intent is that this XAML and C# run unchanged on native Microsoft WPF and on the portable RPF runtime, so that migrating a WPF project only changes its project SDK. This sample is the check for that intent. Its Windows and Fedora results are recorded under [Verification](#verification).

## Csproj diff from plain WPF

`RPF.MigrationSample.csproj.before` is the plain WPF project. `RPF.MigrationSample.csproj` differs only by the SDK:

```diff
-<Project Sdk="Microsoft.NET.Sdk">
+<Project Sdk="RPF.Sdk">
   <PropertyGroup>
     <OutputType>WinExe</OutputType>
     <TargetFramework>net10.0-windows</TargetFramework>
     <UseWPF>true</UseWPF>
   </PropertyGroup>
 </Project>
```

`tests/RPF.Sdk.Tests/SampleMigrationTests.cs` (`BackendSelectableSamplesChangeOnlyProjectSdk`) enforces this pairing for every `*.csproj.before` under `samples/`.

`samples/WpfSdkSwitch` already carries the same csproj migration and is listed in `samples/RPF.Samples.slnx`. This sample repeats that csproj change on a project with a resource dictionary, and it is not yet in the samples solution or in `tools/Build.cs`.

## RPF properties

- Csproj: none. The project sets `OutputType`, `TargetFramework` and `UseWPF`, exactly as the WPF baseline does, so no RPF property is required.
- Command line: `-p:RPFBackend=Portable` selects the portable RPF runtime explicitly. The SDK chooses the backend as follows, and the selection rules are in [src/RPF.Sdk/README.md](../../src/RPF.Sdk/README.md):
  - Windows, `net10.0-windows` target: native Microsoft WPF (`WindowsWpf`) by default.
  - Linux and macOS: the portable runtime by default, so `-p:RPFBackend=Portable` changes nothing there.

## How the sample consumes RPF.Sdk

`RPF.Sdk` is not yet published to nuget.org. The sample resolves it from the local feed:

1. From the repository root, `dotnet run tools/Build.cs -- pack` publishes the XAML compiler to `artifacts/compiler`, packs `RPF.Sdk` and the first-party packages into `artifacts/packages`, and writes `samples/global.json`. That file pins `msbuild-sdks` `RPF.Sdk` to the packed version.
2. [samples/NuGet.Config](../NuGet.Config) adds `../artifacts/packages` as the `RPFLocal` source and keeps nuget.org for dependencies.
3. `Sdk="RPF.Sdk"` in the csproj resolves through that `msbuild-sdks` entry, so the csproj carries no version.

The SDK source is in [src/RPF.Sdk](../../src/RPF.Sdk). `tests/RPF.Sdk.Tests` contains the migration-diff rule above.

## Build and run

Run `dotnet run tools/Build.cs -- pack` once first. Then, from the repository root:

```text
dotnet run --project samples/RPF.MigrationSample -c Release
dotnet run --project samples/RPF.MigrationSample -c Release -p:RPFBackend=Portable
```

On Windows the first form runs on native WPF. The second form selects the portable runtime by SDK rule; that run is not yet recorded under [Verification](#verification). On Fedora both forms select the portable runtime, because it is the default there. For a headless run on Linux, use `dotnet run tools/RunUnderWeston.cs -- dotnet run --project samples/RPF.MigrationSample -c Release`. The window runs until it is closed.

## Verification

Windows, native WPF backend (`RPFEffectiveBackend` = `WindowsWpf`), `net10.0-windows`:

- `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release`: Build succeeded, 0 Warning(s), 0 Error(s).
- Launched `samples/RPF.MigrationSample/bin/Release/net10.0-windows/RPF.MigrationSample.exe`: the window title is `RPF migration sample` and the process stayed running until it was closed.
- UI Automation invoked the `Press me` button once; the bound text then read `Presses: 1`. This checks the click handler and the `INotifyPropertyChanged` binding. No screenshot was taken.
- `dotnet build tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release` (`net10.0` and `net11.0`): Build succeeded, 0 Warning(s), 0 Error(s).
- `dotnet tests/RPF.Sdk.Tests/bin/Release/<tfm>/RPF.Sdk.Tests.dll --treenode-filter '/*/*/SampleMigrationTests/*' --maximum-parallel-tests 1 --progress off`: `net10.0` total 2, failed 0, succeeded 2; `net11.0` total 2, failed 0, succeeded 2. These tests include `BackendSelectableSamplesChangeOnlyProjectSdk`, which covers this sample's csproj pair.

Packaging for these runs: the full `tools/Build.cs pack` was too slow on the shared host and was stopped after `RPF.Core`. The Windows run used a targeted pack instead: `RPF.Sdk`, and `RPF.Reactive` for `net10.0-windows` only, into `artifacts/packages`, plus `samples/global.json` with the `msbuild-sdks` pin that `tools/Build.cs` would have written. Run the full `pack` before the portable runs below.

Not yet run:

- Windows portable run (`-p:RPFBackend=Portable`). It needs the full pack.
- Fedora (WSL) build and run. The coordinator runs this.
- A visual check of the window. The UI Automation check above reads text only.
