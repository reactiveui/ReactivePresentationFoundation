# Canonical ItemCollection migration (api343)

ItemCollection now derives from CollectionView and composes its raw storage instead of inheriting ObservableCollection. Its public/protected declared signatures, base and interface set match the native api340 inventory. Public IList/ICollection mutations retain native implicit virtual-final slots and parameter names; enumeration and RefreshOverride use the native protected overrides. Culture and public Refresh are inherited. Localizability, live-shaping wrapper contracts, item-property delegation and the legacy weak-listener entry point are present.

Raw mutation publication remains separate from projected view publication. ItemsControl and relative-source callers subscribe through INotifyCollectionChanged. Tests keep source Move occurrence identity and direct logical ownership scenarios. Native direct-item editing is unsupported; existing transaction assertions now use a real editable source view. The local synchronization identity is a stable plain object, and uninitialized SyncRoot still raises the native NullReferenceException. Array CopyTo preserves native cold-storage guards and typed-array exceptions.

The user explicitly authorized narrowly documented analyzer overrides to preserve WPF's exact parameter names. CA1725 is suppressed only on Add, Contains, Insert, Remove and RemoveAt; SST1318 only on Add and Contains. No project-wide analyzer override was added. Other diagnostics were corrected in code. Native Culture starts null and changes by reference without forcing Refresh; item and group comparison paths use CurrentCulture when constructing comparers while preserving null for culture-aware callbacks.

## Validation

Final Release presentation and Skia test builds have zero warnings/errors for net10/net11, using the existing portable props override and SDK11 RC3. Per runtime:

- Presentation: 6,114 passed of 6,116 total; one retained host failure in FileDialogTests.SymbolicLinksRespectDereferenceOption (Windows symlink privilege absent) and one retained native-dialog skip.
- Skia: 408 passed, zero failures.
- Thirteen additional presentation cases cover base/interfaces/slots, synchronization/weak listener, local editing rejection, culture and actual capable-view live-shaping delegation, including unset-culture numeric/group sorting.
- TUnit assertions only. MTP inspected final Cobertura: CopyTo 12/14 lines, 80% branches; live-shaping file has 21 missed lines and 11 partially covered branch sites. This is not full behavioral coverage.

Retained logs: `C:/Temp/rpf-api341-build11.log`, `C:/Temp/rpf-api341-skia-final-build.log`, presentation TRX/Cobertura directories `C:/Temp/rpf-api341-accepted-net10.0-results` and `C:/Temp/rpf-api341-accepted-net11.0-results`, and Skia TRX directories `C:/Temp/rpf-api341-skia-net10.0-results` and `C:/Temp/rpf-api341-skia-net11.0-results`.

The original api340 and api341 C# fixtures were rebuilt in isolated directories against current Release assemblies. The two runtime outputs match per fixture after UTF-8 LF normalization:

- Structural API: `F7FC60B8EB7344528CBC7752268CDD01994131386C6AACC64BA81EAC7A9F634A`.
- CopyTo nine rows: `A41A269BDD079A6F0C599934E6E2B834AB315186512C3EC364F8BEC96A89D32C`, exactly native on both runtimes.
- Support 21 rows: `387F28248EAD34DA72FF3D72EA47A2F5D26F58FF36F4E1FDF657ABACE611E58F`, deliberately still different from native where underlying ListCollectionView lacks live shaping and item metadata.

Currency335, presence336, unset337, reentrant338, refresh339 clean and refresh339 failure C# controls were rebuilt against the migration; their outputs match their retained native snapshots on both runtimes. The earlier broader refresh339 diagnostic still records unresolved cached-local-view/property/currency ordering behavior; these passing controls do not supersede that evidence.

To reproduce, follow api340's isolated project instructions for structural output. For api341 support/copy, copy each Program.cs to an isolated parent directory with a child rpf/Rpf.csproj copied from api340; that project links ../Program.cs and references checkout Release assemblies. Build before running; do not treat stale copied DLLs as evidence. These console controls show no window.

## Remaining contract work

This is an incremental migration, not full WPF parity. The inherited CollectionView signatures still name OnPropertyChanged's parameter args rather than native e, and SetCurrent's third parameter newCount rather than native count. RPF's additional protected IsRefreshDeferred property is additive. Compiler annotation metadata still needs final comparison against the supplementary api342 audit.

Underlying ListCollectionView needs real live sorting/filtering/grouping and item-property metadata. The wrapper delegates to an actually capable view; it does not advertise fabricated support on ListCollectionView. Cached local views, broader notification/reentrancy order and full native AOT/WPF acceptance remain open. The active work item must remain partial.
