# Advanced trigger-state parity

This evidence records one shared WPF source tree running as native Microsoft WPF and Portable RPF on Windows, then as pure Portable RPF through both supported WSL2 display selections.

## Scenario

The initial receipt verifies the inherited `BasedOn` style, the always-active two-property `MultiTrigger`, three nested TwoWay binding expressions, the current binding root, and a named `ControlTemplate` child in its enabled state.

The full receipt then runs eight deterministic states. It proves an online-only `DataTrigger`, two- and three-condition `MultiDataTrigger` precedence, local `Background` precedence and restoration after `ClearValue`, complete `DataContext` replacement, retirement of the old observable graph, a target-to-source nested binding write, and the disabled template trigger's named-target background and opacity.

| Host | Rendering path | Initial | Full scenario | Evidence |
| --- | --- | --- | --- | --- |
| Windows | Microsoft WPF | PASS | PASS | [initial](windows-wpf-initial.png), [full](windows-wpf-full.png) |
| Windows | Portable RPF | PASS | PASS | [initial](windows-rpf-initial.png), [full](windows-rpf-full.png) |
| WSL2 Linux | Portable RPF, X11 forced | PASS | PASS | [initial](linux-x11-initial.png), [full](linux-x11-full.png) |
| WSL2 Linux | Portable RPF, native Wayland forced | PASS | PASS | [initial](linux-wayland-initial.png), [full](linux-wayland-full.png) |

Every final receipt reports `PASS`, `stage=6`, `state=replaced-acknowledged`, `style=True`, `bindings=True`, and `template=True`. It also shows the same acknowledged amber card, orange border, current binding root, checked source values, named template part, disabled state, `0.35` opacity, and gray template background. Template validation is tracked independently so toggling the template preserves the active telemetry and local-value state.

## Visual interpretation

The WPF and Portable RPF content is deliberately the same 1040 by 760 logical scene. Microsoft WPF reports the requested size as the outer top-level window, while the Win32 Portable host applies that size to its client content and adds native chrome. WSLg's X11 path adds compositor-managed chrome and scaling; the native Wayland path exposes the undecorated client surface. Those host-window differences are outside the shared WPF visual tree. The card geometry, colors, controls, text, and receipts remain closely aligned.

## Build and test provenance

- SDK: .NET `11.0.100-rc.2.26504.105`.
- Linux host: Ubuntu 24.04.5 under WSL2 kernel `6.6.87.2-microsoft-standard-WSL2`.
- Native WPF sample: `Release`, `WindowsWpf`, analyzers enabled, zero warnings and errors.
- Source-backed Windows Portable RPF: `Release`, `win-x64`, analyzers enabled, zero warnings and errors.
- Isolated WSL2 compiler and Portable RPF sample: `Release`, `linux-x64`, analyzers enabled, one MSBuild node, zero warnings and errors.
- TUnit/Microsoft.Testing.Platform SDK suites: .NET 10 and .NET 11 each passed 499, skipped one, and failed zero out of 500 tests, with maximum test parallelism set to one.
- TUnit/Microsoft.Testing.Platform WindowsBase suites: .NET 10 and .NET 11 each passed all 753 tests with maximum test parallelism set to one. The covered .NET 10 run measured `DependencyProperty` at 138/140 lines and 80/82 branches; all changed registration and override methods were fully covered.
- Focused TUnit/Microsoft.Testing.Platform Presentation regressions: .NET 10 and .NET 11 each passed all 13 selected added-owner, inherited-text, and templated-content checks with maximum test parallelism set to one.
- X11 selection: `DISPLAY=:0` with `WAYLAND_DISPLAY` unset.
- Wayland selection: `WAYLAND_DISPLAY=wayland-0` with `DISPLAY` unset.
- Linux native host: the copied application binary matches the RID-specific Rust build artifact by SHA-256.

The exact build commands are reproduced in [`validation/TriggerStateParitySample/README.md`](../../../validation/TriggerStateParitySample/README.md). Additional environment and native-host receipts are in [BUILD-RECEIPTS.md](BUILD-RECEIPTS.md), and [SHA256SUMS](SHA256SUMS) covers all eight PNGs.

## Issues resolved during validation

- The shared sample was brought through the repository's strict analyzer profile without suppressions: nullable template lookup, accumulated full-scenario results, member ordering, public documentation, primary storage, constants, and branching were corrected directly.
- The full-scenario receipt now includes every intermediate state in its final pass result, so a later successful state cannot conceal an earlier trigger or binding mismatch.
- After syncing dependency-property ownership changes, analyzer-breaking fixtures were corrected, a stale same-owner override scenario was moved to a derived owner, and exact original-owner duplicate rejection was covered by TUnit.
- The ownership correction exposed a real Portable RPF regression: text created inside `ControlTemplate` content lost inherited `Foreground` metadata and rendered black instead of WPF's white. `TextElement` now uses WPF-compatible attached-property registration, and `Control`, `FrameworkContentElement`, and `ToolTip` supply their explicit owner metadata. The fix is covered by added-owner, inherited-text, and templated-content TUnit regressions and was published as signed commit `4f3cadb1`.

After that framework fix, the implemented compiler and runtime trigger paths match native WPF for every exercised state on all four host/backend combinations.

## Scope boundary

The receipts prove the tested style, trigger, binding, dependency-property precedence, template-namescope, and rendering behavior. They do not claim pixel-identical font rasterization or top-level window decoration across operating systems and compositors.

EventTrigger/Storyboard and key-frame animation markup are not included because the current Portable compiler/runtime does not yet provide that complete surface. COM/OLE activation, HWND hosting, registry integration, and Windows shell integration require Windows and are documented as Windows-only rather than emulated here.
