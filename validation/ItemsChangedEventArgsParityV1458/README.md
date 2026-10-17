# ItemsChangedEventArgs parity fixture

This fixture targets `System.Windows.Controls.Primitives.ItemsChangedEventArgs` and `ItemsChangedEventHandler`, physically owned by `PresentationFramework`. It is configured for .NET 10.0.13 with runtime roll-forward disabled. Accepted verification is recorded below.

## Inputs and actors

- `GenuineCaller` compiles `ItemsChangedEventArgsReferenceCaller` against genuine WindowsDesktop 10.0.13 reference assemblies supplied through `OfficialReferenceDirectory`. Its project requires a reference directory containing `PresentationFramework.dll`.
- `CallerHost` executes that caller against the candidate closure. `ClosureGuard` checks physical assembly ownership and records assembly hashes.
- `FocusedTests` exposes six TUnit test methods: `PhysicalClosure`, `Metadata`, `Payloads`, `Copies`, `DelegateIdentity`, and `DelegateMulticast`. The five contract methods are shared with `GenuineCaller`.

## Contract coverage

Metadata checks require a public, unsealed `EventArgs` subclass with no public constructors, exactly two internal constructors, the expected constructor parameter names, and five public getter-only properties. Delegate checks require a sealed `MulticastDelegate` subclass in the same assembly and the exact `void (object sender, ItemsChangedEventArgs e)` invocation signature.

Payload checks exercise every defined `NotifyCollectionChangedAction` plus undefined values `-1` and `int.MaxValue`. Both counts independently range over `int.MinValue`, `-1`, `0`, `1`, and `int.MaxValue`, and both internal constructor forms are invoked through reflection. Each action and constructor form therefore uses 25 count-pair loop iterations; these are not 25 separate TUnit test cases. Checks require verbatim action and count retention, preservation of extreme position components, and either the explicit old position or the exact four-parameter-constructor sentinel `GeneratorPosition(-1, 0)`.

Copy checks mutate constructor input structs and getter-returned structs, requiring the stored position snapshots to remain unchanged. They also check that separately constructed event arguments retain independent payloads.

Delegate checks require sender and argument reference identity, null argument pass-through, multicast ordering, removal, exact exception propagation, and suppression of later subscribers after a handler throws.

## Interpretation and limits

Accepted verification on 2026-10-17 recorded 6/6 focused TUnit tests passing, with zero failures or skips, and successful execution of the unchanged genuine-WindowsDesktop-10.0.13-reference-compiled caller against the physical candidate closure on .NET 10.0.13. Whole selected source-file coverage passed: 14/14 executable lines (100%) and 0/0 branches (no reported branches). All declared public/protected metadata matched the genuine reference contract with raw equality, including nullable encodings. The metadata comparer rejected these leaf mutations: ItemsChangedEventArgs: 214; ItemsChangedEventHandler: 159. These mutation counts are metadata-comparer probes, not runtime tests. See the [retained evidence dossier](../../docs/validation/generator-routed-contracts-2026-10-17/README.md).

The strict `framework-fourth.log` build completed with zero warnings and zero errors. PDB identity and source-checksum review passed for all six closure modules and all 1,074 PDB documents. This acceptance is bounded to the retained .NET 10 candidate and actual .NET 10.0.13 runtime; it does not establish other target frameworks or Windows WPF runtime behavior.

The implementation stores its payload in five private readonly fields. The fixture's property and copy checks exercise the observable immutable payload contract; they do not independently prove field modifiers.

The fixture covers the standalone event-data class and delegate. It does not establish `ItemsControl` integration, an item-container generation engine, collection-to-position mapping, virtualization, layout, rendering, or native platform behavior. See the [public contract guide](../../docs/items-changed-event-args.md) for consumer-facing behavior.
