# Reusable UserControl composition validation

Validated on 18 October 2026 against source containing the GitHub-signed compiler fix `c3f16092`. Portable runtime assemblies came from the sample tree's pinned `0.1.0-preview.0.675` package set, while Portable builds explicitly used the compiler from `c3f16092` through `RPFCompilerPath`.

## Scenario

`CompatibilityApp` consumes a separately compiled `CompatibilityControls` library from one shared XAML and C# source tree. It composes repeated and distinct `UserControl` variants with public dependency properties, a brush-valued custom property, `BindsTwoWayByDefault`, an inner `ElementName` binding, isolated local resources and namescopes, a custom bubbling routed event, and live control reparenting with `Loaded`/`Unloaded` observations. The initial load raises one action request so its PASS state has already verified the routed sender and original source. The existing template, resource, binding, `DockPanel`, `Canvas`, and `UniformGrid` probes remain present.

The projects intentionally retain ordinary WPF declarations (`net10.0-windows` and `UseWPF=true`). Selecting `RPFBackend=Portable` makes `RPF.Sdk` normalize the effective target to `net10.0` and replace WPF references with the portable RPF stack; this is the configuration built on both Windows and Linux.

The green runtime receipt verifies the public property values, two-way editor value, local resource identity, nested namescope isolation, routed sender/original source, current logical parent, and lifecycle counts.

## Results

| Platform | Backend | Window system | Build | Initial composition | Exercised state |
| --- | --- | --- | --- | --- | --- |
| Windows | Microsoft WPF | Win32 | PASS, 0 warnings/errors | PASS | PASS |
| Windows | Portable RPF | Win32 | PASS, 0 warnings/errors | PASS | PASS |
| Linux in WSL2 | Portable RPF | X11 (`DISPLAY=:0`, no `WAYLAND_DISPLAY`) | PASS, 0 warnings/errors | PASS | PASS |
| Linux in WSL2 | Portable RPF | Wayland (`WAYLAND_DISPLAY=wayland-0`, no `DISPLAY`) | same Linux build | PASS | PASS |

The exercised state updates the host model, writes through the inner `TextBox`, observes a second bubbling action request, and reparents the action control. Every backend reports `43` and `9` for the two metric values, `Inner edit 1`, routed count `2`, lifecycle counts `2/1`, the right host slot, isolated namescopes, and `PASS`.

## Defects found and resolved

Portable compilation initially rejected scalar attributes on application-defined CLR controls. Commit `c3f16092` converts these values through their inferred property types and generates the conversion helper only when required. An executable TUnit fixture compiles and runs string, integer, and brush assignments on .NET 10 and .NET 11.

The first Portable run also allowed a parent page lookup to enter a nested `UserControl` namescope. The same commit gives every generated dependency-object page root an explicit scope, including `FrameworkContentElement` roots. A generated `FlowDocument` fixture verifies content-root registration, while the sample verifies that `MetricValue`, `EditorBox`, and `ActionButton` remain private to their controls.

## Platform boundary

No Windows-only feature is required by this sample. COM/OLE, HWND hosting, registry access, Windows shell integration, and other operating-system facilities remain Windows-only and should be isolated in application-specific adapters. Native theme chrome and font rasterization may differ slightly; the layout, content, state transitions, and tested contracts closely match.

## Evidence

Initial and fully exercised states are captured for every runtime leg:

- `windows-wpf-*.png`
- `windows-rpf-*.png`
- `linux-x11-*.png`
- `linux-wayland-*.png`

`SHA256SUMS` records the exact evidence files.
