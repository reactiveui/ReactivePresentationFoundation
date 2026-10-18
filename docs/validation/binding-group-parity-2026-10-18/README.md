# Transactional BindingGroup parity — 2026-10-18

This record validates one shared `BindingValidationParitySample` source tree as native WPF on Windows, Portable RPF on Windows, and Portable RPF on Linux through both WSLg X11/XWayland and native Wayland.

## Result

All four live runs displayed the same final receipt:

```text
PASS | raw=True | cross-field=True | rollback=True | commit=True | callbacks=4/3/1 | model=18/30 | edit=4/3/1
```

The parent scenario also remained `PASS`, including `xaml-object=True`, validation event counts `5/5`, multiple `INotifyDataErrorInfo` errors and delta removal, exception filtering, and recovery.

| Surface | Build | Live result | Evidence |
| --- | --- | --- | --- |
| Windows native WPF | `WindowsWpf`, `net10.0-windows` | PASS | [windows-wpf.png](windows-wpf.png) |
| Windows Portable RPF | `Portable`, `win-x64` | PASS | [windows-portable.png](windows-portable.png) |
| WSL2 X11/XWayland | `Portable`, `linux-x64`, `DISPLAY=:0` | PASS | [linux-x11.png](linux-x11.png) |
| WSL2 native Wayland | `Portable`, `linux-x64`, `WAYLAND_DISPLAY=wayland-0` | PASS | [linux-wayland.png](linux-wayland.png) |

The WPF and RPF images have expected platform-theme differences in window chrome, font metrics, and stock control styling. The control hierarchy, values, validation state, transaction state, and deterministic receipts match.

The declarative compiler follow-up reran the same matrix after moving the group, its scalar options, its cross-field rule, and both named member Bindings from code-behind into `TransactionEditor.xaml`. Native WPF, Windows Portable RPF, WSL2 X11/XWayland, and WSL2 native Wayland again displayed the receipt above with no source divergence.

## Compatibility exercised

- Inherited `FrameworkElement.BindingGroup` ownership and explicit `BindingGroupName` lookup, including an outer named group through an intervening differently named group.
- Default-trigger `TwoWay` bindings staged as one transaction.
- Default TextBox focus loss remains deferred until a group operation, while explicitly configured `PropertyChanged` and `LostFocus` triggers retain their ordinary immediate behavior.
- Raw conversion rejection before either source setter runs.
- A converted cross-property `ValidationRule` using `TryGetValue` to inspect both proposed values.
- Group and owner validation-error aggregation.
- `ValidateWithoutUpdate`, `UpdateSources`, `BeginEdit`, `CancelEdit`, and `CommitEdit` with deterministic `IEditableObject` callbacks.
- Rollback target refresh followed by a successful committed transaction.
- A reusable composed `TransactionEditor` `UserControl` hosted by the existing validation sample.
- Canonical `<StackPanel.BindingGroup>` compilation, bounded scalar group options, ordered `<BindingGroup.ValidationRules>`, and `BindingGroupName` in both inline and object Binding forms.
- `BindingGroup.Name` isolation from visual namescope registration, including template use where a visual and a group share the same selection string.
- Shared `ScrollViewer` layout behavior when WSLg constrains window height.

The focused TUnit suite passed 7/7 tests. The complete `RPF.Presentation.Tests` regression suite passed 2,381/2,381 tests with serial execution. Focused coverage reported 70.16% line and 58.33% branch coverage for `System.Windows.Data.BindingGroup`; the remaining branches are primarily optional entity-error, shared-proposal, and failure-recovery paths outside this bounded increment.

The declarative compiler follow-up added 9 focused TUnit cases, all passing. The complete SDK suite passed 618 tests plus one intentional Windows symbolic-link skip on both `net10.0` and `net11.0`. Focused coverage reported 90.70% line / 79.41% branch coverage for `BindingGroupElementEmitter` and 87.50% line / 66.67% branch coverage for the shared validation-rule collection emitter.

## Scope boundaries

This increment implements `BindingGroup` over the framework's current single-`Binding` engine. `MultiBinding`, `PriorityBinding`, automatic DataGrid row transactions, `FrameworkContentElement` group ownership, and complete proposed-value transfer between replacement editing containers remain portable framework work. The default WPF validation adorner overlay also remains a portable overlay-layer gap. None of these are classified as Windows-only.

Native Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell integration, COM/OLE integration, and Windows UI Automation depend on Windows platform services and are documented as Windows-only exclusions.

WPF does not make post-write validation intrinsically atomic: source setters can run before later validation stages fail. This sample uses the WPF `IEditableObject` transaction contract to demonstrate explicit rollback after accepted writes, while raw and converted validation barriers demonstrate all-or-none behavior before writes.
