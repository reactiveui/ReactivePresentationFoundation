# Keyboard focus parity validation

This receipt records the shared-source `KeyboardFocusSample` validation performed on 17 October 2026. The same XAML and code-behind were built as native Microsoft WPF on Windows and as Portable RPF on Windows and Linux. The portable package closure was `0.1.0-preview.0.643`, built from local sources with current `win-x64` and `linux-x64` native artifacts.

## Covered behavior

- `Keyboard.Focus(IInputElement)`, `UIElement.Focus()` and `ContentElement.Focus()` share one focus manager.
- Forward Tab and reverse Shift+Tab traverse `NameEntry`, `DetailsEntry` and `SubmitButton` in visual order while skipping disabled and collapsed fields.
- `GotFocus`, `LostFocus`, `IsKeyboardFocused` triggers and keyboard modifier reporting agree across backends.
- Disabling or collapsing the focused field retains the selection synchronously, then moves focus to the nearest eligible ancestor at input-dispatcher priority. A ContextIdle sample diagnostic records the settled target.
- Reentrant `LostFocus` redirection wins over a competing content-element focus request, which returns `false` and leaves `DetailsEntry` focused.
- Text-box `Background`, `BorderBrush` and `BorderThickness` reuse the same dependency-property identities as `Panel` and `Border`, matching WPF owner metadata and validation behavior.
- Text-box asymmetric borders and padding participate in measurement, rendering, clipped caret/selection placement and directly dispatched pointer hit testing.

## Physical runtime matrix

| Runtime | Forward/reverse traversal | Disabled focus fallback | Collapsed focus fallback | Content focus | Reentrant redirect |
| --- | --- | --- | --- | --- | --- |
| Windows, Microsoft WPF | Passed | `MainWindow` after dispatcher processing | `MainWindow` after dispatcher processing | `InlineRun` | `DetailsEntry`; competing request rejected |
| Windows, Portable RPF | Passed | `MainWindow` after dispatcher processing | `MainWindow` after dispatcher processing | `InlineRun` | `DetailsEntry`; competing request rejected |
| WSL2 Linux, X11 (`WAYLAND_DISPLAY=`) | Passed | `MainWindow` after dispatcher processing | Covered by shared tests | `InlineRun` | `DetailsEntry`; competing request rejected |
| WSL2 Linux, core Wayland (`DISPLAY=`) | Passed | `MainWindow` after dispatcher processing | `MainWindow` after dispatcher processing | `InlineRun` | `DetailsEntry`; competing request rejected |

The Linux runs used the `RPFLocal` distribution, WSLg display services and the exact locally packed managed/native closure. Core Wayland was selected with `DISPLAY=` and `WAYLAND_DISPLAY=wayland-0`; X11 was selected with `WAYLAND_DISPLAY=` and `DISPLAY=:0`.

## Automated evidence

- 54 keyboard-focused TUnit cases passed.
- 17 focus-lifetime TUnit cases passed.
- 13 headered-control cases passed.
- 13 text-box cases passed.
- 4 control padding/border cases passed.
- 4 border dependency-property contract cases passed.
- 5 dependency-property owner-metadata cases passed; the complete WindowsBase suite passed 742/742.
- 17 portable native-input dispatcher cases passed.
- `System.Windows.Input.Keyboard` reached 87.45% line and 88.55% branch coverage in the focused run, inspected through Mtpunittestmcp.
- `KeyboardFocusSample` built with zero warnings and zero errors for `net10.0-windows`/`WindowsWpf` and `net10.0`/`Portable`; the portable build also succeeded inside WSL2.

All test assertions use TUnit. GitHub Actions were deliberately not used.

## Compatibility boundaries

`FocusManager`, focus scopes, `KeyboardNavigation` attached properties, custom `TabIndex`/`IsTabStop`, `MoveFocus` and `PredictFocus` remain portable framework gaps. They are compatibility work, not Windows-only exclusions.

Native `HWND` focus integration, Win32 message hooks, Windows input-method services and operating-system global access-key behavior are genuinely platform-specific. They remain behind the Windows WPF backend boundary described in [Backends, operating systems and .NET targets](../../consumer/platforms-and-targeting.md#windows-only-wpf-boundaries).
