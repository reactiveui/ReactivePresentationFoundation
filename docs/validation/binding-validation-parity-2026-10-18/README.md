# Binding validation parity evidence — 2026-10-18

The shared `BindingValidationParitySample` was built and run serially as native Microsoft WPF, Windows Portable RPF, WSL2 Portable RPF through X11, and WSL2 Portable RPF through native Wayland. All four hosts displayed the same final receipt:

```text
PASS | custom-rejected=True | min=True | max=True | data-source-updated=True | data-recovered=True | notify-multiple=True | notify-delta=True | notify-recovered=True | exception-rejected=True | exception-recovered=True | events=5/5
```

The scenario proves raw custom-rule rejection, accepted boundaries, post-write `IDataErrorInfo`, two simultaneous `INotifyDataErrorInfo` errors with stable delta removal, independent asynchronous recovery, exception filtering, attached validation collections, routed added/removed events, trigger-driven visuals, and composed `UserControl` feedback.

| Host | Result | Evidence | SHA-256 |
|---|---|---|---|
| Windows Microsoft WPF | PASS, 5/5 event pairs | [windows-wpf.png](windows-wpf.png) | `2C44491D68CB6D42ADE92DA3F8A9ADE8E7DFA46E457AC0F0FB6D68AC05153C11` |
| Windows Portable RPF | PASS, 5/5 event pairs | [windows-rpf.png](windows-rpf.png) | `EAFBF59A948E2850970E15BD70C2321AAF0323ED5B90C6F1870D5D86FC2DCD01` |
| WSL2 X11 | PASS, 5/5 event pairs | [wsl2-x11.png](wsl2-x11.png) | `FE9D5028076461858FB5E925A5B0B204CD4E4D0667AF9ED4E766FB40963AFB30` |
| WSL2 native Wayland | PASS, 5/5 event pairs | [wsl2-wayland.png](wsl2-wayland.png) | `CAFA76D3980A004CED3DA5BD144FBDE742F4D6512DD69F65A1FC8395997BCFDE` |

The focused TUnit validation suite passed 48/48 with no skips. Focused coverage reported 96.27% line and 90.00% branch coverage for `BindingExpressionBase`, 84.79% line and 77.69% branch coverage for `BindingExpression`, 82.68% line and 75.00% branch coverage for `Validation`, and 100% line and branch coverage for `ValidationRule`. It includes reentrant rule and event retirement, nonvisual cleanup, staged owner substitution, exception-filter suppression/content/error cases, single-pair TwoWay `IDataErrorInfo` publication, accepted-value transfer-cache parity, explicit-plus-implicit rule ordering, multi-error deltas, self-referential property/entity providers, invoke-before-store registration replacement, provider lifetime, throwing providers, and weak notification lifetime.

The Portable windows use platform-specific chrome, font rasterization, and spacing, but control hierarchy, state, error text, event order, final values, and recovery match native WPF for the single-binding validation surface exercised here. `BindingGroup` and transactional multi-binding/row validation remain a separate portable framework gap and are excluded from this claim; they are not Windows-only. The default WPF adorner overlay also remains a portable overlay-layer gap. Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell, COM/OLE, and Windows UI Automation are Windows-only integrations.

The shared sample composes validation-rule instances in code so the same definitions run on every backend. Inline Boolean validation flags and `Validation.HasError` triggers are compiler-covered, but canonical property-element `<Binding.ValidationRules>` and nested `<Binding>` syntax remain a separate XAML compiler gap and are not exercised by this parity claim.
