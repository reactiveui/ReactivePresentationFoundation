# Independent sealed inventory archive review v2577

PASS. No archive or source-level publication blocker found. Reviewed the actual root-sealed archive in a fresh private extraction using ordinary shell, archive, hash and JSON inspection only. No managed program, authored script, syntax check, build, test, Git operation or live write was executed. Existing execution evidence was inspected, not rerun. The original archive was not modified.

Archive: `/tmp/api-inventory-capsule-v2546/sealed/evidence.tar.gz`

- Bytes: 12,546,331.
- SHA-256: `2416f8c9ab82885f01a76c5fa31b501bfe1283355207d7c397c0c35956396d82`.
- Outer sidecar matches; an independent deterministic tar/gzip stream from the fresh extraction reproduces exactly that hash.
- 3,156 retained files: 3,151 copied and five generated. All 3,155 inner checksums pass. All 3,151 ORIGINS physical hashes and both archived/physical sizes agree; no duplicate origin destination exists.
- All 2,989 OMITTED physical hashes/sizes and all 6,140 INPUT checksums pass. Omitted categories: 2,893 disposable fixture files, 42 actor binaries, 25 mutation-byte files, 22 genuine references, five execution tools, one PDB-review tool and one bounded runner.
- No absolute/traversal paths, symlinks, special entries, DLL/PDB/EXE/.bytes/ZIP/NuGet payload paths, or nontext nonempty files. File classification reports empty logs as binary encoding; those files are zero bytes, not binary payloads.

Independent raw recomputation agrees with the published summary: 22 references, six scanner candidates; 2,428 reference types, 880 present, 1,548 absent; 37,100 reference rows, 13,456 on present types; 9,604 SDK and 9,363 strict matches; 3,852 SDK and 4,093 strict present-type gaps. Raw declaration member-set matching reproduces both matched totals independently of comparison totals. Candidate declarations contain 976 types and 11,181 rows, with 96 candidate-only names. Member gaps contain 169 records and 241 same-SDK strict differences. All 1,557 graph edges independently reconstructed from raw bases/interfaces/containing types match worklist sets; 2,428 IDs are unique, ranks sequential, and every prerequisite precedes its dependent.

The 7,531-byte original literal reference-property block matches the new manifest byte for byte. System.Printing remains the sole reference-attribute exception. All 2,924 guard physical pin occurrences pass hashes. Retained raw artifact hashes also match independent-audit/artifact-source-hashes.json. Raw four-assembly prose is unchanged and explicitly superseded by the retained correction sidecar and publication summary.

Six DLL/PDB receipt modules match scanner MVIDs and document occurrence totals (8, 154, 114, 18, 435, 430). All 1,159 retained-source hashes and mapped accepted-snapshot hashes pass; there are 1,154 distinct original path/checksum pairs. All 1,689 snapshot file hashes pass. The actor closure has 44 files, 10 root DLLs and 26 satellites, with eight manifest actors and six scanner candidates. This review checked receipt bindings, retained bytes and guard source; it did not independently parse PDBs with a newly executed parser.

Canonical digest recomputation matches:

- v1 `195106cd2dc245b78cc036b91437dc6b5a34a85762c785568119bfaf7e5d8d8e`.
- v2 `a7024b51d7e1683333a5bf7b1a22f702b519cdefc86a013269815ac94632fc18`.

`0dea01b4fab3741285b3db29ffefd650be037d55` remains comparison context; `producerGitCommitVerified=false`. CharacterMetrics is absent from the old snapshot and candidates. No exact Git producer, physical owner/forwarder certification, complete-type certification, Windows execution or functional parity is asserted.

All five actual refresh receipts record exit 0, no timeout and no runner error. The actual control corpus has 17 PASS result rows: one positive exit 0 with output manifest, and 16 exit-134 negatives with their specific expected diagnostics in actual stderr. Launcher exits agree. Every invocation before/after inventory matches; all retained restoration inventories equal baseline; baseline/final and authoritative before/after inventories match. Authoritative physical hashes pass. Existing-output sentinel matches `de231b1a417c74e46d27522d065d56144d2db44d4523401e110f1b9c29b93070`. Invocation provenance accurately distinguishes five refresh and 17 control bounded receipts from direct PDB-review output, which has no separately captured bounded/exit receipt.

The four documentation files and navigation patch under `/tmp/api-inventory-docs-v2542` agree with this evidence and retain the required limitations. They are ready for root finalization: replace the three explicitly marked capsule path/hash/seal placeholders and pending-seal prose, publish their matching JSON/capsule destinations, then apply the navigation changes. This review does not claim those pending publication edits are already complete. No change to the immutable archive is needed.
