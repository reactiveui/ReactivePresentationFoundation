# Published SDK evidence copies

Copies preserve selected executor bytes exactly. Raw receipts retain their actual artifact paths, source/module identities, statuses and failure history. Publication destinations are copy locations, not new executor identities. Original local artifacts may be ignored by Git; these links refer to the published copies.

The [independent hash verification](hash-verification.json) checks all 76 matrix stdout/stderr references, both source-map hashes/snapshot digests, all 19 runtime-map hashes/snapshot digests, every selected evaluation log, and all seventeen package ZIP inventories. Current source/runtime inputs matched recorded maps. Four optional adapter/engine files are intentionally absent in the opt-out directory; their stored hashes describe pre-removal identities.

| Boundary | Published copies |
| --- | --- |
| First managed matrix and original count rejection | [Receipt](managed/first-pass/matrix.json), [source map](managed/first-pass/sources.json), adjacent logs/runtime maps |
| Resumed managed matrix | [Receipt](managed/resumed/matrix.json), [source map](managed/resumed/sources.json), adjacent logs/runtime maps |
| Sixteen SDK evaluation cases | [Receipt](evaluation/receipt.json), per-case project/command/stdout/stderr inputs |
| Ten ownership and two removed-input opt-out executions | [Constructor result](bootstrap/constructor.stdout.log), all twelve adjacent stdout/stderr/exit records and pre-removal guards |
| Four prebase configurations | [Both enabled](prebase/sdk-provider-prebase-both.stdout.json), adjacent media/viewport/neither results |
| Actual held viewport lease | [Native receipt](held-frame/sdk-provider-native-viewport-held.json), stdout/stderr/exit records |
| Caller-owned native media reuse | [Result](custom-native/sdk-provider-custom-native.stdout.log), supplied input guard and stdout/stderr/exit records |
| Actual public CAS and explicit legacy control | [Production](atomic/sdk-provider-atomic.stdout.json), [legacy control](atomic/sdk-provider-atomic-legacy.stdout.json), admission logs/input guards |
| Selected native render | [Receipt](native/render/report.json), [window PNG](native/render/window.png), [desktop PNG](native/render/desktop.png) |
| Selected native constructor failure | [Receipt](native/constructor/report.json), [window PNG](native/constructor/window.png), [desktop PNG](native/constructor/desktop.png) |
| Selected native close callback failure | [Receipt](native/close/report.json), [window PNG](native/close/window.png), [desktop PNG](native/close/desktop.png) |
| Earlier native failures | [Initial owner ordering](native/historical-failures/initial-owner-order/report.json), [pre-render capture](native/historical-failures/pre-render-capture/report.json), [original close observer](native/historical-failures/close-callback-observer/report.json) |
| Seventeen local package inventories | [Successful inspection with all seventeen raw inventories](package/inspection-receipt.json), [original version rejection and eighteen process records](package/receipt.json), all 36 process logs/input guards |
| Actual SDK10 runner compilation | [Build stdout](executor/sdk-provider-matrix-runner-sdk10-build.stdout.log), [stderr](executor/sdk-provider-matrix-runner-sdk10-build.stderr.log) |

The selected managed total is 4,350 passes across eighteen project/framework pairs: twelve successful first-pass pairs and six resumed pairs. The first Media count rejection remains a rejected result. Native successful receipts use individually identified fixture revisions and are not a same-source all-scenario matrix. Six PNGs accompany the three selected successful native scenarios; capture acknowledgment and receipt success do not certify screenshot correctness or WPF visual parity. Earlier native failures remain failures. Actual CAS production passes eighteen requirements; its explicit legacy control fails eight replacement-return/preservation requirements and exits one as expected.

The original package attempt executed all eighteen publish/pack processes successfully but rejected its initial validation-version expectation against the repository's actual MinVer result. The separately admitted inspector takes an explicit caller-supplied exact expected version, `0.1.0-preview.0.127`, and passes all seventeen actual package contracts with unchanged sources. All seventeen detailed ZIP inventories remain inside the raw inspection receipt. No .nupkg, DLL, native library, PDB, video or audio payload is copied. Package coverage is local .NET 10 with selected Linux core native assets; optional media/viewport packages remain managed-only without engine/notices. This is not the full four-TFM/six-RID release gate or publication.

Frozen source overlays retain original source-only statuses under `source-stages/`; final fixture/tool copies have a separate root-owned mapping under `fixtures/`. Native generated sources selected by actual receipts are copied beside their scenario evidence. Extensionless SHA256SUMS and capture acknowledgment targets alone receive a .txt suffix; original filenames and exact bytes remain recorded. Artifact identities are not rewritten to imply execution used published copies.

These copies do not certify new native builds/source-binary correspondence, physical audio, hardware/FPS, all decoder/audio worker retirement, physical OS-thread join, Windows/macOS/ARM execution, Rust MSRV, a six-RID distribution or full WPF/platform parity.
