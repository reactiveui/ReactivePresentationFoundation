# Transform collection compatibility

The collection lifecycle follows `dotnet/wpf` v10.0.13, commit
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`,
`PresentationCore/System/Windows/Media/Generated/TransformCollection.cs`.
Implementation and focused tests use C#.

`TransformCollection` participates in Freezable ownership: mutations attach and
detach children, raise collection change notifications, and propagate changes
from retained children. Structural edits update enumeration versions. Reads and
writes enforce dispatcher and frozen-object access rules. Freezing checks and
freezes every child; an animated child prevents freezing. Clone modes select
base values, current values, or frozen child copies according to the corresponding
Freezable operation.

The public parameter names and nullable metadata follow the WPF reference.
The enumerator is a mutable value type with explicit `IDisposable.Dispose`.
Typed and untyped collection operations retain their separate validation paths.
The insertion index returned through `IList.Add` is captured before public change
callbacks can alter the collection.

This is a source-derived scoped contract. It does not establish complete WPF
API or native rendering parity. Validation evidence is recorded separately once
the implementation has been built and exercised on Linux.

Local Linux validation on 23 October 2026 passed 49 selected cases. Strict
product compilation and the final test-project build completed without analyzer
errors; the final build reports zero warnings or errors. Declared accessible
symbols (including explicit interfaces and selected readonly metadata) and
top-level reference annotations match the pinned reference for the collection
and enumerator. The nullable caller compiles against both implementations with
warnings treated as errors. These audits exclude recursive annotations, most
custom attributes, assembly identity and native runtime equivalence.
See the [validation receipts](validation/transform-collection-2026-10-23/tests.json).

Negative constructor capacity creates an empty collection, following WPF's
frugal storage capacity behavior. This differs from `List<T>`'s constructor.
