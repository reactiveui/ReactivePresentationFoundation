# ContentControl/UserControl markup evidence

Selected evidence covers the inherited content interface, protected virtual hooks, canonical ContentProperty discovery, and real shared consumers. The baseline is published 34259a4. Candidate products are PC 9c5cc7a3/PF 88cb8389 and compiler 116e0b6c. Original local paths inside copied receipts and provenance.json identify their recorded inputs; they are not publication prerequisites. No assemblies or executables are included.

| Final gate | Actual result |
|---|---|
| Product/compiler strict builds | Zero warnings/errors |
| Genuine unchanged WPF-reference fixture | Eight of eight return 31 |
| Selected public contract | Exact projection, including oblivious annotations |
| Presentation focused/full suites | 16/16 and 1359/1359; zero skips |
| SDK new focused/relevant existing/full | 44/44, 5/5, 365/365; zero skips |
| Compatibility/Skia suites | 10/10 and 159/159 |
| Shared sample/dashboard | Microsoft WPF compile/BAML and Portable execution pass |
| Linux native sample | Real generated startup/Rust host; visible/loaded, closes once, shutdown completes |

The genuine fixture was compiled once against Microsoft.WindowsDesktop.App.Ref 10.0.13. Its SHA256 f265e26a… stays identical before/after; its reference summary contains no RPF assembly references. Before implementation, two probes passed, one returned marker 1, and five threw actual EntryPointNotFoundException. Complete eight-probe observations and final eight successes are retained in genuine/. The selected metadata comparison does not claim whole-type or full WPF parity.

The CLI baseline diagnostics include failed inherited content routes, acceptance of canonical ContentControl.Content on an unrelated class with its own Content property, and duplicate Content supplied by both attribute and child element. The original duplicate generated source is retained unchanged; the corrected compiler reports source-located RPF1001. Both the initial analyzer failure and final strict successes are in cli/, with exact correction source and compiler/source hashes.

Allocation comparison used the same first frozen observer in both phases. ContentControl and UserControl constructors each remained 1832B; all eight common property reuse/read rows remained 0B. The four newly admitted interface/virtual cases measured 0B on the candidate and explicitly report unavailable on the baseline. Exact override counters, real base mutation, five rejected foreign-thread attempts, allocation/GC positive controls, and runtime/actor guards are retained. Diagnostic timings do not establish a CPU ranking.

Consumer receipts include seven PNGs, actual row/context/binding observations, compile commands and guards, and native close/shutdown data. The Linux native supervisor recorded 357ms with no deadline expiry; owner/tick/close/finished thread IDs were all 1. WindowsWpf checks are compilation/BAML on Linux, without Microsoft WPF runtime or pixel-parity claims. The native/sample PNGs share the same hash; dashboard edits changed 934 pixels in each observed content region.

Initial test negatives remain in gates/initial-negatives.txt. PF005 used an incorrect node-only drawing observation. PF007 had two foreign-thread failures without thread-ID proof; that receipt does not establish their actual cause. Dedicated Thread/ID checks retained exception/no-override assertions and passed. SDK007 passed 364/365 before one existing emitted-source assertion was migrated to the real IAddChild route, preserving deferred-resource assertions. The exact corrections and final logs/guards are retained, rather than counting these fixture histories as product regressions.

Content logical adoption and OnContentChanged remain deferred. These receipts demonstrate the selected implemented contract and retained existing visual behavior. The [validation guide](../../../validation/ContentControlMarkup/README.md) and [allocation observer](../../../benchmarks/ContentControlMarkup.Measurements/README.md) contain the reusable sources.

Package contents:

- allocations/: complete recorded rows, comparison, build, source/actor/runtime inventories and final checks.
- genuine/: before/final eight observations, exact selected declarations/scopes, actual reference inputs and fixture/reader guards. The large diagnostic build log is represented by its final 24 lines plus full SHA256/size.
- cli/: actual baseline diagnostics, duplicate source/error, strict build history and unchanged correction-source copies.
- products/: strict build receipts and frozen product/source hashes.
- consumers/: verbatim summary receipt, JSONs/images, exact commands, inventory/final checks, and the rejected stale compiler-manifest precheck.
- gates/: exact final counters, strict/full logs, source/runtime/actor inventories, preserved negatives and correction diffs.
- provenance.json: source paths/digests for exact byte copies, complete JSON aggregation, and text concatenations. Combined ledger receipts use .txt; ordinary .sha256 files retain original ledger content.
