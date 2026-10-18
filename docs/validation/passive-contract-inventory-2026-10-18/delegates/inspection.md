# Delegate candidate scan v3542

Result: **zero admissible new delegates** in PresentationCore, PresentationFramework and ReachFramework. No product drop-in files are proposed. This avoids adding duplicate APIs or inventing payload classes.

Pinned genuine source: `/tmp/genuine-wpf-csharp-v3109/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d` (WPF 10.0.13 task-provided pin). Full genuine REF files and MIT license are retained under Guidance; SHA256SUMS hashes the exact retained bytes. `genuine-delegates.txt` records all 101 public delegate declarations with original absolute REF coordinates. These are source-inspection findings, not managed execution evidence.

`missing-payload-blocked.txt` records 55 missing sender/typed-event-args delegates. Each corresponding payload lacks a class/struct definition in actual src/schema/templates. None is eligible under the existing-dependency-only requirement. This includes HwndDpiChangedEventHandler (HwndDpiChangedEventArgs absent), ReturnEventHandler<T> (ReturnEventArgs<T> absent), and every missing Reach serialization handler (serialization args absent). No UIA candidate is proposed.

The requested RoutedPropertyChangedEventHandler<T> is already present: schema/wpf-events.json:95 defines its canonical PresentationFramework owner, generic T and oblivious nullable declaration. src/RPF.PresentationFramework/RoutedPropertyChangedEventArgs.cs:10 supplies its real generic payload, and :48 consumes that delegate. src/RPF.PresentationCore/TypeForwarders.RoutedPropertyChanged.cs:10 forwards the same canonical delegate. Adding a second declaration would duplicate the generated API.

All other REF callback forms were checked individually:

- HwndSourceHook: schema/browser-core-api.cs.template:31.
- HitTestFilterCallback: src/RPF.PresentationCore/HitTestFilterCallback.cs:9.
- HitTestResultCallback: src/RPF.PresentationCore/HitTestResultCallback.cs:9.
- CustomPopupPlacementCallback: src/RPF.PresentationFramework/CustomPopupPlacementCallback.cs:11.
- CollectionSynchronizationCallback: src/RPF.PresentationFramework/Data/CollectionSynchronizationCallback.cs:13.
- GroupDescriptionSelectorCallback: src/RPF.PresentationFramework/Data/GroupDescriptionSelectorCallback.cs:14.
- UpdateSourceExceptionFilterCallback: src/RPF.PresentationFramework/Data/UpdateSourceExceptionFilterCallback.cs:12.
- GroupStyleSelector is missing, but its return type GroupStyle is absent throughout src/schema; therefore blocked.

The recently added InitializingNewItemEventHandler is already present at src/RPF.PresentationFramework/Controls/InitializingNewItemEventHandler.cs:17. Existing PackagingProgressEventHandler, AutoResizedEventHandler, DpiChangedEventHandler and other standalone handlers were excluded by actual declarations, rather than references or documentation alone.

Read-only source inspection and private proposal writes only. No builds, managed programs, verification scripts, Git operations or live product writes were performed. Root can independently recheck the inventories; there is no new contract requiring metadata/runtime/coverage validation.
