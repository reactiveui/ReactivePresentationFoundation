# FreezableCollection<T> — 2026-10-17

This capsule accepts the collection source identified by SHA-256 `050d2066483a43aec8b1336cd140466fd3010b6fe76ec492daca2383e61a85dd`. The v1241 actor, source snapshot, focused combined runner, and original receipts are the latest behavioral and coverage evidence. Metadata was captured against the v1201 actor: the collection source is byte-identical to v1241. These are distinct producers, retained explicitly.

| Check | Actual result |
| --- | --- |
| Collection declared public/protected metadata | Raw and semantic equality; 617 rejected leaf mutations |
| Nested Enumerator declared public/protected metadata | Raw and semantic equality; 73 rejected leaf mutations |
| v1241 combined focused run | 98 passed, exit 0; includes 15 collection cases (13 original plus two context propagation cases) |
| v1241 official-reference-compiled caller | Passed; exit 0, no timeout/error, exact v1241 actor supplied explicitly |
| Collection whole-file reported executable lines | 203/203, 100% |
| Branches on those lines | 55/56, 98.2142857143%; 98% gate passed |
| v1241 PDB/source review | Six modules, 1046 documents; identity and all source checks passed |
| Retained strict net10 builds | PresentationFramework third attempt and WindowsBase facade: zero warnings/errors |

The sole uncovered branch is the failed `as T` conversion at collection source line 442. Correctly implemented `CreateInstanceCore`/Freezable creation invariants prevent that path. No object corruption or coverage exclusion was introduced. Coverage selects the complete collection file, not the full assembly. The source/identity receipt covers all actor documents; only PresentationCore document bytes are included in this scoped archive.

The v1241 runner is a combined harness. Its 98 passing cases include the two new context cases; the earlier isolated collection runner exercised only the original 13. Neither result should be relabeled as an isolated 15-case run. The working-tree validation sources match the retained combined harness inputs.

Historical evidence is retained without promoting it to final acceptance: v1219 includes failed clone cases; v1226 collected 197/203 lines and 51/56 branches before added tests, together with a successful official-reference-compiled caller run against that older actor. The broader v1238 run passed 742 of 744 cases and failed two ownership oracles; it is not a final broad-suite pass. No later broad-suite success is asserted here. The latest caller receipt separately records successful execution against the explicit v1241 actor, using the frozen v1226 caller host and unchanged official-reference-compiled Genuine DLL. The actor hash check after all callers passed. Additional target-framework checks are recorded separately by the parent validation work.

The metadata helper captures raw declared public/protected records for the entire generic collection and nested enumerator. Both raw and semantic comparisons pass; only nullable attribute encoding may be normalized semantically, with effective nullability retained. The original comparison outputs retain the actual rejected-control counts; helper source retains the leaf-mutation mechanism. Reference metadata comes from the genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 PresentationCore reference assembly; reference compilation and source review do not execute Windows WPF.

[evidence.tar.xz](evidence.tar.xz) contains collection source and project license, the official v10.0.0 source guidance and MIT license with original hash manifest, metadata/focused/caller helper sources, actual combined project inputs, coverage and bounded-process/PDB-review tool sources, raw metadata/control records, original coverage XML, focused logs and launcher receipt, historical failures, build logs, actor hashes, PDB identity receipts, and scoped PresentationCore PDB document bytes. The archive contains no binaries, PDBs, runtime distributions, bin/obj trees, or symlinks. Original producer paths remain in receipts for provenance; the retained tool/source files do not make the capsule a self-contained executable distribution.

Verify `sha256sum -c evidence.sha256` in this directory. Extract the archive to an empty directory and run `sha256sum -c manifest.sha256` there to check every retained payload. [Guidance](../../../validation/FreezableCollectionParityV1135/Guidance/README.md) identifies the upstream URLs and exact canonical source/license bytes. This is scoped collection evidence, not whole-PresentationCore or full WPF parity certification.
