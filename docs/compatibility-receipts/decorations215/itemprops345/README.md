# ListCollectionView item metadata (itemprops345)

ListCollectionView now implements IItemProperties with the native public ItemProperties getter. Its implicit interface getter is public virtual-final in CLR metadata. CollectionView itself does not acquire that interface. ItemCollection's existing source-view delegation now forwards actual metadata; direct local items retain native null metadata.

Each successful read creates a fresh ReadOnlyCollection and fresh ItemPropertyInfo objects while retaining the actual descriptors returned by TypeDescriptor, ITypedList or ICustomTypeProvider. Metadata discovery never evaluates item property getters. ITypedList takes precedence, then a specific generic item type; object/custom-runtime-type sources need a representative item. Untyped unshaped lists sample their current source, including non-notifying mutations. Filtered/grouped views sample projected membership. Deferred representative-item discovery raises the native error, while declared typed metadata remains available.

The implementation uses a focused partial and explicit iteration rather than a LINQ allocation chain. No suppressions or package changes were added for this increment.

## Evidence

The shared C# native/RPF probe covers typed empty sources, null-only sources, mixed items, base versus derived generic types, primitives, custom/list/runtime descriptors, descriptor/collection identity, source mutations, filtered-empty views and deferral. All59 selected behavior rows match in order between native WPF and RPF on net10/net11. Row selection is explicit: prefixes CASE, ITEM, MUTATE, GETTER, ERROR, FILTERED and DEFERRED. Full outputs additionally retain broad CollectionView/ListCollectionView surface discovery; these intentionally differ on other missing APIs, particularly live shaping. The selected metadata comparison is not a whole-type API acceptance gate.

UTF-8 LF-normalized SHA256:

- Selected59 rows: `3011D275C70825CA95CF8A9CB9153778E25A1103C028D33675A0F401838B4D58` on both runtimes and implementations.
- Full native: `9555A22DA57845C52CA36A5131305B558414A4D82F181EACBCF43F73B08BF2E9` on both runtimes.
- Full RPF: `AB8A161772BE74BD2F66612F8188512F141C97EB21DE7714C09389A22C74B825` on both runtimes.
- Updated api341 support21 rows: `671CB1678A525BCED4CB67180D54FBA3DB3500F89F53B0DF1AC288C19ECCD9ED`; only four live-shaping support rows remain different from native. Those labels describe live capability flags, not ordinary CanFilter/CanSort.

Final Release presentation build on SDK11 RC3 with the existing portable props override has zero warnings/errors. Against merged TUnit1.76.28, each net10/net11 suite passes6,122 of6,124 tests, retaining only the known Windows symlink-privilege failure1 and native-dialog skip1. Eight new TUnit cases cover the metadata contract and owner forwarding. MTP found no missed coverage in ListCollectionView.ItemProperties.cs; the final Cobertura entry contains26/26 covered lines and reports branch-rate1. This does not prove every possible metadata provider or source shape.

Build log: C:/Temp/rpf-itemprops345-build10.log. Presentation TRX/Cobertura: C:/Temp/rpf-itemprops345-net10.0-results and C:/Temp/rpf-itemprops345-net11.0-results. This increment did not rerun Skia; api344's408 passing cases per runtime remain prior evidence.

## Reproduction and remaining work

Copy this fixture's Program.cs and native/Native.csproj plus rpf/Rpf.csproj to an isolated directory outside repository build props, preserving relative paths. Build both copied projects with C:/Temp/rpf-dotnet-11-rc3/dotnet.exe. Run native net10 with C:/Program Files/dotnet/dotnet.exe and native net11 with the temporary host; run RPF at each matching framework. RPF references checkout-specific current Release DLLs and must be rebuilt after production changes. No window is shown.

The initial native probe was produced by a bounded Terra Ultra worker and independently extended/replayed by the parent. Worker and orchestration session are closed. Native comparison caught two important distinctions before acceptance: filtered-empty untyped views have no representative metadata, and unshaped non-notifying sources must be sampled anew rather than using a stale projection snapshot.

Real live sorting/filtering/grouping, complete annotation metadata comparison, cached-local-view notification/currency behavior and broader WPF/nativeAOT parity remain incomplete. Unshaped non-notifying source behavior outside metadata discovery still needs its own parity audit. This work item remains partial.
