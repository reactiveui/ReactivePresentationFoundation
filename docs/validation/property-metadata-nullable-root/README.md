# Property metadata annotations: current integration

Parent `7dd1f59d89a4ad355aeb30b4828808260d60d453` contains the current-value and
Dispatcher Result implementations. This applies thirteen annotation islands in
PropertyMetadata and UIPropertyMetadata. Existing WPF callers retain their source
with nullable analysis and warnings treated as errors. The actual SDK fixture
changes from eleven errors (nine CS8603 and two CS8604) to zero warnings/errors.
Both candidate reference selection and SDK runtime selection bind the same six
product families; the current full compiler DLL path is supplied explicitly.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `40349ee3f03eddf6c8d25f72fc1bfa035222ceb8c64753f3d83caef504a7348c` |
| WindowsBase.dll facade | `c4275de54f0a84ea94d911164749b32997de302b7deece913a69856db7ed203b` |
| PresentationCore.dll | `d41c59b32dc9253d20b1761265244f2e2dda9b78926db5ef3be064105b10cdcf` |
| PresentationFramework.dll | `ff62e16515f6ee884c41b6546f2b07ee2a4896187890bfea5c7a37213437ef7f` |

WindowsBase, PresentationCore, the facade and PresentationFramework build normally
with zero warnings/errors. Core and System.Xaml remain unchanged. Unchanged
source-compatible actors from the preceding current integration pass:

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| WindowsBase | 258 | 0 / 0 |
| Presentation | 1,512 | 0 / 0 |
| Skia | 159 | 0 / 0 |
| **Total** | **1,929** | **0 / 0** |

All processes exit 0 with maximum parallelism 2. Actor hashes, source guards and
staged runtime ledgers identify the retained source epochs. No actor assertions
or product execution bodies change for this repair.

The [independent current gate](../property-metadata-nullable-root-independent/README.md)
checks the unchanged genuine caller and fresh actual-SDK caller, real default and
callback/coercion graphs, and loaded private assembly ownership. Twenty-five
unique nullable positions plus three property views are corrected. PropertyMetadata
18 and UIPropertyMetadata 10 public views now match; five-family differences
decrease 108 to 80, leaving DependencyProperty/key annotations for their own task.
All ninety declared callable shapes, twenty-nine source entries and twenty-seven
emitted methods remain unchanged apart from the selected nullable declarations.

Five physical field layouts and their attributes other than nullability remain intact.
The compiler's two callback backing fields intentionally change Nullable to
Unknown with their property declarations; authored `_defaultValue` remains
Nullable. The inaccessible IsSealed setter's raw state is retained separately
from comparison of public accessors. Existing semantic attribute/converter gaps
remain explicitly outside this annotation repair.

All 18 DLL/PDB/XML products, 536 selected producer/schema/template inputs, 241
combined test-source files, caller source and staged runtime bytes pass post-run
guards. Logs/exits, actor/product/source hashes, actual SDK reference copies and
raw TRX hashes/counters accompany this record; full ledgers/reports remain local.
`run.sh.txt` records commands and `files.sha256` covers payloads except itself.
The [isolated receipt](../property-metadata-nullable-calls/README.md) and
[peer review](../property-metadata-nullable-calls-independent/README.md) keep
their historical source epochs and counts. The portable fixture instructions now
bind both directory properties; execution code and physical caller source remain
unchanged. See the [user guide](../../property-metadata-nullable-calls.md).
Native Windows/macOS verification and broader property-system parity remain
pending. Browser, native and signing sources are unchanged.
