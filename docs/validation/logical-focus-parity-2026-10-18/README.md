# Logical focus and focus-visual parity validation

This receipt records the shared-source `KeyboardFocusSample` validation performed on 18 October 2026. The exact C# and XAML files built against native Microsoft WPF and the current Portable RPF projects.

## Covered behavior

- WPF-compatible `FocusManager.IsFocusScope` and `FocusManager.FocusedElement` attached properties.
- Independent logical focus for nested scopes, remembered target restoration and root-scope fallback.
- Separate `IsFocused` and `IsKeyboardFocused` state with distinct logical and keyboard routed events.
- Typed `KeyboardFocusChangedEventArgs`, including the keyboard device, timestamp, old focus and new focus.
- Keyboard-focus reentrancy, detached control focus, eligibility invalidation and scope restoration.
- `FrameworkElement.FocusVisualStyle`, the `SystemParameters.FocusVisualStyleKey` default and explicit null suppression.
- A detached, noninteractive focus overlay rendered after visual children for keyboard-origin focus.
- XAML compiler support for focus-scope attached properties, bindings, resources and style setters.
- The earlier tab-order, navigation-container, directional prediction and bring-into-view scenarios.

## Runtime matrix

| Host | Backend | Result | Evidence |
| --- | --- | --- | --- |
| Windows | Microsoft WPF | PASS: lifecycle, tab order, focus scopes, containers and directional navigation | [screenshot](windows-wpf-full.png) |
| Windows | Portable RPF | PASS: lifecycle, tab order, focus scopes, containers and directional navigation | [screenshot](windows-rpf-full.png) |
| WSL2 Linux | Portable RPF over X11/XWayland | PASS: lifecycle, tab order, focus scopes, containers and directional navigation | [screenshot](linux-x11-full.png) |
| WSL2 Linux | Portable RPF over native Wayland | PASS: lifecycle, tab order, focus scopes, containers and directional navigation | [screenshot](linux-wayland-full.png) |

The Windows WPF receipt was also read through Windows UI Automation. The three Portable receipts were inspected in their rendered windows. The Linux application came from one fresh isolated `linux-x64` build; X11 was forced with `DISPLAY=:0` and an empty `WAYLAND_DISPLAY`, while native Wayland was forced with `WAYLAND_DISPLAY=wayland-0` and an empty `DISPLAY`.

## Automated evidence

- The complete Presentation TUnit suite passed 2,339/2,339.
- The complete Skia TUnit suite passed 191/191.
- The complete SDK TUnit suite passed 609 with one expected Windows symbolic-link skip.
- The complete WindowsBase TUnit suite passed 759/759.
- Focused suites passed 4/4 FocusManager, 19/19 keyboard, 21/21 keyboard reentrancy, 8/8 focus lifetime, 7/7 lost-focus binding, 1/1 focus-visual raster and 2/2 focus compiler cases.
- Mtpunittestmcp measured 83.21% line coverage and 79.73% branch coverage for `System.Windows.Input.FocusManager`.
- Mtpunittestmcp measured 100% line and branch coverage for the new focus-overlay renderer path.
- Native WPF, Windows Portable RPF and WSL2 Linux Portable RPF builds completed with zero warnings and zero errors.

All new tests use awaited TUnit assertions and ran serially. GitHub Actions were deliberately not used. Exact command forms, artifact hashes and coverage-source hashes are recorded in [AUTOMATED-EVIDENCE](AUTOMATED-EVIDENCE.md). Capture hashes are recorded in [SHA256SUMS](SHA256SUMS).

## Compatibility boundaries

Logical focus scopes, logical focus events, typed keyboard-focus transitions and focus-visual presentation are portable framework semantics and are implemented here. They are not classified as Windows-only.

Native `HWND` focus handoff, Win32 message hooks, Windows input-method services, Windows accessibility-provider integration and the operating-system focus-cue policy require Windows integration and remain Windows-only. Portable RPF selects its focus cue from keyboard versus pointer input and exposes `SystemParameters.KeyboardCues` as the portable policy boundary. The current renderer presents cues for visual `FrameworkElement` targets; content elements expose the WPF-compatible property surface but do not yet synthesize native text-host geometry.

