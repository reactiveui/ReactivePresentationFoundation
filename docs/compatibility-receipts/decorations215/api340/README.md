# ItemCollection structural API baseline (api340)

This C# reflection fixture records native WPF and RPF ItemCollection before the actual base/interface migration. It is diagnostic evidence of missing parity, not a passing API acceptance fixture. The preceding runtime implementation is refresh339023af620db4656ca28673985e7a3fd327dec58f9.

Program.cs captures normalized base type, sorted interfaces, declared and effective inherited public/protected members, inherited statics, parameter names/ref directions/optional markers, visibility and virtual/final/abstract flags, visible constructor custom attributes, and explicit-interface target maps. It omits assembly identities/versions and inaccessible private/internal members. It does not exhaustively serialize named attribute arguments, raw default values, generic constraints or return/parameter annotations; future final API acceptance must cover those too. Duplicate getter/property records are intentional. The line diffs are evidence, not a numerical parity percentage.

Both native outputs are identical across net10/net11, as are both RPF outputs. SHA256 after UTF-8 LF normalization:

- Native:45CA7C9719BBE78C9166A356915899FA7BD6C8D7DFFB1D1C15730C0A7194A737.
- RPF:EFA844C19DDED4621FEB2208C0BCC816EE2707CE9E4249F988F96E3636D5226F.

The native-versus-RPF snapshots deliberately differ. native-vs-rpf-net10.diff.txt preserves full line differences. effective-members-net10.diff.txt compares effective member signatures without the declared/inherited label. Signatures and attributes remain visible in the full outputs.

## Reproduction

Copy this directory's Program.cs and native/Native.csproj plus rpf/Rpf.csproj to an isolated directory outside the repository, preserving their relative paths. The projects link the shared C# source and retain checkout-specific references to existing Release RPF assemblies. Repository-wide build props target RPF projects and are incompatible with this isolated native fixture; do not build it as a repository project or add analyzer suppressions. Build both copied projects with C:/Temp/rpf-dotnet-11-rc3/dotnet.exe. Run native net10 with the installed C:/Program Files/dotnet/dotnet.exe host and native net11 with the temporary11RC3 host; run RPF at the matching framework. No window is shown.

Parent replay used C:/Temp/rpf-api340-replay with the retained projects/shared source. Both projects built zero warnings/errors, all four executions succeeded, and per-implementation net10/net11 outputs matched byte-for-byte after LF normalization. Production projects were not rebuilt for this audit. Runtime TUnit/MTP evidence remains refresh339: PF6101 passing plus known host failure1/skip1 and Skia408 per target. No new runtime tests are claimed for a reflection baseline.

## Required migration

- Use the actual CollectionView base and private composed raw storage. Remove generic collection/read-only-list interfaces and the public generic enumerator/Move surface inherited from ObservableCollection.
- Match public/protected declarations and interface slots, including protected nongeneric GetEnumerator, protected RefreshOverride, public override NeedsRefresh, projected IndexOf/GetItemAt/PassesFilter, public Array CopyTo, Localizability attribute and native parameter names. Comparer and public Refresh remain inherited. Preserve implicit IList/ICollection public slots where native metadata is virtual-final, rather than retaining explicit bridge wrappers that leave the public methods nonvirtual.
- Add native ICollectionViewLiveShaping, IItemProperties and IWeakEventListener contracts. Retain canonical view delegation and stable shaping state; do not introduce fake generic APIs to avoid caller migration.
- Preserve separate raw local notifications versus projected/explicit owner notifications, callback reentrancy, relative-scope restoration, first exceptions, postoperation HasItems and all native339/338/337/336/335/source334 fixtures.

The coupling review found one additional production file: ItemsControl.RelativeSource.cs directly subscribes to the public ObservableCollection event. It must subscribe through INotifyCollectionChanged. Native CollectionView's event is protected. Owned migration paths now include this file plus ItemCollection.Storage.cs and ItemCollection.LiveShaping.cs.

Tests needing canonical caller migration include ComboBoxItemTests, ContentAndItemsTests, ItemContainerOccurrenceTests, ItemLogicalOwnershipTests, ItemsControlHasItemsTests, RelativeSourceNotificationTests and RelativeSourceTests. Source-backed ObservableCollection.Move must preserve positional identity coverage; do not substitute remove/add. Preserve local ownership assertions separately. Replace old ObservableCollection backing-field reflection with contract-level observation where possible. No other production/sample generic collection, Move or public-event coupling was found by this review; a real compiler build remains authoritative.

Inherited helpers reading an inert base projection require particular care. Do not leave inherited NeedsRefresh, Comparer, PassesFilter, GetItemAt or IndexOf silently answering from unrelated storage. Native cached-local-view semantics and property/currency order remain separate behavioral requirements; refresh339 diagnostics retain the native/RPF differences. The full WPF/API/native AOT goal remains incomplete.
