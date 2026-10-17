# Keyboard focus compatibility sample

This sample keeps the same XAML and code-behind for native Microsoft WPF and Portable RPF. It exercises `Keyboard.Focus(IInputElement)`, `UIElement.Focus()`, `ContentElement.Focus()`, focus-state dependency properties, focus events, reentrant focus redirection and eligibility cleanup when a focused control is disabled or collapsed. Eligibility changes also queue a `DispatcherPriority.ContextIdle` diagnostic so WPF's deferred focus reevaluation can be compared with RPF after the dispatcher has settled instead of relying only on the synchronous event-handler snapshot.

The ordinary Tab path is intentionally visual-order only: `NameEntry`, `DetailsEntry`, then `SubmitButton`, with disabled and collapsed text boxes skipped. Use Tab and Shift+Tab to compare forward, reverse and wrapping behavior. The action buttons are not tab stops, so they can request each focus path without changing focus before their click handlers execute.

The text boxes also exercise WPF-compatible shared dependency-property identities for `Background`, `BorderBrush` and `BorderThickness`, including asymmetric border/padding layout, clipped text/selection/caret rendering and pointer-to-caret placement inside the content box.

Build with `-p:RPFBackend=Portable` for Windows or Linux RPF and `-p:RPFBackend=WindowsWpf` for native Microsoft WPF on Windows. Linux validation must cover both X11 (`WAYLAND_DISPLAY=`) and native Wayland (`DISPLAY=`).

`FocusManager`, focus scopes, `KeyboardNavigation` attached properties, custom `TabIndex`/`IsTabStop` behavior and directional `MoveFocus`/`PredictFocus` are still portable framework gaps. They are not marked Windows-only. OS-global access keys, native HWND focus integration and Windows input-method services remain platform-specific and are outside this portable sample.

The four-backend physical and automated results are recorded in the [keyboard focus parity validation receipt](../../docs/validation/keyboard-focus-2026-10-17/README.md).
