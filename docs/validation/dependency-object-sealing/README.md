# DependencyObject.IsSealed validation

This bounded feature starts from main `6707c87` with the preceding serialization feature's product-only patch applied. Its baseline WindowsBase and PresentationFramework were rebuilt from that actual source: they are not claimed identical to the earlier serialization worktree's binaries. Other four product families come from the guarded matching foundation products. The final coherent runtime has 18 product DLL/PDB/XML files; only WindowsBase changes for this feature.

| Gate | Observed result |
| --- | --- |
| Source-matched baseline WindowsBase / PresentationFramework | 0 warnings/errors; 5.96 s / 19.30 s |
| Final WindowsBase / fresh WindowsBase tests build | 0 warnings/errors; 7.95 s / 10.48 s |
| Unchanged genuine WPF binary before | Existing control returns 31; three new-query callers throw `MissingMethodException`; foreign-thread closure aborts with that missing getter, exit 134 |
| Same genuine binary after | All five callers return 31, exit 0 |
| Same source through actual RPF SDK | 14 CS1061 diagnostics before; 0 warnings/errors afterward; all five runtime callers return 31 |
| Canonical public reference metadata | Exact public nonvirtual get-only Boolean declaration; missing before |
| Existing implementation invariants | 169 DependencyObject body/initializer token sequences and 64 Freezable sequences unchanged; 12 declared DependencyObject instance fields unchanged |
| Current WindowsBase suite | 159/159, 0 failures/skips, 1.132 s |
| Frozen serialization WindowsBase replay | 156/156, 0 failures/skips, 1.089 s |
| Frozen serialization presentation replay | 4/4, 0 failures/skips, 0.608 s |

Seven new tests cover writable/frozen status, all four property writer operations, clone variants, freeze veto, explicit foreign-thread reads, retained mutable thread affinity, reentrant freeze, graph phase publication and parent preparation failure after child publication. The frozen serialization actors preserve the preceding feature's local-origin, binding/resource ownership and thread tests without recompilation.

The public getter delegates through **one added internal virtual slot and one internal Freezable override** to the completed immutable publication token. There are no new instance fields, and the existing property-read/write bodies are unchanged. A first direct runtime type-test implementation was rejected by SST2327 and replaced with that internal dispatch; the published final builds pass repository analyzers without suppression.

Across 4,096 warmed same-thread operations, mutable/frozen status reads allocate 0 B/call. Construction is 120 B/call and existing `GetValue` is 0 B/call both before and after. The positive allocation control records 4,120 B/call. Timings remain diagnostic and do not establish performance relative to WPF.

`records/` contains concise raw build/run logs, failure evidence, observer JSON, metadata output and hash guards. Raw TRXs are deliberately retained only in ignored local artifacts, with SHA-256 references in `records/operational/raw-reports.sha256`. `SHA256SUMS` guards the published records. All tests here ran on Linux/.NET 10; Windows and macOS execution are pending. No invalidation API, local-binding enumeration correction or other deferred parity work is claimed by this slice.

## Current root integration

The [composed root gate](root/README.md) uses parent `45a514ca12f2056af776cbd9776a2cf9fc61fcf8`, preserves the descriptor and serialization work and passes 1,816 Linux tests. The [independent review](root-independent/README.md) records current source/body/field and canonical metadata/attribute checks, both genuine and actual SDK caller processes, and unchanged allocation observations. Historical worker159/156/4 and169-body counts remain associated with their own isolated products.
