# Routed Command Parity Sample

This sample is one shared WPF source tree that runs as Microsoft WPF on Windows or as Portable RPF on Windows and Linux. It is based on the routed-command patterns in Microsoft's WPF command samples, then extends them into several composed `UserControl` instances so routing and state isolation are visible.

It exercises:

- canonical XAML `CommandBindings` and `InputBindings` property elements;
- `RoutedUICommand`, default `InputGestures`, `KeyGesture`, and explicit `KeyBinding` declarations;
- tunnel and bubble command events, `CanExecute`, `Executed`, and `CommandManager` requery;
- nested command targets where Clear is handled by `EditorPane`, while Save and Promote continue to the containing `CommandWorkspace`;
- explicit `CommandTarget` from both `Button` and `MenuItem` sources;
- physical Ctrl+S and Ctrl+P translation from the focused nested editor;
- two independent reusable workspaces with deterministic receipts.

Run with `--full` (or set `RPF_ROUTED_COMMAND_SCENARIO=full`) to publish the deterministic receipt in the window. Set `RPF_ROUTED_COMMAND_RECEIPT_PATH` or pass `--receipt=/path/to/result.txt` when an automated host needs the same `RPF_ROUTED_COMMAND_RECEIPT` as a text artifact. The matching validation project builds this exact source for Windows WPF, Windows Portable RPF, Linux X11/XWayland, and native Wayland.

## Intentional Windows-only boundaries

Portable routed commands do not claim Windows shell command integration, OS-global hotkeys, Win32 accelerator tables, or system-reserved key processing. Those facilities are host integrations rather than WPF's in-process routed-command model. They remain Windows-only and are deliberately outside this cross-platform sample.
