# FreezableCollection<T>

`System.Windows.FreezableCollection<T>` in PresentationCore provides typed and non-generic list access, collection/property notifications, and Freezable cloning and freezing for entries constrained to `DependencyObject`.

Mutations maintain per-slot ownership, including duplicate references, and propagate inheritance-context changes through retained entries. Notifications reject reentrant mutation even with one listener. The versioned value-type enumerator rejects subsequent movement after structural changes; `Current` retains its cached entry. The explicit `IList.Add` result follows the pinned WPF source's historical convention: the resulting Count (one-based), rather than the inserted zero-based index.

Mutable clones preserve ordinary `DependencyObject` identity. Freezable entries clone separately for each slot; duplicate source references therefore do not establish a shared cloned identity. Clone callbacks traverse a captured count by index, preserving the documented behavior when callbacks mutate the source. Ordinary dispatcher-affine dependency objects prevent default freezing. The implementation does not corrupt objects or bypass creation invariants to exercise unreachable branches.

The scoped [validation record](validation/freezable-collection-2026-10-17/README.md) retains exact public/protected metadata comparisons for the collection and nested enumerator, negative controls, behavioral cases, coverage, and actor identity/source receipts. This evidence establishes the described collection contract; it is not certification of all PresentationCore or Windows WPF behavior. Official source guidance, its MIT license, and byte hashes are retained in [Guidance](../validation/FreezableCollectionParityV1135/Guidance/README.md).
