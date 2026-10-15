# DependencyProperty/key annotations: current integration

Parent `a6613fd548880645711e94aa616a0a02bd73a5ba` includes the metadata annotation,
current-value and Dispatcher Result repairs. This applies twenty-four declaration
islands in DependencyProperty and DependencyPropertyKey. The same physical WPF
caller changes from ten actual-SDK errors (nine CS8604 and one CS8603) to zero
warnings/errors. Both explicit references and SDK runtime selection bind the same
six-family products, with the full current compiler DLL path.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `c0ffc8bdacf4eefd0ca0eefb260d34dd7f7a4f80819a57d5239cc543321f94b5` |
| WindowsBase.dll facade | `a2d5d24a5d6e2d6ea6bbddb32aede4e1b820abdb75d338d0d8e0cb9d1d2fc5e0` |
| PresentationCore.dll | `b209609b60ba0ea49a7e25ac012e52bbd12c36c3a96584887813396426d6cfa0` |
| PresentationFramework.dll | `26014704d90b023682089ddb41cda31fe41e30b8b73dcc127c029e01c5eeeb5a` |

WindowsBase, PresentationCore, the facade and PresentationFramework build normally
with zero warnings/errors. Core and System.Xaml remain unchanged. Unchanged
source-compatible actors from the current composition pass:

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 258 | 0 / 0 |
| Presentation | 1,512 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,929** | **0 / 0** |

All processes exit 0 with maximum parallelism 2. Full actor/runtime/source guards
bind their retained epochs; neither executable test assertions nor product bodies
change in this declaration-only repair.

The [independent current gate](../dependency-property-nullable-root-independent/README.md)
replays frozen genuine and fresh SDK callers with real writable/read-only
registration, owner/derived metadata, validators, authorized assignment and clear.
Private-context receipts bind the selected implementation and forwarding families.
The remaining eighty selected nullable views (seventy-four unique positions plus
six property views) now match. All five audited dependency-property/metadata types
have zero selected public nullable mismatches. This does not close their separate
semantic attribute/converter or runtime-behavior gaps.

Selected thirty callable, eight property and one public field contracts retain
their CLR shape, names, slots and attributes other than nullability. Forty-two
source entries, eight field token streams and forty-five emitted bodies remain
unchanged. Sixteen CLR field layouts/flags and fifteen private recursive contracts
are intact. Exactly seven named nullable carriers change to Unknown: public
UnsetValue and six synthesized property backing fields. Static/readonly flags and
the authored storage/initializer analysis remain intact. Both classes retain
WPF's legitimate sealed declarations.

All 18 DLL/PDB/XML products, 536 selected producer/schema/template inputs, 241
combined test-source files, caller source and staged runtime bytes pass post-run
guards. Logs/exits, SDK product copies, actor/product/source hashes and raw TRX
hashes/counters accompany this record. Complete runtime ledgers/reports remain
local. `run.sh.txt` records commands and `files.sha256` covers payloads except
itself. The [isolated receipt](../dependency-property-nullable-calls/README.md)
and [peer review](../dependency-property-nullable-calls-independent/README.md)
retain their original source epochs and counts. Portable SDK instructions now bind
both directory properties; the physical caller and executable code are unchanged.
See the [user guide](../../dependency-property-nullable-calls.md).
Windows/macOS native execution and broader property-system parity remain pending.
Browser, native and signing sources are unchanged.

Before publication, main advanced to `17d027cd`, adding only a local Rider-state
ignore rule. That change was pulled and preserved; all 536 tested producer inputs
and 241 test-source hashes still match. The execution epoch above remains a661;
publication-parent and continuity ledgers record the later parent.
