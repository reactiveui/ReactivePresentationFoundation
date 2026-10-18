# Keyboard navigation source-SDK validation

`SourceSdk` links the exact C# and XAML files from `samples/KeyboardFocusSample`. The Windows WPF backend compiles those files against Microsoft WPF; the Portable backend replaces package references with the current RPF projects and uses the current repository XAML compiler.

Build the compiler first, then build the wrapper serially:

```powershell
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release -f net10.0 -m:1
dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -m:1
dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -m:1
```

Pass `--full` or set `RPF_KEYBOARD_NAVIGATION_SCENARIO=full` to run the deterministic lifecycle, tab-order, logical-focus-scope, container-mode and directional-navigation receipt. A successful window reports all five category values as `True`.

For WSL2, pass `-p:DirectoryBuildPropsPath=validation/KeyboardFocusSample/Wsl.Isolated.props` during compiler build, restore and sample build. Use `/tmp/rpf-keyboard-navigation/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll` as `RPFCompilerPath`; the resulting Linux application is under `/tmp/rpf-keyboard-navigation/bin/KeyboardFocusSample.SourceSdk/Release/net10.0/linux-x64`.

Validate both Linux windowing paths from that one build: force X11/XWayland with `DISPLAY=:0`, `WAYLAND_DISPLAY=` and `RPF_BACKEND=x11`; force native Wayland with `DISPLAY=`, `WAYLAND_DISPLAY=wayland-0` and the WSLg `XDG_RUNTIME_DIR`.
