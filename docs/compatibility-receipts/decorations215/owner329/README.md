# Items ownership and source transitions (owner329)

This increment adds the native public static ItemsControl.GetItemsOwner(DependencyObject) and protected virtual OnItemsSourceChanged(IEnumerable, IEnumerable) declarations, including oblivious nullable metadata. Owner discovery uses actual template provenance or a registered composed generator; arbitrary logical/visual ancestry does not confer ownership.

Local dependency-object items now enter the ItemsControl logical tree before collection publication. Initialization observes committed membership and the owning parent. Duplicate/foreign ownership rejects before insertion. Failed insertion rolls back, while failed replacement preserves the native old slot and the new child's logical-only parent. Source objects stay outside the logical tree. Self-parent rejection and explicit ComboBox container preparation follow the captured native controls.

ItemsSource uses FrameworkPropertyMetadata and applies the view before the protected hook. Its wrapper reports the applied source: a rejected source may remain as the raw dependency-property value while the wrapper stays null. Repeating that same raw source is a native no-op until a real value transition. Nonempty local items reject source mode.

Actual composed coordinators register their host owner and connect a null-logical-parent collection before preparing containers. Public child writes then reject with the native message; generator writes use internal collection operations. Cached manual collections and disabled host ownership remain separately observable. Tab header coordination starts lazily after construction.

## Native comparison

Same C# source was built against Windows WPF and RPF on net10.0 and net11.0. Each program's four outputs are identical; hashes describe original CRLF UTF-8 files before Git normalization.

| Program | Rows | SHA256 |
| --- | ---: | --- |
| owner | 12 | E32F822660927D4F13653732EC4173C8AF7B158CB6F2E0595D2B07D2DDEDE140 |
| validation | 12 | 634ED8F2423898616D5D843A4AEB375EB53B68862D6F1A7F25C9C3FC583835BF |

The owner program covers declaration, null/nonpanel arguments, standalone/logical-only panels, direct/nested template provenance and foreign-thread access. Validation covers early ownership rejection, self-parenting, Tab failure recovery, explicit ComboBox preparation, source metadata/hook declarations, rejected-source retry and failed replacement state.

The model-notifications folder is native-only diagnostic evidence. Its notification order remains different in RPF; it is not a passing comparison. Native probes do not show desktop windows. Replay native and RPF projects with separate output/intermediate paths. Rpf.csproj records absolute scratch checkout references that must be adjusted elsewhere.

## Verified tests

SDK 11.0.100-rc.3.26522.148, Release, each actual target rebuilt. Builds use `-m:1 -p:CustomAfterMicrosoftCommonProps=C:/Temp/rpf-owner329-portable-after.props`; the checked-in portable-after.props retains the nearest source/test Directory.Build.props and sets portable platform targets to net10.0;net11.0. MSBuild TargetFramework/TargetFrameworks properties were inspected before execution. Each test DLL runs with `--coverage --coverage-output-format cobertura --report-trx --results-directory <directory>`.

| Suite | net10.0 | net11.0 |
| --- | --- | --- |
| Presentation | 6049 passed, 1 failed, 1 skipped | 6049 passed, 1 failed, 1 skipped |
| WindowsBase | 1094 passed | 1094 passed |
| Media | 119 passed | 119 passed |
| Platform | 120 passed | 120 passed |
| Wpf.Skia | 408 passed | 408 passed |
| Sdk | 855 passed | 855 passed |
| Linux.AtSpi | 42 passed, 4 skipped | 42 passed, 4 skipped |

All seven module builds report zero warnings/errors. Presentation retains SymbolicLinksRespectDereferenceOption's Windows symlink privilege failure and the expected native-dialog skip. Linux D-Bus tests skip on Windows. Twenty new TUnit cases pass per target. Existing failure/ownership scenarios were retained and adjusted to native early rejection; the occurrence-reset scenario uses an external source from the start rather than illegally switching nonempty direct items into source mode.

Logs, TRX and Cobertura remain under C:/Temp/rpf-owner329-*-verified-*. MTP inspected the current Presentation net10 coverage: ItemsControl.ItemsHost has one missed line and one partial branch; Panel.ItemsHost four missed lines and two partial branches; ItemCollection 63 missed lines and 26 partial branches. This is not full coverage.

An earlier root-only DirectoryBuildPropsPath override bypassed nearest source/test props, built net10 only and executed stale net11 DLLs. Those SDK CS1701 failures and older cross-module net11 counts are superseded by the fresh matrix above. No production workaround or test suppression was added for stale output. The collection326 receipt records the historical correction.

## Remaining work

- Full native generator lifecycle: direct ControlTemplate panel realization, ItemsPanelTemplate/public ItemContainerGenerator, ItemsPresenter provenance beyond current Control-only storage, streaming add-before-prepare ordering, reenable regeneration and retiring grouped-host cleanup.
- Native ItemCollection base class/interfaces and notification order; source binding-to-null mode; remaining ItemsControl wrapper attributes/nullability.
- Native node-first tree-change walks, exception continuation and unattached layout initialization.
- Wider API, metadata, template, resource, platform and native AOT cohorts. This scoped increment does not establish complete WPF parity.
