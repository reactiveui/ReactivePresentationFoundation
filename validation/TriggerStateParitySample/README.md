# Source validation wrapper

This wrapper compiles the dashboard's trigger-state workspace directly against the current RPF projects or native WPF. It is used when the repository contains fixes newer than the latest packaged SDK.

On 18 November 2026, the relocated workspace built against the current RPF sources on Fedora 45 and cross-built against WPF, both with zero warnings and errors. The portable dashboard probe passed on headless Weston 15 with a synthetic seat: ownership, contrast, repeated full scenarios, template resource transitions and closure all passed. The package feed used freshly rebuilt .NET 10 presentation packages on source base `35416dad` alongside unchanged packages from the earlier full feed. Windows runtime, physical input and a visual comparison with WPF remain unverified for this relocation.

## Windows

```powershell
dotnet build validation/TriggerStateParitySample/SourceSdk/TriggerStateParitySample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -p:RunAnalyzers=true
dotnet build validation/TriggerStateParitySample/SourceSdk/TriggerStateParitySample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -p:RunAnalyzers=true
```

## WSL2 Linux

Use one MSBuild node and an absolute `DirectoryBuildPropsPath` so early imports resolve correctly while all Linux outputs remain under `/tmp`.

```bash
export DOTNET_ROOT=/tmp/rpf-dotnet
export PATH=/tmp/rpf-dotnet:/usr/local/bin:/usr/bin:/bin
export DOTNET_CLI_USE_MSBUILD_SERVER=0
repo_root=/mnt/d/Projects/Github/chrispulman/ReactivePresentationFoundation
props_path="$repo_root/validation/TriggerStateParitySample/Wsl.Isolated.props"

/tmp/rpf-dotnet/dotnet build "$repo_root/src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj" \
  -c Release -m:1 -p:BuildInParallel=false -p:UseSharedCompilation=false -p:RunAnalyzers=true \
  -p:DirectoryBuildPropsPath="$props_path"

/tmp/rpf-dotnet/dotnet restore "$repo_root/validation/TriggerStateParitySample/SourceSdk/TriggerStateParitySample.SourceSdk.csproj" \
  -r linux-x64 -p:RPFBackend=Portable -p:DirectoryBuildPropsPath="$props_path"

/tmp/rpf-dotnet/dotnet build "$repo_root/validation/TriggerStateParitySample/SourceSdk/TriggerStateParitySample.SourceSdk.csproj" \
  -c Release --no-restore -m:1 -p:BuildInParallel=false -p:UseSharedCompilation=false \
  -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 -p:RunAnalyzers=true \
  -p:RPFCompilerPath=/tmp/rpf-trigger-state/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll \
  -p:DirectoryBuildPropsPath="$props_path"
```

The current Linux window host uses Wayland. Set `RPF_TRIGGER_PARITY_SCENARIO=full` to leave the final verified state visible.
