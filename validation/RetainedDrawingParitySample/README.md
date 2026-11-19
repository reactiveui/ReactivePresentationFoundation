# RetainedDrawingParitySample source validation

This wrapper builds the C# and XAML files in `samples/OperationsDashboard/OperationsDashboard.App/RetainedDrawing` through repository-local RPF projects. The workspace was moved into the dashboard; the wrapper retains its own test-only application entry point.

From the repository root on Windows:

```powershell
dotnet build validation/RetainedDrawingParitySample/SourceSdk/RetainedDrawingParitySample.SourceSdk.csproj -c Release -p:RPFBackend=WindowsWpf
dotnet validation/RetainedDrawingParitySample/SourceSdk/bin/Release/net10.0-windows/RetainedDrawingParitySample.SourceSdk.dll --full
dotnet build validation/RetainedDrawingParitySample/SourceSdk/RetainedDrawingParitySample.SourceSdk.csproj -c Release -p:RPFBackend=Portable
dotnet validation/RetainedDrawingParitySample/SourceSdk/bin/Release/net10.0/RetainedDrawingParitySample.SourceSdk.dll --full
```

The commands run the Windows native WPF binary before building Portable because the backends share project intermediates. Set distinct output and intermediate paths when retaining both binaries simultaneously.

From WSL2, use isolated intermediates so Linux and Windows never share generated state:

```bash
repo="$(pwd)"
export PATH="/opt/rpf-dotnet:$PATH"
app_dir=/tmp/rpf-retained-drawing/bin/RetainedDrawingParitySample.SourceSdk/Release/net10.0
dotnet build validation/RetainedDrawingParitySample/SourceSdk/RetainedDrawingParitySample.SourceSdk.csproj \
  -c Release -p:RPFBackend=Portable -p:CustomBeforeDirectoryBuildProps="$repo/validation/RetainedDrawingParitySample/Wsl.Isolated.props"

# Native Wayland path
RPF_RETAINED_DRAWING_SCENARIO=full WAYLAND_DISPLAY=wayland-0 LD_LIBRARY_PATH="$app_dir" \
  env -u DISPLAY dotnet "$app_dir/RetainedDrawingParitySample.SourceSdk.dll"
```

The full scenario should report a `PASS` receipt, including `live-geometry=True`, `geometry-clone-freeze=True`, `gradient-animation-clock=True`, `gradient-dynamic-resource=True`, a green live accent, and `can-freeze=False` for the expression-bearing brush. Exact ellipse bounds, shape-aware fill/stroke/clip hits, live center/radius mutation, visual identity, ancestry, clipping, point-hit winners, shared gradient identity, nested stop state, mapping/spread state, DynamicResource replacement, expression/current-value clone behavior, deep-freeze state, paused/resumed controller publication, repeat/reverse/fill boundaries, clone snapshots, clock handoff, and removal are semantic gates. Focused Skia raster tests supply numeric pixel assertions for primitive geometry, animated render paths, clipping, duplicate stops, and near-black scRGB output. The historical records below include four-host visual comparisons; the current Linux backend uses Wayland.

On 19 November 2026, the full Skia `net10.0` test suite passed 1,166 of 1,166 tests with no skips on Fedora 45 under unprivileged headless Weston after installing the referenced font families. This exercises rendering and pixel assertions but is not a fresh comparison with a Windows WPF capture. The historical screenshot filenames in the records below are not retained in this workspace.

The [2026-10-18 DynamicResource Freezable record](../../docs/validation/dynamic-resource-freezable-parity-2026-10-18/README.md) contains the Microsoft WPF oracle, four-host screenshots, hashes, focused coverage, and serial regression totals.

The [2026-10-18 gradient animation-clock record](../../docs/validation/animation-clock-gradient-parity-2026-10-18/README.md) contains the native WPF timing oracle, four-host screenshots, focused coverage, and the serial regression totals for this advanced clock scenario.

The [2026-10-18 primitive geometry record](../../docs/validation/primitive-geometry-parity-2026-10-18/README.md) contains the native WPF oracle, matching Portable RPF screenshots, focused coverage, and serial regression totals for `EllipseGeometry`, `DrawGeometry`, live mutation, curved clips, bounds, hits, and raster output.

Portable RPF gaps such as path/line geometry, drawing transforms, group opacity, radial/image/visual brushes, drawing groups, container visuals, and advanced mutable pens remain normal compatibility work. Only OS integrations such as `D3DImage`, HWND/`VisualTarget`, Direct3D device sharing, Windows shell, COM/OLE, and Windows automation are classified as Windows-only.
