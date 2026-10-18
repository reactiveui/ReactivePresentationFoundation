# Runtime XAML compatibility validation

Validated on 18 October 2026 against source snapshot `7eb65e13`, which contains the signed runtime brush-conversion fix `6aed7f90`. Portable runs consumed the locally packed `0.1.0-preview.0.675` package set. The package was produced with current-source `win-x64` and `linux-x64` native libraries (4/12 native assets) and two current-source Servo adapters; ARM and macOS native assets were not used or claimed by this validation.

## Scenario

`RuntimeXamlSample` uses one shared WPF source tree and the standard presentation namespace. At runtime it parses a `Border`/`StackPanel` graph, including implicit `Panel.Children` content and converter-backed `Brush`, `CornerRadius`, `FontFamily`, `FontWeight`, `Thickness`, enum, numeric and Boolean values. It then serializes a fresh unattached graph, parses the serialized XAML, renders both graphs side by side, compares their important structure and values, and wires a routed `Button.Click` handler in code.

Native Microsoft WPF uses `System.Windows.Markup.XamlReader` and `XamlWriter`. Portable RPF uses `System.Xaml.XamlServices`. No platform-specific application code or XAML is used.

## Results

| Platform | Backend | Window system | Build | Initial round trip | Routed event | Repeated round trip |
| --- | --- | --- | --- | --- | --- | --- |
| Windows | Microsoft WPF | Win32 | PASS, 0 warnings/errors | PASS | PASS, activation count 1 | PASS |
| Windows | Portable RPF | Win32 | PASS, 0 warnings/errors | PASS | PASS, activation count 1 | PASS |
| Linux in WSL2 | Portable RPF | X11 (`DISPLAY=:0`, no `WAYLAND_DISPLAY`) | PASS, 0 warnings/errors | PASS | PASS, activation count 1 | PASS |
| Linux in WSL2 | Portable RPF | Wayland (`WAYLAND_DISPLAY=wayland-0`, no `DISPLAY`) | same Linux build | PASS | PASS, activation count 1 | PASS |

All four rendered graphs preserve five children, vertical orientation, the title text and Arial font, font size 22, description margin, progress value 72, checked state, and routed-button content. The visual arrangement is closely matched across WPF and RPF; expected native theme differences remain in control chrome, fonts, and serialized formatting. In particular, WPF and RPF format `Thickness.ToString()` differently, but both deserialize to the same values.

## Defect found and resolved

The first portable runtime load failed because a XAML string could not be converted to `System.Windows.Media.Brush`. Commit `6aed7f90` adds WPF-compatible `BrushConverter` and `BrushValueSerializer` metadata, preserves non-default or animated brushes in object form, and adds focused TUnit coverage for parse/save/reparse and non-default opacity. Five focused runtime-XAML tests pass. `RPF.PresentationCore` builds for .NET 8, 9, 10, and 11 with no warnings or errors.

The first Linux package attempt then exposed a packaging-provenance issue rather than a framework defect: the partial local package contained only the Windows native RID. Rebuilding `linux-x64` from the same source fingerprint and repacking produced `.675` with both Windows and Linux native libraries. The sample then built and ran from a fresh Linux package cache.

The broader `RPF.Presentation.Tests` run at the brush-fix checkpoint reported 1,946 passed of 1,955, with nine pre-existing/order-sensitive failures involving duplicate dependency-property registrations, weak-reference cleanup, routed-event casting, and resource concurrency. None exercises the new brush converter or value serializer; the focused runtime-XAML tests and all four sample runtime legs pass. These failures are recorded rather than suppressed.

## Platform boundary

No Windows-only feature is used by this sample. COM/OLE, HWND interop, registry integration, Windows shell integration, and other OS-bound facilities remain Windows-only and should be isolated by applications. Runtime resource references, templates, event attributes, deferred dictionaries, and BAML loading are future portable compatibility work, not Windows-only exclusions, and are not claimed by this sample.

## Evidence

The initial, routed-event, and repeated-round-trip states are captured for every runtime leg:

- `windows-wpf-*.png`
- `windows-rpf-*.png`
- `linux-x11-*.png`
- `linux-wayland-*.png`

`SHA256SUMS` records the exact evidence files.
