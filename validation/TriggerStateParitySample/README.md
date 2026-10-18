# Source validation wrapper

This wrapper compiles the sample's shared WPF source directly against the current RPF projects. It is used when the repository contains fixes newer than the latest packaged SDK.

## Windows

```powershell
dotnet build validation/TriggerStateParitySample/SourceSdk/TriggerStateParitySample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -p:RunAnalyzers=true
dotnet build samples/TriggerStateParitySample/TriggerStateParitySample.csproj -c Release -p:RPFBackend=WindowsWpf -p:RunAnalyzers=true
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

Run X11 with `DISPLAY=:0` and `WAYLAND_DISPLAY` unset. Run native Wayland with `WAYLAND_DISPLAY=wayland-0` and `DISPLAY` unset. Set `RPF_TRIGGER_PARITY_SCENARIO=full` to leave the final verified state visible.
