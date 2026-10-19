# Binding validation parity validation

The `SourceSdk` project links the exact source files from `samples/BindingValidationParitySample`. It can therefore build the same application as Microsoft WPF or Portable RPF without maintaining a second sample implementation.

Build and run serially to keep memory use bounded:

```powershell
dotnet build ../../src/RPF.Xaml.Compiler/RPF.Xaml.Compiler.csproj -c Release -f net10.0 -m:1
dotnet build SourceSdk/BindingValidationParitySample.SourceSdk.csproj -c Release -f net10.0-windows -p:RPFBackend=WindowsWpf -m:1
dotnet SourceSdk/bin/Release/net10.0-windows/BindingValidationParitySample.SourceSdk.dll --full
dotnet build SourceSdk/BindingValidationParitySample.SourceSdk.csproj -c Release -f net10.0-windows -p:RPFBackend=Portable -p:RuntimeIdentifier=win-x64 -m:1
dotnet SourceSdk/bin/Release/net10.0/win-x64/BindingValidationParitySample.SourceSdk.dll --full
```

From the repository root under WSL2, use the Portable backend and `linux-x64`. The supplied props isolate all Linux intermediates and products from the Windows build:

```bash
repo="$(pwd)"
export PATH="/opt/rpf-dotnet:$PATH"
app_dir=/tmp/rpf-binding-validation/bin/BindingValidationParitySample.SourceSdk/Release/net10.0/linux-x64

MinVerVersionOverride=0.1.0-preview.0 dotnet build \
  validation/BindingValidationParitySample/SourceSdk/BindingValidationParitySample.SourceSdk.csproj \
  -c Release -f net10.0-windows -p:RPFBackend=Portable -p:RuntimeIdentifier=linux-x64 \
  -p:RPFRepositoryRoot="$repo/" \
  -p:CustomBeforeDirectoryBuildProps="$repo/validation/BindingValidationParitySample/Wsl.Isolated.props" \
  --maxcpucount:1

# X11
env -u WAYLAND_DISPLAY DISPLAY=:0 LD_LIBRARY_PATH="$app_dir" \
  dotnet "$app_dir/BindingValidationParitySample.SourceSdk.dll" --full

# Native Wayland
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir LD_LIBRARY_PATH="$app_dir" \
  dotnet "$app_dir/BindingValidationParitySample.SourceSdk.dll" --full
```

Each run should end in the same `PASS` receipt with `xaml-object=True`, `notify-multiple=True`, `notify-delta=True`, `events=5/5`, and `transaction=(raw=True | cross-field=True | rollback=True | commit=True | callbacks=4/3/1)`. The final transaction model is `18/30`. A shared `ScrollViewer` keeps the complete scenario reachable when WSLg constrains the requested window height.

The WPF default validation adorner overlay is not yet part of this validation claim. The shared sample uses `Validation.HasError` style triggers and inline error content so feedback remains near-identical on Windows WPF, Windows RPF, X11, and Wayland. This is a portable overlay-layer gap, not a Windows-only capability.

The transaction editor declares its `BindingGroup`, group rule, scalar options, and named member Bindings entirely in shared XAML. It validates the framework's bounded `BindingGroup` implementation over ordinary single `Binding` expressions: inherited and named membership, raw and converted proposal lookup, pre-write validation barriers, grouped source publication, group/owner validation errors, and `IEditableObject` begin/cancel/commit behavior. MultiBinding expressions inside `BindingGroup` transactions, aggregate source writing, `PriorityBinding`, automatic DataGrid row transactions, `FrameworkContentElement` ownership, and complete proposed-value transfer between replacement editing containers remain portable framework gaps. They are not Windows-only capabilities.

The run matrix compiles and executes direct canonical Binding object elements, a keyed Binding resource containing an ordered `<Binding.ValidationRules>` collection, and `<StackPanel.BindingGroup>` with bounded group scalar options and an ordered `<BindingGroup.ValidationRules>` collection. Both inline and object Binding forms accept `BindingGroupName`; group `Name` values are selection strings rather than namescope registrations. Arbitrary Binding child properties such as `<Binding.Converter>` and Binding options beyond the compiler's supported attribute set remain separate portable compiler gaps.

Native Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell integration, COM/OLE integration, and Windows UI Automation are Windows-only boundaries and are intentionally excluded from the Linux parity claim.
