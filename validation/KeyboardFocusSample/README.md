# Keyboard navigation source-SDK validation

`SourceSdk` links the keyboard navigation workspace from `samples/OperationsDashboard/KeyboardFocus`. The Windows WPF backend compiles those files against Microsoft WPF; the Portable backend replaces package references with the current RPF projects and uses the current repository XAML compiler.

Build the compiler first, then build the wrapper serially:

```powershell
dotnet build src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release -f net10.0 -m:1
dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf -m:1
dotnet build validation/KeyboardFocusSample/SourceSdk/KeyboardFocusSample.SourceSdk.csproj -c Release -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -m:1
```

Pass `--full` or set `RPF_KEYBOARD_NAVIGATION_SCENARIO=full` to run the deterministic lifecycle, tab-order, logical-focus-scope, container-mode and directional-navigation receipt. A successful window reports all five category values as `True`.

For automated runs, additionally set `RPF_KEYBOARD_RECEIPT` to a receipt file path. The harness writes that receipt and exits with code 0 for PASS or 1 for FAIL. Use an external timeout to catch startup or dispatcher hangs; without the full scenario the receipt is never produced.

On 18 November 2026, the relocated workspace's portable source-SDK harness passed all five receipt categories on Fedora 45 under headless Weston 15 with a synthetic seat, on source bases `71ef2177` and `b1614282`. This does not cover physical keyboard input, native Windows execution, or visual comparison.

On the same Fedora session, a fresh local package build and portable dashboard build passed on the `71ef2177` source base. On `b1614282`, the .NET 10 PresentationCore, PresentationFramework and Aero2 packages were rebuilt into an isolated feed alongside the unchanged packages, and the portable dashboard was rebuilt using the source SDK. On both bases, the dashboard's keyboard-navigation probe opened the owned window, checked text contrast and all five receipt categories, and confirmed closure. These are automated checks under the synthetic seat, not a visual comparison with WPF or a physical-input test.

On `b1614282`, the source-SDK harness also passed all five categories on Fedora 45 with Weston 15's X11 backend nested on Xvfb. The dashboard probe passed the same navigation, ownership, contrast and closure checks in that setup. RPF was a Wayland client of Weston; this is not a direct X11 backend or a physical-input test.

For WSL2, pass `-p:DirectoryBuildPropsPath=validation/KeyboardFocusSample/Wsl.Isolated.props` during compiler build, restore and sample build. Use `/tmp/rpf-keyboard-navigation/bin/RPF.Xaml.Compiler/Release/net10.0/RPF.Xaml.Compiler.dll` as `RPFCompilerPath`; the resulting Linux application is under `/tmp/rpf-keyboard-navigation/bin/KeyboardFocusSample.SourceSdk/Release/net10.0/linux-x64`.

The current Linux window host uses Wayland. To run the harness under a private compositor, use `dotnet run tools/RunUnderWeston.cs -- <command>` with the full-scenario and receipt environment variables above. Set `RPF_WESTON_NESTED_X11=1` to run Weston on Xvfb; that tests a Wayland client through an X11-hosted compositor. Direct RPF X11 window hosting and physical input are not covered by these runs.
