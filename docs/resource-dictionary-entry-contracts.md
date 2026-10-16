# Resource dictionary collection contracts

RPF restores the canonical WPF collection signatures on `ResourceDictionary`, including nongeneric dictionary dispatch and stable local snapshots. The implementation was built and tested over the published layout foundation at `e1cd7bb6`. This is a bounded compatibility repair: one pre-existing indexer reflection nullability discrepancy remains documented below.

The target surface is `IDictionary`, `ICollection` and `IEnumerable`, including `ICollection Keys` and `Values`, `void Remove(object)`, `IDictionaryEnumerator GetEnumerator()`, `Contains(object)`, `IsFixedSize`, and `CopyTo(DictionaryEntry[], int)`. Generic collection functionality remains available through explicit interfaces. This slice does not complete `ResourceDictionary`: initialization, URI context, namescope and other resource-system contracts remain separate work.

## Storage and lookup

Both interfaces share the existing resource storage. Null values remain present entries. `Contains(key)` checks local and merged dictionaries without invoking `OnGettingValue`; resolving a value still invokes the winning dictionary's existing hook and preserves its cache permission.

`Count`, keys, values, enumeration and copying expose raw local entries, excluding merged resources and avoiding value hooks. Keys, values and iterators capture snapshots; subsequent mutation does not rewrite them. An iterator retains its captured keys and values, but does not retain the source dictionary directly or hold its lock while callers iterate. Payloads can themselves retain other objects, including the dictionary. Snapshot behavior is an RPF policy pending native WPF comparison.

Typed `CopyTo` fills a zero-based `DictionaryEntry[]` directly under the existing storage gate. The collection interface also accepts compatible arrays such as `object[]`, boxing each `DictionaryEntry`. Invalid rank, nonzero lower bounds, incompatible element types, insufficient capacity and invalid indices are rejected. Generic pair copying remains available through its interface. No intermediate copy snapshot or new dictionary field is introduced.

Removal affects local storage, preserves merged fallback, and uses the existing dynamic resource invalidation path. Generic removal returns whether a local entry was removed; canonical removal returns `void`. Mutation notifications run after the dictionary releases its own internal storage lock. This does not promise that a caller holding an external `SyncRoot` lock releases that lock before notifications. Existing key hash/equality callbacks inside dictionary operations retain their existing behavior.

`ICollection.SyncRoot` returns the existing storage gate. `IsSynchronized` is false: individual operations use storage locking, but compound operations and application overrides are not certified thread safe. Error ordering, snapshot invalidation policy and native platform behavior require later verification. Nullable-oblivious public signatures admit ordinary WPF source; they do not make invalid null keys or arrays valid runtime inputs.

## Migrating older RPF-specific calls

Ordinary WPF source uses the canonical entry points without changes. Earlier RPF releases exposed conflicting public generic return types and a Boolean `Remove`. Those RPF-specific binaries require rebuilding when these signatures change. Use the explicit generic view when a Boolean removal result or typed iteration is useful:

```csharp
IDictionary<object, object> generic = resources;
bool removed = generic.Remove("Accent");
ICollection<object> keys = generic.Keys;
foreach (KeyValuePair<object, object> entry in generic)
{
    // Typed iteration avoids boxing DictionaryEntry.Current.
}
```

Generic pair operations use `ICollection<KeyValuePair<object, object>>`. Keeping those overloads explicit allows canonical WPF overload resolution, including `KeyValuePair` resource keys and `CopyTo(null, 0)`. Existing RPF `TryGetValue` remains an optional extension for one-pass lookup.

## Local validation

Admission was recorded before implementation against published 2432 products and unchanged current resource source at 9f3e4c3d. One physical caller compiled against pinned Microsoft WPF public references with zero warnings/errors; its portable RPF SDK build exposed 15 errors. A separate nullable forwarding caller compiled against genuine references and exposed 14 SDK errors. The unchanged genuine binary returned 31 for healthy lookup and reported four missing canonical signatures through the actual compatibility host with private framework ownership verified.

The current normal library and fresh Presentation test builds passed with zero warnings and errors. All 2,215 tests passed: 381 retained WindowsBase tests, 1,670 freshly compiled Presentation tests (including ten collection cases), and 164 retained Skia tests. An initial test build found one repeated-literal naming diagnostic; only a test constant changed. The first runtime stage omitted three existing rich-document fixtures and reported four failures. Staging the exact fixture bytes and replaying the same test binary produced the complete 1,670-pass result. Both setup failures remain in the evidence.

The unchanged genuine caller passes all five entries through the actual compatibility host, with private framework paths and hashes verified. The same caller measures construction at 256 B and warm lookup at 0 B before and after the repair, with an escaping allocation positive control at 4,120 B. Newly admitted typed copy, contains and warmed insert/remove paths allocate 0 B per operation; a one-entry keys or values snapshot allocates 32 B, and a one-entry enumerator plus its snapshot allocates 72 B. Those new signatures were unavailable before. Nongeneric `Current` and copying entries to `object[]` box values. Elapsed time is diagnostic; native WPF speed, Windows and macOS runtime behavior are not certified by these Linux observations.

The integration reviewer independently rebuilt both unchanged actual SDK projects over the current layout baseline and repaired products: public errors drop from 15 to zero, and nullable forwarding errors from 14 to zero, with zero warnings. All five genuine and five newly compiled SDK entries return 31 through the actual compatibility host with current private owner hashes verified. These independent [SDK and runtime receipts](validation/resource-dictionary-entry-contracts/root-independent/README.md) remain separate from the worker's historical admission.

Twelve selected canonical callable contracts match public WPF references for flags, parameter names, defaults, effective recursive nullability and semantic attributes. Nine use additional compiler `NullableContext(0)` carriers, retained in the raw records. Five of six selected property views match. The `Item` index parameter still reports `NotNull` through `PropertyInfo.GetIndexParameters()`, while genuine public references report `Unknown`. This is unchanged from the before implementation; the repaired getter/setter parameter contracts and property return are `Unknown`. A diagnostic using actual private RPF assemblies and real runtime reflection confirms the distinction. This reflection view remains API-parity work; it is not silently excluded or treated as fully conformant. All eight dictionary fields retain their existing shape, raw attributes and effective annotations.

The [C# callers](../validation/ResourceDictionaryEntries/README.md) retain the same physical source across genuine-reference and actual SDK projects. Tests cover mutable interface dispatch, raw snapshots, copy validation, actual dynamic resources, bounded foreign-thread removal and iterator ownership. See the [guarded current evidence](validation/resource-dictionary-entry-contracts/README.md) for scope, failures and reproduction tools.
