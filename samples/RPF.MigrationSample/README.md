# RPF migration sample

A minimal WPF-style application: `MainWindow.xaml` with code-behind, `App.xaml` merging `Themes/Migration.xaml` (brushes and styles), and a Click handler that updates a bound property through `INotifyPropertyChanged`.

The intent is that this XAML and C# run unchanged on native Microsoft WPF and on the portable RPF runtime, so that migrating a WPF project changes only its project SDK. This sample is one check of that intent, run on Windows and Fedora; it is not evidence of full WPF parity. Results are under [Verification](#verification).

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

`tests/RPF.Sdk.Tests/SampleMigrationTests.cs` (`BackendSelectableSamplesChangeOnlyProjectSdk`) checks this pairing for every `*.csproj.before` under `samples/`.

`samples/WpfSdkSwitch` already holds the same csproj migration: its `WpfSdkSwitch.csproj` has the same content as this sample's csproj apart from a trailing blank line, and it is listed in `samples/RPF.Samples.slnx`. This sample repeats that change on a project with a resource dictionary. It is not yet in `samples/RPF.Samples.slnx` or `tools/Build.cs`.

## RPF properties

- Csproj: none. The project sets `OutputType`, `TargetFramework` and `UseWPF`, exactly as the WPF baseline does, so no RPF property is required.
- Command line: `-p:RPFBackend=Portable` selects the portable runtime explicitly. The effective backend is set in [`src/RPF.Sdk/Sdk/Sdk.targets`](../../src/RPF.Sdk/Sdk/Sdk.targets) (lines 6 to 9):
  - An explicit `RPFBackend` value is used as given, except in the design-time case in the last rule.
  - Otherwise, a `net*-windows` target selects `WindowsWpf` (native Microsoft WPF) when its `RuntimeIdentifier` is `win-*` on any host, or when it has no `RuntimeIdentifier` and the host is Windows.
  - Otherwise the effective backend is `Portable`. On Linux and macOS hosts with no `win-*` identifier, this is the default, so `-p:RPFBackend=Portable` changes nothing there.
  - Design-time builds (`DesignTimeBuild=true`, as in IDE project load) evaluate to `WindowsWpf` on a Windows host (line 7) even with `-p:RPFBackend=Portable`, when the project sets `UseWPF=true` and has a `net*-windows` target. This sample meets all of these conditions, so editor support for it follows the native WPF references on Windows.

The SDK README ([src/RPF.Sdk/README.md](../../src/RPF.Sdk/README.md)) gives a shorter summary. It does not state the `win-*` or design-time rules above.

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

- Windows: the first form builds and runs on native WPF. The second form selects the portable runtime for command-line builds. Design-time builds still evaluate to `WindowsWpf`, as described above.
- Fedora and other Linux hosts: the first form already selects the portable runtime, so both forms select the same backend.
- The window runs until it is closed. For a headless Linux run, `dotnet run tools/RunUnderWeston.cs -- <command>` runs a command under a private Weston compositor. The bounded headless check is described under [Verification](#verification).

## Verification

Verified at origin/main commit `963f80e45`. The packages came from one `dotnet run tools/Build.cs -- pack` run in a Fedora 45 (WSL) clone at that commit. It exited 0, produced 39 `RPF.*` packages, and wrote `samples/global.json` pinning `RPF.Sdk` to `0.1.0-preview.0.2202`. The Windows runs used that feed, copied into the Windows checkout.

The same pack cannot finish on this Windows host. `RPF.Platform` builds the macOS targets in `Directory.Build.props`, and the macOS workload is not installed here, so the pack stops with NETSDK1147. Run the pack on Linux or on a host with that workload.

### Windows 11

| Command or action | Result |
| --- | --- |
| `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release` | Build succeeded, 0 Warning(s), 0 Error(s). `RPFEffectiveBackend` is `WindowsWpf`, `TargetFramework` is `net10.0-windows`, and the package reference is `RPF.Reactive`. |
| Run `samples/RPF.MigrationSample/bin/Release/net10.0-windows/RPF.MigrationSample.exe` | UI Automation found the window `RPF migration sample` and the button `Press me`, invoked the button, and read the bound text `Presses: 1`. The process kept running. A screenshot showed the same text. |
| `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release -p:RPFBackend=Portable` | Build succeeded, 0 Warning(s), 0 Error(s). The build prints RPF0004. `RPFEffectiveBackend` is `Portable`, and `TargetFramework` is `net10.0`. |
| Run `samples/RPF.MigrationSample/bin/Release/net10.0/RPF.MigrationSample.exe` | The window opened with the same content. UI Automation does not expose the button in the portable window, so a mouse click was sent at window-relative (248, 171). The screenshot then showed `Presses: 1`, and the process kept running. |
| `dotnet msbuild samples/RPF.MigrationSample/RPF.MigrationSample.csproj -p:RPFBackend=Portable -p:DesignTimeBuild=true -p:BuildingProject=false -getProperty:RPFEffectiveBackend` | `WindowsWpf`, confirming the design-time rule. |
| `dotnet build tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release -f net10.0` and `-f net11.0` | Build succeeded, 0 Warning(s), 0 Error(s) for each. |
| `dotnet tests/RPF.Sdk.Tests/bin/Release/<tfm>/RPF.Sdk.Tests.dll --treenode-filter '/*/*/SampleMigrationTests/*' --maximum-parallel-tests 1 --progress off` | `net10.0`: total 2, failed 0, succeeded 2. `net11.0`: total 2, failed 0, succeeded 2. |

### Fedora 45 (WSL), portable default

| Command or action | Result |
| --- | --- |
| `dotnet build samples/RPF.MigrationSample/RPF.MigrationSample.csproj -c Release` | Build succeeded, 0 Warning(s), 0 Error(s). The build prints RPF0004. Output is `bin/Release/net10.0/RPF.MigrationSample.dll`. |
| `dotnet run tools/RunUnderWeston.cs -- sh <check>`, where `<check>` starts that DLL with `dotnet`, waits 20 seconds, checks the process with `kill -0`, then sends SIGTERM | The process was alive after 20 seconds under the private Weston session (`WAYLAND_DISPLAY=rpf-ci-wayland`). It printed nothing and logged no exception. Status 143 comes from the SIGTERM. |
| `dotnet build tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -c Release -f net10.0` and `-f net11.0` | Build succeeded, 0 Warning(s), 0 Error(s) for each. |
| The same scoped test filter as on Windows | `net10.0`: total 2, failed 0, succeeded 2. `net11.0`: total 2, failed 0, succeeded 2. |

Not verified on Fedora: the window content and the button click. `weston-screenshooter` was run against the headless session but produced no image in 17 minutes and was stopped, and no input tool (`ydotool`, `wtype`, `wlrctl`) is installed.

The Windows native and portable screenshots both show the greeting headline clipped at the 480-pixel window width. This is the sample's own layout, not a backend difference.
