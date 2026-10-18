# Binding validation parity evidence — 2026-10-18

The shared `BindingValidationParitySample` was built and run serially as native Microsoft WPF, Windows Portable RPF, WSL2 Portable RPF through X11, and WSL2 Portable RPF through native Wayland. All four hosts displayed the same final receipt:

```text
PASS | xaml-object=True | custom-rejected=True | min=True | max=True | data-source-updated=True | data-recovered=True | notify-multiple=True | notify-delta=True | notify-recovered=True | exception-rejected=True | exception-recovered=True | events=5/5
```

The scenario proves canonical Binding object-element compilation, default numeric-to-string conversion, a XAML-created validation-rule collection, raw custom-rule rejection, accepted boundaries, post-write `IDataErrorInfo`, two simultaneous `INotifyDataErrorInfo` errors with stable delta removal, independent asynchronous recovery, exception filtering, attached validation collections, routed added/removed events, trigger-driven visuals, and composed `UserControl` feedback. Ordered multi-rule emission is covered separately by the compiler tests.

| Host | Result | Evidence | SHA-256 |
|---|---|---|---|
| Windows Microsoft WPF | PASS, XAML object binding, 5/5 event pairs | [windows-wpf.png](windows-wpf.png) | `9EFA5AD20A0698F6E21F39BE1076A7BE884B2825934942453CC9F0945230C21D` |
| Windows Portable RPF | PASS, XAML object binding, 5/5 event pairs | [windows-rpf.png](windows-rpf.png) | `79875CBB646DAF55CA2EBDD98A057061D3B4ACA75C46CE615E587374B75F6C92` |
| WSL2 X11 | PASS, XAML object binding, 5/5 event pairs | [wsl2-x11.png](wsl2-x11.png) | `747D3257C1E86E6B19FCC57D17511F1B4C0CF8C7D70C6EC3B01E05E1B9661E5D` |
| WSL2 native Wayland | PASS, XAML object binding, 5/5 event pairs | [wsl2-wayland.png](wsl2-wayland.png) | `C244FF855C5C4A832F56236139DF01C2B602B4AB9660B494EF589250DFB3E3DE` |

The focused TUnit validation suite passed 48/48 with no skips. Focused coverage reported 96.27% line and 90.00% branch coverage for `BindingExpressionBase`, 84.79% line and 77.69% branch coverage for `BindingExpression`, 82.68% line and 75.00% branch coverage for `Validation`, and 100% line and branch coverage for `ValidationRule`. It includes reentrant rule and event retirement, nonvisual cleanup, staged owner substitution, exception-filter suppression/content/error cases, single-pair TwoWay `IDataErrorInfo` publication, accepted-value transfer-cache parity, explicit-plus-implicit rule ordering, multi-error deltas, self-referential property/entity providers, invoke-before-store registration replacement, provider lifetime, throwing providers, and weak notification lifetime.

The property-element extension added focused TUnit compiler and default-conversion checks. After synchronizing the final upstream API-contract additions, the serial gates passed all 2,231 Presentation tests and 513 of 514 SDK tests, with the remaining SDK test skipped because Windows symbolic-link creation was unavailable. Full-suite coverage reported 91.40% line/79.17% branch for `BindingElementEmitter`, 93.65% line/66.00% branch for `DefaultValueConverter`, and 100% line/branch coverage for `BindingExpression.ConvertProposedValue`.

The Portable windows use platform-specific chrome, font rasterization, and spacing, but control hierarchy, state, error text, event order, final values, and recovery match native WPF for the single-binding validation surface exercised here. `BindingGroup` and transactional multi-binding/row validation remain a separate portable framework gap and are excluded from this claim; they are not Windows-only. The default WPF adorner overlay also remains a portable overlay-layer gap. Direct3D sharing, HWND/`VisualTarget` hosting, Windows shell, COM/OLE, and Windows UI Automation are Windows-only integrations.

The shared sample now declares the age converter and custom rule through a keyed Binding resource with `<Binding.ValidationRules>`, and separately executes a direct `<TextBlock.Text><Binding ... /></TextBlock.Text>` object element. The portable compiler preserves rule declaration order and accepts the shared validation flags. Arbitrary Binding child properties such as `<Binding.Converter>` and options beyond the compiler's bounded attribute set remain future compiler work rather than Windows-only capabilities.

## Later compiler follow-ups

A separate [retained compiler evidence packet](../binding-compiler-followups-2026-10-18/README.md) records 52 passing focused portable cases: 50 attached-assignment cases (including the detached-owner guard) and two nested converter generated-consumer compile-and-execute cases. The attached correction covers duplicate diagnostics with source coordinates, canonical aliases, distinct owner/property identities and application-owned ToolTip independence. Its two whole helper methods have 17/17 executable lines and 28/28 branches covered (100% each). The converter correction groups the conditional resource lookup before the interface cast; its changed executable line 472 has 1/1 line covered (100%) and zero branches (N/A). This changed-line gate does not claim >=98% coverage of the existing converter method.

The two converter cases check actual generated C# compilation with the installed SDK compiler, converter identity, initial `Collapsed` visibility and a source update to `Visible`, for both enclosing-root fallback and intermediate-scope shadowing. An earlier converter attempt failed during SDK discovery because the runtime's resolved installation root lacked an SDK link; it is retained as a setup failure, not a product regression or pre-fix failure reproduction. The retained SDK graph build reported zero warnings and errors before later external changes; no full post-merge graph build is claimed. These follow-ups do not alter the historical four-host receipts or earlier suite totals above and add no new Windows, X11 or Wayland behavior claim.

## Default conversion static Parse precedence

The later [default-conversion correction packet](default-parse/README.md) documents the forward custom-string Parse precedence correction and six new actual-binding cases. It retains the genuine WPF 10.0.13 source and MIT license with hashes. Its verification state is recorded separately; the historical test totals, coverage and four-host screenshots above do not validate this change.
