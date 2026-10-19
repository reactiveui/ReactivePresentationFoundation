# Selector Composition Parity — 2026-10-19

Status: PASS on all four required routes. The [shared-source sample](../../../samples/SelectorCompositionSample/README.md) was built from the same XAML and C# for native Windows WPF, Windows Portable RPF, WSL2 X11/XWayland and WSL2 native Wayland. Each route produced the exact deterministic receipt below, with both composed workspaces passing and `isolated=True`.

| Route | Deterministic receipt | UI | Physical Home | Popup/container eligibility |
| --- | --- | --- | --- | --- |
| Windows WPF | [PASS](windows-wpf.txt) | [baseline](windows-wpf.png) | [PASS](windows-wpf-physical-key.png) | [PASS](windows-wpf-popup.png) |
| Windows Portable RPF | [PASS](windows-rpf.txt) | [parity](windows-rpf.png) | [PASS](windows-rpf-physical-key.png) | [PASS](windows-rpf-popup.png), [pointer selection](windows-rpf-pointer-selection.png) |
| WSL2 X11/XWayland | [PASS](linux-x11.txt) | [parity](linux-x11.png) | [PASS](linux-x11-physical-key.png) | [PASS](linux-x11-explicit-popup.png) |
| WSL2 native Wayland | [PASS](linux-wayland.txt) | [parity](linux-wayland.png) | [PASS](linux-wayland-physical-key.png) | [PASS](linux-wayland-popup.png) |

The Windows runs used .NET SDK `11.0.100-rc.2.26504.105`. Linux used a self-contained `linux-x64` cross-publish on WSL2 kernel `6.6.87.2-microsoft-standard-WSL2`; this validates the Linux runtime without installing an SDK in the `RPFLocal` distro. X11 was forced with `DISPLAY=:0` and `WAYLAND_DISPLAY` removed. Native Wayland was forced with `WAYLAND_DISPLAY=wayland-0`, `XDG_RUNTIME_DIR=/mnt/wslg/runtime-dir` and `DISPLAY` removed.

The receipt covers reverse item/value/index bindings, control-to-model selection, collection insertion/movement/removal/replacement/reset, repeated data occurrence, routed navigation, explicit-container eligibility, binding-expression retention and two independent composed workspaces. The executable SDK fixture additionally compiles actual generated implicit/explicit `ComboBoxItem.Content`, `IsSynchronizedWithCurrentItem=False`, and executes visual ownership plus preselection checks against current portable assemblies.

## Defects found and resolved

- Portable `ComboBox` now retains explicit `ComboBoxItem` containers, projects selected visual content without reparenting it, preserves duplicate object occurrences, and skips disabled/collapsed containers during navigation.
- The dropdown now composes the existing positioned `Popup` primitive rather than an ad-hoc top-level window. This removed the off-screen black Windows surface and produces the same anchored popup on Windows, X11/XWayland and native Wayland.
- Win32 synthetic/accessibility Home, End and arrow messages now recover both missing scan codes and the extended-key flag. A native-message regression test protects the physical Home path.
- The XAML compiler accepts `ComboBoxItem` content and the canonical nullable `IsSynchronizedWithCurrentItem` Boolean contract.

## Analyzer and test gates

- Strict analyzers (`RunAnalyzers=true`, `TreatWarningsAsErrors=true`) pass for `RPF.PresentationFramework`, `RPF.Xaml.Compiler`, `RPF.Wpf.Skia.Tests`, `RPF.Platform.Rust.Tests`, and both WPF and Portable sample builds across their applicable target frameworks.
- Focused TUnit coverage passes for explicit/implicit ComboBox containers, generated XAML execution, Skia selected-content rendering, pointer input and raw native Home-key routing.
- The focused .NET 10 TUnit coverage run records `ComboBox` at 73.56% line / 58.90% branch, `ComboBoxItems` at 82.50% / 81.03%, and `ComboBoxItem` at 85.71% / 87.50%.
- The sole new analyzer suppression is on `ComboBoxItem.IsHighlighted`: SST1624 conflicts with the canonical WPF public-get/protected-set API contract, so the attribute is scoped to that property and carries the required `canonical WPF contract` justification.

Windows HWND, shell/COM and Windows UI Automation integrations are Windows-specific. Native WPF physical popup/focus behavior is a Windows baseline. Portable selection/input behavior is verified on both Linux routes. Collection-view currency synchronization beyond the explicit opt-out, virtualization, editable text/IME and full accessibility remain unverified by this slice.

