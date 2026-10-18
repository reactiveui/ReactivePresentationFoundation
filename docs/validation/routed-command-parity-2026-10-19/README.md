# Routed Command Parity Validation — 2026-10-19

The same composed sample source was built and exercised as native Microsoft WPF, Windows Portable RPF, WSL2 X11/XWayland, and WSL2 native Wayland. Every route produced the same deterministic two-workspace receipt:

```text
RPF_ROUTED_COMMAND_RECEIPT PASS | primary=PASS; initial-save-denied=True; edited-save-allowed=True; save-count=1; promote-count=1; local-clear-count=1; preview-queries=25; preview-executions=3; final-text-length=0 | secondary=PASS; initial-save-denied=True; edited-save-allowed=True; save-count=1; promote-count=1; local-clear-count=1; preview-queries=25; preview-executions=3; final-text-length=0 | isolated=True
```

| Route | Deterministic scenario | Physical input | Evidence |
| --- | --- | --- | --- |
| Windows WPF | PASS | `Ctrl+P`, `Ctrl+S` PASS | [scenario](windows-wpf.png), [promote](windows-wpf-promote-gesture.png), [save](windows-wpf-gesture.png), [receipt](windows-wpf.txt) |
| Windows Portable RPF | PASS | `Ctrl+P`, `Ctrl+S` PASS | [scenario](windows-rpf.png), [promote](windows-rpf-promote-gesture.png), [save](windows-rpf-gesture.png), [receipt](windows-rpf.txt) |
| WSL2 X11/XWayland | PASS | `Ctrl+P`, `Ctrl+S` PASS | [scenario](linux-x11.png), [gestures](linux-x11-gesture.png), [receipt](linux-x11.txt) |
| WSL2 native Wayland | PASS | `Ctrl+P`, `Ctrl+S` PASS | [scenario](linux-wayland.png), [gestures](linux-wayland-gesture.png), [receipt](linux-wayland.txt) |

The physical-input evidence also proves the WPF target rule for ancestor `InputBinding` declarations: a binding without an explicit `CommandTarget` starts routed-command processing at the element that owns the binding (`CommandWorkspace`), even when a nested editor has keyboard focus.

The validation covers canonical XAML property elements, `{x:Static}` commands, command handlers, `RoutedUICommand` default gestures, explicit `KeyBinding` declarations, preview and bubble events, `CanExecute` requery, nested command targets, explicit `Button` and `MenuItem` targets, and isolation between reusable `UserControl` instances.

Focused TUnit verification passed 21 runtime cases on each of .NET 8, 9, 10, and 11, plus 30 compiler cases on each supported compiler-test target (.NET 10 and 11). The final .NET 10 coverage run reports `CommandManager` at 93.18% line / 83.82% branch and `KeyGesture` at 92.86% line / 86.11% branch. Regression cases prove last-declared duplicate input bindings win, standalone action/navigation gestures are valid, command-modified modifier keys are rejected, class input bindings freeze, ancestor binding owners become the implicit command target, and the new command event-args/input-binding construction surface matches native WPF metadata.

Windows shell commands, OS-global hotkeys, Win32 accelerator tables, and system-reserved key processing are host integrations rather than WPF's in-process routed-command model. They remain documented Windows-only boundaries and are intentionally excluded from portable parity.
