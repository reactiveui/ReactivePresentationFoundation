# Advanced keyboard navigation compatibility sample

This sample uses the same XAML and code-behind for native Microsoft WPF and Portable RPF. It expands the earlier focus-lifecycle demonstration into three reusable `UserControl` scenarios inspired by Microsoft’s official [ProgrammaticFocusControl](https://github.com/microsoft/WPF-Samples/tree/main/Input%20and%20Commands/ProgrammaticFocusControl) and [FocusVisualStyle](https://github.com/microsoft/WPF-Samples/tree/main/Elements/FocusVisualStyle) samples.

The shared controls exercise:

- `Keyboard.Focus(IInputElement)`, `UIElement.Focus()` and `ContentElement.Focus()`, including reentrant focus redirection and deferred eligibility cleanup;
- nested `FocusManager` scopes with independent logical targets, `IsFocused`/`IsKeyboardFocused` separation, restoration and typed keyboard-focus transition data;
- detached `FocusVisualStyle` overlays that appear for keyboard input, accept a reusable `Control` template and honor explicit null suppression;
- signed and duplicate `TabIndex` values, stable tie ordering, `IsTabStop`, physical Tab/Shift+Tab/Ctrl+Tab integration and programmatic focus of a skipped tab stop;
- `KeyboardNavigation.TabNavigation`, `ControlTabNavigation` and `DirectionalNavigation` attached properties;
- all six WPF navigation container modes: `Continue`, `Local`, `Once`, `Cycle`, `None` and `Contained`;
- side-effect-free `PredictFocus` and committing `MoveFocus` calls over arranged geometry;
- bubbling `RequestBringIntoView` and focus-driven `ScrollViewer` reveal of the final off-screen target; and
- compiler paths for attached literals and the corresponding dependency-property owner identities.

Pass `--full` or set `RPF_KEYBOARD_NAVIGATION_SCENARIO=full` to run the deterministic lifecycle, tab-order, focus-scope, container-mode and directional-navigation checks. A successful window displays `Full keyboard navigation scenario: PASS` with all five category values set to `True`.

Build the packaged sample with `-p:RPFBackend=Portable` for Windows or Linux RPF and `-p:RPFBackend=WindowsWpf` for native Microsoft WPF on Windows. Before the next package cut, `validation/KeyboardFocusSample/SourceSdk` links these exact files to the current repository projects and XAML compiler. Linux validation must cover both X11 (`WAYLAND_DISPLAY=`) and native Wayland (`DISPLAY=`).

Portable RPF now implements the platform-neutral `FocusManager` scope state, logical routed events, restoration and separate focus-visual overlay. Native `HWND` focus handoff, Win32 message integration, Windows input-method services, Windows accessibility providers and the operating-system focus-cue policy remain genuinely Windows-only. RPF selects cues from keyboard versus pointer input and exposes `SystemParameters.KeyboardCues` as a portable policy boundary; it does not claim to reproduce the Windows control-panel setting on Linux.

The original navigation evidence remains in the [advanced keyboard navigation parity receipt](../../docs/validation/keyboard-navigation-parity-2026-10-18/README.md). The logical-focus and focus-visual extension is recorded in the [logical focus parity receipt](../../docs/validation/logical-focus-parity-2026-10-18/README.md).
