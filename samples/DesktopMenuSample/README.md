# Desktop menu source fixture

This fixture keeps its XAML and code-behind compatible with Microsoft WPF. Its RPF project changes only the SDK. `File` has a nested `Recent` submenu and disabled entry; `View` has a checkable item that preserves the popup after clicking. The nested Theme menu implements mutually exclusive Light/Dark choices with ordinary checkable items and click handlers.

`Factory sensors` and the body `Open command center` button bind to the same ordinary `ICommand` instance while supplying distinct `CommandParameter` values. `Allow shared command` raises `CanExecuteChanged`, so both sources must disable and re-enable together without replacing their local bindings. The diagnostics line exposes shared-instance identity, both effective enabled states and the execution count for direct comparison across Microsoft WPF, Windows Portable RPF and Linux RPF.

Build with `-p:RPFBackend=Portable` for Windows or Linux RPF and `-p:RPFBackend=WindowsWpf` for native Microsoft WPF on Windows. The ordinary-command path is intentionally portable; routed commands and command bindings remain a separate compatibility gap and are not presented as an OS-only limitation.

The [command parity receipt](../../docs/validation/desktop-menu-commands/README.md) records physical validation on native Microsoft WPF, Windows Portable RPF, Linux RPF over X11 and Linux RPF over native Wayland. In every route the nested menu command is bound before either popup opens, both command sources change eligibility together, disabled sources do not execute and the menu/button parameters remain distinct.
