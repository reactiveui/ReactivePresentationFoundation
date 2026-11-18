# Binding validation parity validation

The `SourceSdk` project links the dashboard's binding-validation workspace. It can therefore build the same scenario as Microsoft WPF or Portable RPF without maintaining a second sample implementation.

For automated runs, set `RPF_VALIDATION_RECEIPT_PATH` to a file path and run with `--full`. The harness writes the completed receipt and exits with code 0 for PASS or 1 for FAIL. Use an external timeout to catch startup or dispatcher hangs.

On 18 November 2026, the relocated source harness built on Fedora 45 against RPF and cross-built against WPF with zero warnings and errors. On source base `d9e39859`, the source harness and portable dashboard probe passed the complete validation and transaction receipt under headless Weston 15 with a synthetic seat; the dashboard probe also passed ownership, contrast and closure checks. The dashboard used an isolated .NET 10 feed with current presentation assemblies and unchanged packages from the earlier full feed. Windows runtime, physical input and visual comparison remain unverified for the relocation.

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

# Native Wayland
env -u DISPLAY WAYLAND_DISPLAY=wayland-0 XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir LD_LIBRARY_PATH="$app_dir" \
  dotnet "$app_dir/BindingValidationParitySample.SourceSdk.dll" --full
```

Each run should end in the same `PASS` receipt with `xaml-object=True`, `notify-multiple=True`, `notify-delta=True`, `events=5/5`, and `transaction=(raw=True | cross-field=True | rollback=True | commit=True | callbacks=4/3/1)`. The final transaction model is `18/30`. A shared `ScrollViewer` keeps the complete scenario reachable when WSLg constrains the requested window height.

The WPF default validation adorner overlay is not yet part of this validation claim. The workspace uses `Validation.HasError` style triggers and inline error content. The current Linux window host uses Wayland; a direct RPF X11 window backend is not covered. The adorner is a portable overlay-layer gap, not a Windows-only capability.

The transaction editor declares its `BindingGroup`, group rule, scalar options, and named member Bindings entirely in shared XAML. It validates the framework's bounded `BindingGroup` implementation over ordinary single `Binding` expressions: inherited and named membership, raw and converted proposal lookup, pre-write validation barriers, grouped source publication, group/owner validation errors, and `IEditableObject` begin/cancel/commit behavior. MultiBinding expressions inside `BindingGroup` transactions, aggregate source writing, `PriorityBinding`, automatic DataGrid row transactions, `FrameworkContentElement` ownership, and complete proposed-value transfer between replacement editing containers remain portable framework gaps. They are not Windows-only capabilities.

The run matrix compiles and executes direct canonical Binding object elements, a keyed Binding resource containing an ordered `<Binding.ValidationRules>` collection, and `<StackPanel.BindingGroup>` with bounded group scalar options and an ordered `<BindingGroup.ValidationRules>` collection. Both inline and object Binding forms accept `BindingGroupName`; group `Name` values are selection strings rather than namescope registrations. Arbitrary Binding child properties such as `<Binding.Converter>` and Binding options beyond the compiler's supported attribute set remain separate portable compiler gaps.

Native Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell integration, COM/OLE integration, and Windows UI Automation are Windows-only boundaries and are intentionally excluded from the Linux parity claim.
