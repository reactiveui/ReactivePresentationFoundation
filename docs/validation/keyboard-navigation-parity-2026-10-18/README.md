# Advanced keyboard navigation parity validation

This receipt records the shared-source `KeyboardFocusSample` validation performed on 18 October 2026. The current repository XAML compiler and runtime projects built the Portable RPF application; the identical sample files also built against native Microsoft WPF.

## Covered behavior

- WPF-compatible `TabIndex` and `IsTabStop` dependency-property identities, defaults and programmatic-focus behavior.
- `KeyboardNavigation.TabNavigation`, `ControlTabNavigation` and `DirectionalNavigation` attached properties, including literal, Setter and attached binding compiler paths.
- Continue, Local, Once, Cycle, None and Contained container semantics, Once active-child memory, stable duplicate-index ordering, negative indices and root wrapping.
- Receiver-relative `MoveFocus`/`PredictFocus` behavior and subtree-local First/Last traversal when another control owns keyboard focus.
- WPF-compatible `TraversalRequest` validation and base `UIElement`/`ContentElement` movement contracts.
- Geometry-based left, right, up and down prediction without focus mutation, followed by committed movement.
- Rust platform dispatch of physical Tab and Shift+Tab through the shared navigation engine, without legacy fallback after a valid framework refusal.
- WPF-compatible bubbling `RequestBringIntoView`, `FrameworkElement.BringIntoView` overloads, nested-viewer forwarding, stable oversized-target handling and focus-driven minimal scrolling.
- Existing visual/content focus lifecycle, reentrant redirection and disabled/collapsed target handling.

## Runtime matrix

| Host | Backend | Result | Evidence |
| --- | --- | --- | --- |
| Windows | Microsoft WPF | PASS: lifecycle, tab order, containers and directional navigation | [screenshot](windows-wpf-full.png) |
| Windows | Portable RPF | PASS: lifecycle, tab order, containers and directional navigation | [screenshot](windows-rpf-full.png) |
| WSL2 Linux | Portable RPF over X11/XWayland | PASS: lifecycle, tab order, containers and directional navigation | [screenshot](linux-x11-full.png) |
| WSL2 Linux | Portable RPF over native Wayland | PASS: lifecycle, tab order, containers and directional navigation | [screenshot](linux-wayland-full.png) |

The Windows WPF receipt was read through Windows UI Automation. The RPF receipts were inspected in the rendered windows. Every backend scrolled the final focused directional control into the same advanced scenario region. The Linux application came from one fresh, isolated `linux-x64` source-SDK build with analyzers enabled; X11 was selected with `DISPLAY=:0` and no `WAYLAND_DISPLAY`, while native Wayland was selected with `WAYLAND_DISPLAY=wayland-0` and no `DISPLAY`.

## Automated evidence

- 17 focused Presentation TUnit cases passed: 13 for the navigation engine and public contracts, plus 4 for focus-driven, nested and oversized viewport reveal.
- 3 focused SDK TUnit cases passed for literals, Setter ownership, attached property-element binding and invalid-mode diagnostics.
- 20 Rust input-dispatcher TUnit cases passed, including physical Tab packets using negative indices and `IsTabStop=False`, independent Ctrl+Tab container behavior, and preservation when every framework tab stop is excluded.
- Mtpunittestmcp measured 83.02% line coverage and 70.42% branch coverage for `System.Windows.Input.KeyboardNavigation`, and 96.36% line coverage and 73.33% branch coverage for the new `ScrollViewer` reveal implementation.
- The complete Presentation suite passed 2,334/2,334; the complete SDK suite passed 607 with one expected Windows symbolic-link skip; the complete Rust platform suite passed 167 with four expected Linux-display/device skips.
- The source-backed Portable RPF wrapper built with zero warnings and zero errors for Windows `win-x64` and WSL2 Linux `linux-x64`.
- The same source-backed wrapper built with zero warnings and zero errors against native Microsoft WPF.

All tests use TUnit assertions and ran serially. GitHub Actions were deliberately not used. Exact commands, result summaries and generated-artifact hashes are recorded in [AUTOMATED-EVIDENCE](AUTOMATED-EVIDENCE.md).

The four capture hashes are recorded in [SHA256SUMS](SHA256SUMS).

## Compatibility boundaries

Logical `FocusManager` scopes and focus-visual presentation were implemented and verified in the subsequent [logical-focus parity receipt](../logical-focus-parity-2026-10-18/README.md). They are portable framework semantics, not Windows-only behavior.

Native `HWND` focus handoff, Win32 message hooks, Windows input-method services, Windows accessibility providers and operating-system focus-cue settings require Windows integration and remain Windows-only. The navigation engine itself is platform-neutral and is validated above on Windows, X11 and Wayland.
