# Desktop menu command parity receipt

This record covers the `DesktopMenuSample` shared ordinary-command increment on top of `a52f649740159df8fac86b4a80a9389b06990e6b`. One `ICommand` instance is bound to a nested `MenuItem` and a `Button` with distinct parameters. A check box changes command eligibility and raises `CanExecuteChanged` so both command sources must update together.

## Runtime matrix

The same source fixture was exercised with physical pointer input on 17 October 2026. GitHub Actions were not used.

| Route | Backend selection | Observed result |
| --- | --- | --- |
| Windows 11 | `WindowsWpf`, .NET 10 | The button executed `button:Command center`; the nested menu executed `menu:Factory sensors`; disabling the command disabled both sources. |
| Windows 11 | `Portable`, .NET 10 | The command was bound before either popup opened; both parameters and coordinated enable/disable behavior matched WPF. |
| WSL2 `RPFLocal` | `Portable`, X11 (`WAYLAND_DISPLAY=`) | The nested X11 popup, command parameters and coordinated enable state matched both Windows routes. |
| WSL2 `RPFLocal` | `Portable`, core Wayland (`DISPLAY=`, `WAYLAND_DISPLAY=wayland-0`) | The compositor-owned nested popup remained open and interactive; both command sources executed the exact parameter and disabled together. |

Each route began with `Shared instance: True` and `Menu context: True`. Disabled pointer activation did not increment the execution count. The final native-Wayland sequence reported `Menu enabled: False`, `Button enabled: False` and `Executions: 2` after one menu and one button execution.

The Linux sample output was checked against the locally built runtime before physical execution. Its current-source files had these SHA256 values:

- `PresentationFramework.dll`: `4FA6A9A2C9AB79506EAB79C81D6CF16C6DAD6A907C4ACA5C5605142FB1B78F3A`
- `RPF.Platform.Rust.dll`: `0D554343D0F8A929223AE6376772C18C17A31F63B0B3D176B30A5D3E9227CEA2`
- `librpf_window.so`: `FE6CBAFD47FBAFD7FC6BA90C5A675B39716B92FA1529924C60CD54D19ECFF5B8`

The managed platform assembly matters for pure Wayland because it selects owner-relative popup coordinates. An initial run that mixed the current presentation/native files with an older locally packed `RPF.Platform.Rust.dll` correctly rejected absolute screen geometry. Replacing the entire local runtime set removed that stale-package mismatch; no product exception was suppressed.

## Automated gates

SDK `11.0.100-rc.2.26504.105` built the framework, `Portable` sample and `WindowsWpf` sample with zero warnings and zero errors. Targeted TUnit results were:

- `ICommandButtonTests`: 22 passed, zero failed or skipped.
- `MenuTests`: 29 passed, zero failed or skipped.
- `MenuCompilerTests`: 2 passed, zero failed or skipped.
- `ButtonBase.Commands.cs`: 89.53% line coverage (77/86) and 86.67% branch coverage (26/30) in the focused Cobertura run.

The added regressions cover a continuously self-mutating `CanExecute`, reentrant event attachment before and after insertion, one shared command with two parameters, disabled activation and nested menu context before popup realization.

## Boundary

This evidence covers ordinary `ICommand`. WPF routed commanding (`RoutedCommand`, `CommandBinding`, routed can-execute/executed events and command-target routing) is still a portable framework compatibility gap. It is not classified as Windows-only. Genuine OS-bound WPF exclusions remain documented separately in the platform compatibility guidance.
