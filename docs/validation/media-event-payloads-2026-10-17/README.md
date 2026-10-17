# Accepted standalone media and calendar payloads — 2026-10-17

The accepted candidate adds `CalendarModeChangedEventArgs`, `RenderingEventArgs` and `DownloadProgressEventArgs` as bounded standalone payload contracts. Calendar has a public two-mode constructor and inherited routed-event state. Rendering and download expose getters to consumers; their internal constructors are exercised through explicitly labeled standalone reflection setup. This evidence does not establish event producers, event owners, delivery, frame scheduling, actual downloads, full framework parity or official Windows-runtime replay.

One shared [source-only evidence archive](evidence.tar.gz), pinned by [SHA256SUMS](SHA256SUMS), contains all three fixtures, the final frozen source closure, results and PDB-extracted sources, combined harness and exact linked test-source snapshot, verification tool sources and physical artifact hash receipts. It avoids duplicating the shared closure across three dossiers. Binary actors and retired runners are represented by hashes and retirement stream verification; executable binaries are not nested in this archive.

| Payload | Raw full-type equality | Rejected leaf mutations | Whole-source executable lines | Conditional branches |
| --- | --- | --- | --- | --- |
| CalendarModeChangedEventArgs | PASS | 117 | 6/6 (100%) | 0/0, percentage null |
| RenderingEventArgs | PASS | 46 | 4/4 (100%) | 0/0, percentage null |
| DownloadProgressEventArgs | PASS | 46 | 2/2 (100%) | 0/0, percentage null |

All 209 metadata mutations were rejected. Comparisons retain unprojected declared public/protected metadata, including accessors, flags, parameter names, custom attributes and nullable encodings. The extractor's recorded MetadataLoadContext base-definition limitation remains explicit. Internal constructor behavior is a separate source/reflection check, since those constructors are outside the public/protected metadata selection. Coverage gates select the entire new files; non-executable lines do not enter the denominator. A branchless file does not receive a 100% branch claim.

The third strict framework build passed with zero warnings and zero errors in 73.87 seconds, including the incoming Brush changes and all three payloads. The first attempt failed on warning pragmas/analyzers; the second failed SST2241 constructor ordering. All three logs are retained. PDB identity and source verification passed for 1,117 documents across six product modules.

The first actual combined focused execution on runtime 10.0.13 passed 17 cases with zero skips: five Calendar, four Rendering, three Download (including three distinct physical-closure guards), plus five existing incoming RuntimeXamlServices cases. Three genuine WindowsDesktop 10.0.13 reference-compiled callers then passed against the eight physical candidate assemblies. Internal constructor reflection remains standalone fixture setup, not a public consumer constructor or producer. The initial all-RID combined build exhausted disk (exit 134) before any test execution; the subsequent Linux-RID build passed with zero warnings/errors. The 17-case pass was the first execution, not a rerun.

The original Calendar raw comparison failed: compiler-generated getter attributes differed from the official contract. Its original comparison and 23-line source are retained as failure history. The accepted source uses explicit storage/getters and scoped analyzer suppression. Intermediate source lengths and hashes are not acceptance identities.

Accepted source SHA-256 identities, also recorded by the coverage receipts:

- Calendar: `B40E2CA2A478A88EAFD4C8E5B5AC805EDBADE7E1F22DB620FFD0599C97AD4BAE`
- Rendering: `1CB6DE1B5A18A7A32E442892BEED9BB3EA9E412A36CD377D42F077C5B40E6BDC`
- Download: `9CD61FEBCAC532D47A90EF9257A0F31315520D9C328FD76C2116ABD5EBC8C293`

The sealing script checks the outer archive digest, independently extracts and verifies every inner digest, compares all three accepted sources to the live repository, checks actor/tool pins and verifies retired runner bytes by streaming the retirement archive. Archive verification does not rebuild or rerun the accepted tests.

The shared metadata executable was the existing v1383 `Metadata.dll`, whose wrapper calls the retained v1340 FullMetadata source. It was launched with explicit `--fx-version` selecting .NET 11 RC2; this metadata-tool runtime is separate from the payload callers/tests pinned to 10.0.13. Tool source and the used executable hash are retained; no new metadata tool was built for these checks.

Independent extraction verified every inner hash, live actor/tool pins, retired runner byte streams, and all three accepted source files. The archive contains no executable binaries, PDBs, signing keys or raw profiling files.
