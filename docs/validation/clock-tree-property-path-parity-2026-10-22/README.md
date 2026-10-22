# Clock-tree and PropertyPath compatibility — 22 October 2026

This delivery adds seven public WPF types: TimelineCollection and its nested Enumerator, TimelineGroup, ParallelTimeline, ClockGroup, ClockCollection and PropertyPathConverter. It repairs the existing Clock.Parent and PropertyPath surfaces. All implementation and tests use C#; SDK/settings-only migration remains unchanged.

## Declaration comparison

The selected cohort contains those seven new types, the repaired Clock and PropertyPath, and the existing SlipBehavior enum. All ten have matching declared symbol contracts under the saved comparison. The class audit covers eight classes with zero class/interface differences, missing or extra accessible method declarations, or method-contract mismatches.

The supplementary [C# probe](SurfaceAudit.cs) includes accessible methods, fields, properties and events, plus explicit-interface implementation declarations. It checks parameter names, params/default projections, readonly method projections, enum underlying types and values, and nested enumerator methods. All ten reports have empty difference arrays. Custom attributes beyond those projections, recursive nullable annotations, physical assembly identity/forwarding and complete runtime behavior are excluded.

The reference target is Microsoft.WindowsDesktop.App.Ref 10.0.13. Candidate outputs are PresentationCore, WindowsBase, System.Xaml and PresentationFramework; fifty reference assemblies are supplied to the metadata tools. Saved candidate/reference hashes identify the actual inspected files. The probe takes the .NET framework-reference directory, candidate-path list and reference-path list as arguments. Neither implementation is executed by the probe.

## Linux checks

The integrated net10.0 production/test build passes with zero warnings and errors on SDK 11.0.100-rc.2.26504.105. The six focused class selections pass 38 tests: five clock-tree, two clock-collection, three timeline-collection, three parallel-timeline, six PropertyPath and nineteen animation-foundation tests. These include twenty new tests and eighteen existing foundation cases.

Broader selections pass 345 binding, 234 animation and 177 keyframe tests. These overlap the focused cases and one another; do not sum them as unique tests. Saved text receipts record every selection and the build.

Tests cover immutable snapshots, child ownership and copies, duplicate references, versioned enumeration, owner-based clock-view equality, generic/nongeneric enumeration differences, parent pause/seek/reverse/stop/removal, clipping, natural durations, callback failure isolation, managed media metadata propagation and seek fencing. PropertyPath tests cover constructors, retained mutation state, contextual conversion, exceptions, escaping and culture behavior.

## Limits and lessons

Clock trees use parent iteration time and one root scheduler entry. Runtime descendants are built after constructors finish, avoiding publication of half-constructed objects. Explicit seeks/begins reach media discontinuity hooks; duration metadata refreshes ancestors before tree timing publication. Native synchronized media slipping and complete WPF event-order equivalence remain open.

PropertyPath provides the canonical public shape and bounded static parsing/conversion. Complete WPF tree-context resolution, dynamic accessor/indexer cases and complex binding traversal remain open. macOS/native execution, package consumption and arbitrary prebuilt WPF-library binding are not certified by these checks. Full WPF parity and the frozen inventory totals remain separate.

See [clock trees](../../clock-trees.md), [timeline collections](../../timeline-collections.md), [PropertyPath](../../property-path-contracts.md), the [implementation guide](../../animation-implementation-guide.md) and the [worklist](../../api-parity-worklist.md). Local feature commits are `cc4a9bff`, `0d322627`, `fdfa2452`, `37e0b176` and `9c802bf4`.
