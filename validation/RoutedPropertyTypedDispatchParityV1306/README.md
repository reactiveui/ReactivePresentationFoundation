# Routed property typed dispatch parity — v1306

Status: **scoped acceptance on frozen v1314; full metadata comparison FAIL**. All 5 focused tests passed; the unchanged caller compiled against Microsoft.WindowsDesktop.App.Ref 10.0.13 exited 0 against the guarded six-module candidate. This is not execution of the Microsoft WPF runtime.

The product override explicitly casts to `RoutedPropertyChangedEventHandler<T>` and invokes `handler(genericTarget, this)`, preserving cast/null/multicast/exception behavior. `Guidance/` retains the complete unchanged dotnet/wpf v10.0.0 source (class and delegate), MIT license, provenance and SHA-256 pins. The candidate delegate comes from `schema/wpf-events.json`.

`GenuineCaller` supplies the compiled protected subclass probe. `CallerHost` and `FocusedTests` reuse that unchanged caller. Observed cases cover both constructors, inherited state, integer/reference/nullable payloads, sender and argument identity, null target forwarding, multicast state/order, wrong delegate shape and closed generic type, null handler, and unwrapped handler exceptions. A registered typed event exercises `UIElement.AddHandler`, `RaiseEvent` and `RemoveHandler` on one element; multi-element routing is outside this result.

`CandidateDir` requires physical `PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core` and `System.Xaml` assemblies. Build guards reject missing assemblies; runtime guards record loaded paths and hashes. Shared frozen-actor, 1,053-source, strict-build and tool proof is linked from the [dated seal](../../docs/validation/routed-property-typed-dispatch-2026-10-17/README.md).

The full declared public/protected class metadata record includes constructors, methods/accessors, fields/events, visible nested headers, attributes, generic identities/constraints, parameter/return metadata, modifiers, implementation flags, effective nullability and declared virtual slot flags. MetadataLoadContext cannot provide `GetBaseDefinition`; the first extraction crashed, and the repaired extractor explicitly records that limitation instead of fabricated canonical base identities.

Final raw and semantic comparisons both **FAIL**. Semantic normalization removes only nullable-attribute encoding and retains effective nullability. All **197 actual leaf-mutation controls** reject changes. Final contract JSON differs only at `assembly`: official `PresentationFramework`, candidate `PresentationCore`. Existing class/delegate forwarders do not erase defining-assembly identity. Do not normalize ownership or claim full API-shape equality. Earlier v1310 second-attempt nullable/getter differences are retained as history; the final record fixes those differences.

`changed-lines.json` requires at least 98% changed-method lines and branches, with branch coverage N/A for zero instrumentation branches. Observed supplemental whole-class coverage is **11/11 lines (100%), 0 branches (N/A)**, including the override; no separate changed-method percentage is asserted.

Acceptance covers typed dispatch and declared payload metadata except ownership. See [the design note](../../docs/routed-property-typed-dispatch.md) and [archived receipts, metadata FAIL records and coverage](../../docs/validation/routed-property-typed-dispatch-2026-10-17/README.md).
