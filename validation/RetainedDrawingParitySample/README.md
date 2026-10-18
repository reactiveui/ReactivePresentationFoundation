# RetainedDrawingParitySample source validation

This wrapper builds the exact C# and XAML files in `samples/RetainedDrawingParitySample` through repository-local RPF projects. It does not copy or fork the sample source.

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

# WSLg/X11 path
RPF_RETAINED_DRAWING_SCENARIO=full DISPLAY=:0 LD_LIBRARY_PATH="$app_dir" \
  env -u WAYLAND_DISPLAY dotnet "$app_dir/RetainedDrawingParitySample.SourceSdk.dll"

# Native Wayland path
RPF_RETAINED_DRAWING_SCENARIO=full WAYLAND_DISPLAY=wayland-0 LD_LIBRARY_PATH="$app_dir" \
  env -u DISPLAY dotnet "$app_dir/RetainedDrawingParitySample.SourceSdk.dll"
```

All four hosts must report the same retained-drawing and linear-gradient full-scenario `PASS` receipt, including `live-geometry=True`, `geometry-clone-freeze=True`, `gradient-animation-clock=True`, `gradient-dynamic-resource=True`, a green live accent, and `can-freeze=False` for the expression-bearing brush. Exact ellipse bounds, shape-aware fill/stroke/clip hits, live center/radius mutation, visual identity, ancestry, clipping, point-hit winners, shared gradient identity, nested stop state, mapping/spread state, DynamicResource replacement, expression/current-value clone behavior, deep-freeze state, paused/resumed controller publication, repeat/reverse/fill boundaries, clone snapshots, clock handoff, and removal are semantic gates. Focused Skia raster tests supply numeric pixel assertions for primitive geometry, animated render paths, clipping, duplicate stops, and near-black scRGB output; the four live hosts provide side-by-side visual comparison, where font rasterization and edge antialiasing may differ.

The [2026-10-18 DynamicResource Freezable record](../../docs/validation/dynamic-resource-freezable-parity-2026-10-18/README.md) contains the Microsoft WPF oracle, four-host screenshots, hashes, focused coverage, and serial regression totals.

The [2026-10-18 gradient animation-clock record](../../docs/validation/animation-clock-gradient-parity-2026-10-18/README.md) contains the native WPF timing oracle, four-host screenshots, focused coverage, and the serial regression totals for this advanced clock scenario.

The [2026-10-18 primitive geometry record](../../docs/validation/primitive-geometry-parity-2026-10-18/README.md) contains the native WPF oracle, matching Portable RPF screenshots, focused coverage, and serial regression totals for `EllipseGeometry`, `DrawGeometry`, live mutation, curved clips, bounds, hits, and raster output.

Portable RPF gaps such as path/line geometry, drawing transforms, group opacity, radial/image/visual brushes, drawing groups, container visuals, and advanced mutable pens remain normal compatibility work. Only OS integrations such as `D3DImage`, HWND/`VisualTarget`, Direct3D device sharing, Windows shell, COM/OLE, and Windows automation are classified as Windows-only.
