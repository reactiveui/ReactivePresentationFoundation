# Routed property typed dispatch parity — v1306

Status: **prepared and unexecuted**. Source and harness were reviewed statically. No build, test execution, metadata extraction/comparison, or coverage collection has been performed for this slice; no runtime or full API parity is claimed. Builds, tests, and git operations are outside this preparation authorization.

The bounded product change is the protected `RoutedPropertyChangedEventArgs<T>.InvokeEventHandler(Delegate, object)` override in `src/RPF.PresentationCore/RoutedPropertyChangedEventArgs.cs`. It preserves the canonical explicit cast to `RoutedPropertyChangedEventHandler<T>` followed by `handler(genericTarget, this)`. There is no dynamic invocation or exception wrapping. Existing constructors, values, delegate generation, assembly ownership, and forwarders remain outside this change.

`Guidance/` retains the complete unchanged dotnet/wpf v10.0.0 source file and MIT license, source provenance, and SHA-256 pins. The canonical file contains both the class and delegate; the candidate delegate already comes from `schema/wpf-events.json`. Official compiler/metadata inputs remain Microsoft.WindowsDesktop.App.Ref **10.0.13**, `ref/net10.0`; this does not assert execution of the Microsoft WPF runtime.

## Prepared behavioral checks

`GenuineCaller` compiles the caller once against the official SDK references. `CallerHost` and `FocusedTests` reuse that unchanged compiled caller against the candidate physical closure. The protected `Probe<T>` subclass is part of the official-reference caller, so direct dispatch exercises the protected override through compiled inheritance.

The prepared cases cover:

- Both constructors, old/new values, event identity, inherited source/original-source state, and `Handled`.
- Integer, object-reference, and nullable string values; sender and event-argument identity; null target forwarding without synthesizing source state.
- Multicast order and shared `Handled` state; wrong delegate shape and wrong closed generic delegate producing `InvalidCastException`; null handler producing `NullReferenceException`.
- The original handler exception propagating by identity, with later multicast handlers skipped.
- Actual `UIElement.AddHandler`, `RaiseEvent`, and `RemoveHandler` dispatch with a registered typed routed event, source identity, and handled-state checks.

These are prepared assertions, not observed results. The real dispatch case uses one `UIElement`; it does not establish multi-element route behavior.

`CandidateDir` must contain all six physical candidate assemblies: `PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, and `System.Xaml`. Build targets reject missing assemblies and copy the closure. The runtime closure guard checks loaded paths and emits SHA-256 hashes. These guards have not been executed.

## Metadata and coverage requirements

`Metadata` prepares full declared public/protected class-contract extraction, including constructors, methods, property accessors, fields, events, visible nested-type headers, attributes, generic constraints/identities, parameter and return metadata, modifiers, implementation flags, virtual base definitions, and effective nullability. It records source path/hash and MVID separately from the compared contract. Generic parameters retain position/name (`!0:T`, or `!!` for method parameters), and constructed generic signatures retain their arguments.

The comparator reports raw and normalized equality. Its only normalization removes `NullableAttribute`/`NullableContextAttribute` encoding; effective read/write, element, and generic-argument nullability remains compared. Nullable differences must remain visible and must not be reported as accepted parity. Controls prepare whitespace equivalence plus rejection of added protected members, changed effective nullability, implementation flags, parameter names, and return types. The comparator also mutates every contract leaf to check rejection. Extraction and controls are unexecuted.

The official class is owned by `PresentationFramework`; the existing candidate class is located in `PresentationCore`, with existing `PresentationFramework` forwarders for the class and delegate. This bounded slice retains that arrangement. Extracting through a forwarder resolves the actual owner, so the contract assembly identity remains different. **Do not normalize assembly identity or claim full metadata parity.** A future verification must retain and report this ownership difference alongside any nullable differences.

`changed-lines.json` requires **at least 98% changed-method line coverage and at least 98% changed-method branch coverage** for the new override. Report branch coverage as N/A if instrumentation reports no branches; never invent a denominator. Constructor/getter/generic-instantiation and real-dispatch coverage supplements the changed-method result and must be reported separately. No coverage threshold has been achieved or claimed.

See [the design note](../../docs/routed-property-typed-dispatch.md) for scope and remaining verification.
