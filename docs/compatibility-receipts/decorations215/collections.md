# Implicit InlineCollection additions

The non-generic `IList.Add` path accepts strings and UIElement objects, creates the appropriate inline wrapper, and returns its insertion index. Typed additions share those workers. Failed child ownership assignment leaves the inserted empty wrapper, matching the pinned WPF source ordering. Insert and indexer assignment retain their existing type checks.

Validation on Linux, net10.0: strict PresentationFramework and Presentation test builds passed with zero warnings/errors. Nine new focused cases passed, covering implicit additions, returned indices, reentrancy, null/type checks, document scope and partial insertion on ownership failure.

Reference: [WPF source snapshot](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). The existing Collection<T> base and text-container event aggregation remain broader compatibility work; this receipt establishes only the tested insertion behavior.
