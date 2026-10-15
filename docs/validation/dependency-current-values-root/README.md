# Current values: current integration

This integrates source-preserving `DependencyObject.SetCurrentValue` on parent
`b2232f5f081b2df3b4a9ae9f14135025eb3058b5`, retaining the published canonical
call annotations and sealed identity overrides. Existing public signatures and
the twelve dependency-object instance fields remain intact. Private lazy storage
separates current modifiers from raw assignments; accepted source replacement
retires only eligible older modifiers after its raw assignment is accepted.

The [boundary record](../dependency-current-values-boundaries/README.md) retains
the unchanged before/after callers, seven raw-assignment and six expression
failure cases, seven post-acceptance failure controls and allocation observations.
Its isolated test counts and source epochs remain historical. The current root
adds the separately published legal payload-equality regression.

| Current product | SHA-256 |
| --- | --- |
| RPF.WindowsBase.dll | `4dc3016817b0e5d2fa8916528d5ef075dab4c60931da82ab51b62a8c384db867` |
| WindowsBase.dll facade | `cc1d16569877a5f16badfb9008d718ff37d16bf72a579d558b694de46977a18b` |
| PresentationFramework.dll | `ae644b9952b009f811d0b35a965e5e3a849d85eb0b33ff884feb7cb9f2245609` |

WindowsBase, its facade, PresentationFramework and fresh WindowsBase/presentation
actors build normally with zero warnings/errors. Core, System.Xaml and
PresentationCore are retained unchanged. All four actual RPF SDK fixture projects
build with warnings treated as errors using the current full compiler DLL path.
The independent replay is recorded [separately](../dependency-current-values-root-independent/README.md).

| Linux actor | Passed | Failed / skipped |
| --- | ---: | ---: |
| Fresh WindowsBase | 240 | 0 / 0 |
| Fresh presentation | 1,512 | 0 / 0 |
| Retained unchanged Skia | 159 | 0 / 0 |
| **Total** | **1,911** | **0 / 0** |

All suite processes exit 0 with maximum parallelism 2. The new scenarios cover
source precedence, accepted raw assignments, callback failures, pending installed
expressions, reentrant current requests, child ownership, cloning, freezing,
thread affinity and collection of replaced values. Animation consumes the
nonanimated current base; current assignment retains expression identities and
does not force binding source reads or change OneTime transfer behavior.

All 18 DLL/PDB/XML products, 535 selected producer/schema/template inputs, 240
combined tracked/new WB/PF source files, fixture inputs and full staged runtime
ledgers pass after execution. This directory retains logs, process exits, raw TRX
hashes/counters and ledger hashes; complete runtime ledgers/TRX remain local.
Linux staging retains required dependencies/assets and omits unused native RIDs.
Mutable actor outputs were detached from older immutable staging hardlinks before
recompilation. `run.sh.txt` records the commands and `files.sha256` covers payloads
except itself.

Ordinary construction remains 120 B, warmed reads 0 B and warmed current requests
56 B in the bounded Linux observations. First promotion depends on existing raw
locals. The independent process-first zero-local observation increases from
7,336 B to 7,480 B in this source epoch; it includes initialization and is distinct
from warmed request cost. These measurements do not establish a CPU speedup or native WPF memory
parity. The [user guide](../../dependency-current-values.md) explains source
semantics and costs. Binding callbacks before expression installation, binding
local-expression projection, broader refresh authority, canonical nonvirtual
property slots and native Windows/macOS verification remain separate work.
Browser, native and signing sources are unchanged.
