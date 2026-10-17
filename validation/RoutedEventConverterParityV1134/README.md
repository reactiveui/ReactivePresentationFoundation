# RoutedEventConverter parity harness

See the [consumer guide](../../docs/routed-event-converter.md) and [sealed evidence record](../../docs/validation/routed-event-converter-2026-10-17/README.md).

`GenuineCaller` compiles against official WindowsDesktop reference assemblies; `CallerHost` executes that unchanged caller against a physical candidate closure. `FocusedTests` adds TUnit checks, including the DependencyObject lookup boundary and ordinary CLR owner hierarchy. `Metadata` captures declared public/protected converter metadata and mutation controls. `Guidance` retains pinned upstream source, license and provenance.

The authoritative executable coverage selection is retained in the dated record as `scope/RoutedEventConverter.manifest.json`: the whole converter and the added internal lookup method. `[Ambient]` on `Style.TargetType` is non-executable metadata. The older `changed-lines.json` is a historical selection and its registry line numbers must not be used for the final coverage gate.

Recorded temporary paths must be replaced when reproducing. Use genuine reference assemblies for the caller build and a coherent six-module product closure for execution; the retained launcher receipts and project sources describe the measured invocation. Harness-only central package version and `HookType.Assembly` ambiguity fixes are included; earlier failures remain historical logs. No claim is made for native Windows runtime execution or whole-package parity.
