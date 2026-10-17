# Application event argument contracts — 2026-10-17

The frozen V1589 actor passes raw-exact official WPF 10.0.13 metadata comparisons for `System.Windows.StartupEventArgs`, `ExitEventArgs`, `SessionEndingCancelEventArgs` and their three matching delegates. Three focused fixtures pass 18 unique tests with zero failures or skips on actual .NET 10.0.13, and three genuine-reference-compiled callers pass against the candidate. Acceptance covers these standalone payload and delegate contracts.

## Metadata and executable coverage

All six comparisons require equality of declared public/protected metadata, including raw nullable encodings. Raw and semantic equality both pass; no packaging alias or nullable normalization is needed to obtain the raw result.

| Contract | Rejected leaf mutations | Whole-file executable lines | Branches |
| --- | ---: | ---: | ---: |
| StartupEventArgs | 52 | 14/14 | 4/4 |
| StartupEventHandler | 159 | N/A | N/A |
| ExitEventArgs | 102 | 5/5 | 0/0 (N/A) |
| ExitEventHandler | 159 | N/A | N/A |
| SessionEndingCancelEventArgs | 46 | 4/4 | 0/0 (N/A) |
| SessionEndingCancelEventHandler | 159 | N/A | N/A |
| Total | 677 | 23/23 (100%) | 4/4 (100%) |

Coverage receipts select each complete argument implementation file, with `ranges: null`; only executable lines and reported branches enter the denominators. Delegate declarations have no executable coverage denominator. Whole-assembly coverage percentages in the runner output include unrelated code and are not the selected-file result.

Each fixture has six tests: physical closure, shape, two payload-specific cases, delegate invocation and delegate errors. Startup checks lazy per-instance cached argument arrays, caller mutation, process arguments excluding the executable, and the internal default-action flag. Its standalone caller receives a space-containing argument, Unicode `λ` and an empty argument. Exit checks initial return codes and repeated mutation. Session-ending checks retained reason values, including undefined values, and inherited cancellation state. Delegate checks cover sender/argument identity, multicast order/removal, null pass-through and unchanged subscriber exceptions. Reflection constructs the internally constructed payloads and inspects internal details; this does not establish public constructors or Application event delivery.

## Execution and actor provenance

The selected successful launch receipts are `StartupEventArgsParityV1570-focused-launcher`, `ExitEventArgsParityV1571-focused-launcher` and `SessionEndingCancelEventArgsParityV1572-focused-second-launcher`, each with child exit 0, six successes and zero skips. All three `*-caller-launcher` receipts have child exit 0. Caller output records the physical six-module candidate closure: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core and System.Xaml. Reference compilation checks binary consumer compatibility; it does not execute Microsoft Windows WPF behavior.

The initial session-ending run completed its same six tests successfully, then coverage export failed with `No space left on device` and exit 134. Its report is incomplete and superseded by the successful second coverage run. The aggregate remains **18 unique tests**, not 24. Before the successful retry, all `.orig` instrumentation backups were restored and all six DLL/PDB pairs were compared with the frozen actor.

The strict third PresentationFramework dependency-closure build completed in 42.77 seconds with zero warnings and zero errors. The PDB identity receipt verifies all six modules and all 1,109 source documents against `/tmp/recovery-v1589-sources`, with identity and every source checksum matched. The frozen PresentationFramework DLL SHA-256 is `d5d6940bf1a2f24d7f48c38c07584082b811d200d9c47aa7e6b8c050963f1049`. These identities describe the frozen actor, not a current-HEAD or package-wide acceptance result.

## Evidence retention

Original receipts remain under `/tmp/recovery-v1589-results`: the six `*-comparison.json` files and corresponding candidate/official metadata; successful and superseded launcher directories; raw coverage XML and whole-source coverage JSON; three framework build logs; runner/caller hashes; and `pdb-review/identity-receipt.json` with retained source records. Original absolute paths are provenance.

The original fixture harness was losslessly retired to `/tmp/retired-harnesses-v1610/recovery-v1589-harness.tar.gz`. Its outer archive checksum, all-file checksums and tar comparison were verified. Executable binaries remain outside Git. Public fixture sources are in `validation/StartupEventArgsParityV1570`, `validation/ExitEventArgsParityV1571` and `validation/SessionEndingCancelEventArgsParityV1572`.

The [evidence archive](evidence.tar.gz) and its [outer SHA-256 manifest](SHA256SUMS) are accepted after independent verification. The archive SHA-256 is `d3f9951caa499fd20fe7132e30d6b15c37bf586829741cf6fca9309c2e0faa51`. Its layout retains:

- `results/`: the entire V1589 results tree, including private configuration and the superseded incomplete export.
- `sources/`: the frozen V1589 source snapshot.
- `fixture/`: the three public fixtures, shared FullMetadata source, verification tool sources, coverage settings and central package properties.
- `proof/`: actor and tool hashes, harness-retirement archive and all-file manifests, retirement verification, and streamed archived-runner hash verification.
- `SHA256SUMS`: the complete inner file manifest.

Independent extraction verified the outer checksum and every inner file hash. Live actor and verification-tool binaries matched their retained hashes; the retired harness matched its outer archive hash, and every retired runner/caller entry matched its recorded hash when streamed from that archive. All six production source files matched the frozen snapshot byte-for-byte. The evidence archive contains no DLL, PDB, signing key or raw profiling files; binary hashes preserve actor identity without publishing executables.

## Boundaries

This cohort does not establish Application startup, exit/shutdown or operating-system session-ending lifecycle integration. ApplicationExit V1602 is separate, unverified work and is not accepted by these receipts. It does not establish executed Windows WPF equivalence, whole-framework parity, all-target-framework behavior or acceptance of unrelated concurrent edits.

This documentation was assembled from existing metadata, receipts and source. No builds, tests or Git operations were performed while preparing it.
