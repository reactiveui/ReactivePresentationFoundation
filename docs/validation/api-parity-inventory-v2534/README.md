# API declaration inventory v2534

The [baseline](../../api-parity-baseline-2026-10-18-v2534.md) and [bounded queue](../../api-parity-worklist-2026-10-18-v2534.md) describe the accepted `typography-v2497-accepted` frozen recovery-v2497 cohort. The actual scanner scope is 22 pinned reference assemblies and six candidate assemblies: PresentationCore, PresentationFramework, WindowsBase, RPF.WindowsBase, RPF.Core and System.Xaml. Preserved raw scanner wording about four assemblies is historical and superseded by the corrected publication summary and scope-correction sidecar.

The scan finds 880 of 2,428 reference types present, 1,548 absent, 9,604 SDK signature matches and 9,363 strict declared-row matches among 37,100 reference rows. Present-type SDK/strict gaps are 3,852/4,093. Accessor rows are included; missing-type members are omitted from member-gaps JSONL but retained in reference/type-comparison evidence. Logical normalized owner aliases do not establish physical owner/forwarder correctness. These observations certify no complete types or functional parity.

## Retained provenance and review

The guard verifies six DLL/PDB identities, 1,159 PDB document occurrences and 1,154 unique path/checksum pairs. Its authoritative v2 source/artifact digest is `a7024b51d7e1683333a5bf7b1a22f702b519cdefc86a013269815ac94632fc18`; the PDB-bound v1 digest is `195106cd2dc245b78cc036b91437dc6b5a34a85762c785568119bfaf7e5d8d8e`. V2 also pins all 1,689 snapshot files and the complete 44-file actor closure, including 10 root DLLs and 26 satellite resource DLLs. Eight actors are manifest-pinned; only the six core/facade assemblies are scanner candidates. Retained files without PDB documents establish bytes, not proof of compilation.

Comparison-base context is `0dea01b4fab3741285b3db29ffefd650be037d55`; `producerGitCommitVerified=false`. Source/artifact closure does not prove an exact Git producer commit. CharacterMetrics/CharacterMetricsDictionary and related current source/resources are outside this accepted old cohort; both types remain absent here.

Existing root receipts record exit 0 without timeout for guard, scanner, planner self-test, planner and summary. Independent audit v2539 recomputed totals from raw declarations, all 1,557 graph edges and both canonical digests, and physically checked all 2,924 pin occurrences. The audit inspected receipts and source logic; it did not rerun managed code or an independent PDB parser. The separate guard corpus records one successful positive case and 16 rejected negatives with their expected diagnostics, unchanged invocation inputs, verified restoration and preserved existing-output sentinel.

Reference inputs are genuine pinned 10.0.13 public declaration metadata. System.Printing retains its explicit reference-pack exception without a body-free claim. Microsoft implementation bodies are outside this inventory. Nullable/custom-attribute completeness, complete generic substitution, inherited-call resolution, runtime behavior, rendering and native Windows/macOS execution require separate evidence. WebBrowser and BrowserInteropHelper remain user-owned exclusions.

## Source-only evidence capsule

Publication capsule: [evidence.tar.gz](evidence.tar.gz), with [SHA-256 sidecar](SHA256SUMS).

Capsule SHA-256: `2416f8c9ab82885f01a76c5fa31b501bfe1283355207d7c397c0c35956396d82`.

Root seal/inner-hash verification: PASS: all inner hashes and copy origins checked, two deterministic archive streams agree, and fresh extraction reproduces the staged file tree.

The source-only capsule retains raw scanner/guard/planner evidence, corrected summary and scope correction, audit sidecars/report, all 17 control cases, five bounded execution receipts, source/PDB provenance and tool source/configuration. Its 3,151 copied files have physical-origin hashes; five generated manifest files describe the selection. Binary inputs and mutation payloads are represented by hashes. Actual shell sealing is separate from independent archive review. The [v1711 dossier](../api-parity-inventory-v1711/README.md) remains unchanged.

Independent [fresh-extraction review](archive-review.md) PASS: 3,156 retained files, 3,155 inner hashes, 3,151 copied-file origins and 2,989 hash-only omissions verified. Both digests, all raw totals and graph edges, five successful refresh receipts and all 17 controls agree. The [raw audit](raw-audit.md) and [scope correction](scope-correction.json) preserve their separate review boundaries. The final archive is 12,546,331 bytes.
