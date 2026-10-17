# GeneratorPosition parity fixture

This fixture targets the public value contract of `System.Windows.Controls.Primitives.GeneratorPosition`, physically owned by `PresentationFramework`. It is configured for .NET 10.0.13 with runtime roll-forward disabled. Accepted verification is recorded below.

## Inputs and actors

- `Guidance/IItemContainerGenerator.cs.txt` retains WPF source guidance, including the position struct and its surrounding usage conventions. Its accompanying license is retained in `Guidance/LICENSE.TXT`.
- `Metadata` invokes the shared `FullMetadata` observer from `GenericRoutedPropertyOwnershipParityV1340`. It is intended for comparison of the genuine reference contract and candidate metadata.
- `GenuineCaller` compiles `GeneratorPositionReferenceCaller` against genuine WindowsDesktop 10.0.13 reference assemblies supplied through `OfficialReferenceDirectory`. Its project requires a reference directory containing `PresentationFramework.dll`.
- `CallerHost` invokes that caller against the candidate closure. `ClosureGuard` requires physical copies of `PresentationFramework`, `PresentationCore`, `WindowsBase`, `RPF.WindowsBase`, `RPF.Core`, and `System.Xaml` beside the executable, verifies each loaded assembly's path, and prints their SHA-256 hashes.
- `FocusedTests` exposes four TUnit test methods: `PhysicalClosure`, `ConstructionAndMutation`, `BoundariesAndEquality`, and `InvariantFormatting`. The runtime contract methods are shared with `GenuineCaller`.

## Contract coverage

Construction checks default zero state, named constructor parameters `index` and `offset`, physical assembly ownership, independent mutation, value copies, boxed snapshots, and array-element mutation.

Boundary checks use `int.MinValue`, `-1`, `0`, `1`, and `int.MaxValue` for each component. The resulting 25 positions are compared against all 25 positions, giving 625 position pairs inside the runtime method's loops. Those pairs are not separate TUnit test cases. Checks cover unrestricted integer retention, both equality operators, boxed equality, null and wrong-type rejection, setter retention, unchecked additive hashing including overflow, and a hash collision between unequal positions.

Formatting checks use `en-US`, `fr-FR`, `ar-SA`, and `tr-TR` cultures with a customized negative sign. They require invariant output with exact punctuation and spacing for negative, zero, and integer-boundary values, then restore the previous current and UI cultures.

## Interpretation and limits

Accepted verification on 2026-10-17 recorded 4/4 focused TUnit tests passing, with zero failures or skips, and successful execution of the unchanged genuine-WindowsDesktop-10.0.13-reference-compiled caller against the physical candidate closure on .NET 10.0.13. Whole selected source-file coverage passed: 12/12 executable lines (100%) and 6/6 branches (100%). All declared public/protected metadata matched the genuine reference contract with raw equality, including nullable encodings. The metadata comparer rejected these leaf mutations: GeneratorPosition: 369. These mutation counts are metadata-comparer probes, not runtime tests. See the [retained evidence dossier](../../docs/validation/generator-routed-contracts-2026-10-17/README.md).

The strict `framework-fourth.log` build completed with zero warnings and zero errors. PDB identity and source-checksum review passed for all six closure modules and all 1,074 PDB documents. This acceptance is bounded to the retained .NET 10 candidate and actual .NET 10.0.13 runtime; it does not establish other target frameworks or Windows WPF runtime behavior.

The fixture covers the two-integer mutable value contract. It does not exercise an item-generation engine, generator mapping APIs, virtualization, layout, rendering, or native platform behavior. See the [public contract guide](../../docs/generator-position.md) for consumer-facing behavior.
