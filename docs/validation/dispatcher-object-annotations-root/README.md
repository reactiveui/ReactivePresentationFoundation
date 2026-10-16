# DispatcherObject current integration

Parent `2cfe9c740b6ff1cadcc0ed15c2f8f53d941f8439` contains the current-value,
Dispatcher Result, property/metadata and Freezable compatibility changes. This
composition changes only the DispatcherObject declaration block in the shared
template. Browser declarations and execution remain untouched.

The Dispatcher reference return becomes Unknown and three EditorBrowsable
attributes match WPF. The abstract base, protected constructor, nonvirtual
methods, one private dispatcher field and implementation remain intact. This
adds no missing member or runtime optimization. The same physical genuine and
actual SDK caller already compiled before this repair; both strict SDK builds
continue to have zero warnings/errors.

WindowsBase, PresentationCore, the facade and PresentationFramework rebuild
normally with zero warnings/errors. All 18 DLL/PDB/XML products are guarded.
The source-compatible retained actors pass against this coherent closure:

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 258 | 0 / 0 |
| Presentation | 1,512 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,929** | **0 / 0** |

Every process exits zero with maximum parallelism two. Actor source epochs are
unchanged from the preceding guarded Freezable integration; these actors are
retained, not newly compiled. All 536 producer/schema/template inputs and 241
combined WindowsBase/Presentation test sources, physical caller source and
staged runtime files retain their post-run hashes. TRX counters and report
hashes accompany this receipt; complete staged-runtime ledgers remain local.

The [independent current gate](../dispatcher-object-annotations-root-independent/README.md)
compares canonical public metadata, private storage and source/compiled
execution separately, and replays original genuine and fresh SDK binaries.
The [historical isolated record](../dispatcher-object-contracts/README.md) and
[peer review](../dispatcher-object-contracts-independent/README.md) preserve
their earlier products and counts. Their source epoch is not presented as the
current composition.

The [user guide](../../dispatcher-object-contracts.md) and
[C# reproduction projects](../../../validation/DispatcherObjectContracts/README.md)
describe the supported scope. No benchmark is added for a declaration-only
repair. Broader dispatcher behavior, derived API coverage and native
Windows/macOS validation remain pending. Native, signing and browser sources
are unchanged. `run.sh.txt` records the executed commands; `files.sha256`
covers this receipt's payloads except itself.
