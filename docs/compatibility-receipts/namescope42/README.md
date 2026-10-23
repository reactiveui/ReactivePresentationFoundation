# NameScope dictionary contract receipt

Reference: `dotnet/wpf` commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, `src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/NameScope.cs`, checked alongside `WindowsBase/Resources/Strings.resx`.

This stage follows the canonical `HybridDictionary` backing store and its observable dictionary behaviors while retaining Reactive Presentation Foundation's name-change notification path and weak listener nodes:

- `Keys` and `Values` return `null` before storage allocation and mutable snapshots after allocation. The snapshots follow the same storage enumeration order as `NameScope` enumeration. `Clear` releases storage, so both return to `null`; removing the last mapping leaves allocated empty storage and returns empty snapshots.
- Generic and non-generic enumeration adapt `HybridDictionary` enumeration. Pair `Contains` checks only `item.Key`, and a null key throws `ArgumentException` for parameter `item` with WPF's `ReferenceIsNull` message. A null pair value is accepted by `Contains`.
- Pair `Add` checks a null key before a null value and reports `item.Key` or `item.Value` in WPF's exact message. String `Add` checks `key` before delegating to name registration, which reports `scopedElement` for a null value. Indexer assignment checks `key` and then `value` before registration.
- Pair `Remove` compares values by object reference and never calls `Equals`. Pair removal with a null value returns false when the key exists.
- `CopyTo` performs no argument validation while backing storage is unallocated. With storage allocated, it assigns each entry directly to the target array; native array assignment exceptions and partial writes are preserved.

The current implementation models WPF's backing type directly, so there is no intentional ordering or collection-contract gap for the inspected APIs. Cross-runtime ordering is inherited from each runtime's `HybridDictionary`, just as it is in WPF's source. Runtime-specific exception text for native array indexing remains supplied by the target runtime.

The previous private mapping revision guarded reentry from value equality callbacks. Canonical reference comparison never invokes those callbacks, so that revision is no longer needed. Weak listener traversal, callback exception handling, detach behavior, and committed-change notifications are retained.

The `Keys` and `Values` accessors each carry a narrow SST2306 suppression because
WPF's null collection result is an intentional API contract. Other analyzer
findings were corrected without suppressions. Both test projects build on this
Linux machine for net10.0 with zero warnings and errors. Focused dictionary,
name-binding, Style and Setter results are recorded in `tests.json`; these do
not establish whole-framework parity.
