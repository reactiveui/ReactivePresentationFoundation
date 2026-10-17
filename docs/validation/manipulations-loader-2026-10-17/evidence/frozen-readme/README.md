# Manipulations actual public loader validation V390 — first collection failed; corrected harness pending replay

This focused profile was adapted from the final replay-capable `RibbonLoaderActualV320` preparation. Its historical sources and evidence remain unchanged. Root owns builds, product edits, actual execution, collection, coverage review and Git. Root's first actual collection, **v411**, failed; the corrected source below has not been built or executed by the source-only worker. Successful complete runtime and coverage evidence remains **PENDING**.

The preserved v411 observations show the separate real Default preload and two successful public local cases, followed by failure of `manipulations-resolver-mapped-only`. The fixture incorrectly described `mapped/System.Windows.Input.Manipulations.dll` as an ordinary project `runtime` asset: native host app probing flattens that asset to its basename and did not resolve the subdirectory. This is a fixture defect. The correction uses a current-RID `runtimeTargets` asset, whose app probing preserves the relative path, and independently asserts the public `AssemblyDependencyResolver` result before every host call. Both mapped cases must resolve the distinct mapped path; other cases require no Manipulations deps mapping. Actual selected owner bytes, path, identity and MVID remain mandatory.

The launcher then incorrectly required producer PID `534292` to equal collector PID `534247`. Static coverage launches a descendant runner, so direct PID equality was an invalid assumption. The corrected Linux harness requires a producer/launcher handshake before the public cases: producer and launcher independently read live `/proc` ancestry, boot ID, executable links, command lines, PID/PPID and process start ticks. The complete chain must reach the exact directly launched collector and launcher; path/SHA256/MVID must bind the producer to the frozen focused assembly. The producer waits for atomic launcher acceptance, and final observations must carry that accepted producer PID. This follows the kernel ancestry approach used by the V388 collection wrapper and records evidence instead of accepting an arbitrary different PID.

The original `/workspace/scratch/manipulations-loader-v411-result-{manifest,observations,restoration}.json`, observations audit, stdout/stderr, raw report, and `artifacts/manipulations-loader-v390/collection-v411.log` remain unchanged. The v411 restoration receipt records `unchanged`, `sourcesUnchanged`, `manifestUnchanged`, `restoredBindings` and `restoredHarness` all **true**, `timedOut=false`, and collector exit code **2**. This proves that failed attempt left its frozen inputs pristine; it does not establish complete public-case or predicate coverage success. New collection must use fresh v415 paths.

The only new product predicate literal is `System.Windows.Input.Manipulations`. `Pack` reads immutable commit `30a3e309d6a23b66b9ecea663618d390a23532cc` and requires its complete loader source hash to be `FA70A70BB59D8F2AA892154233E0554F1D6C181E8836C24E35919C6BC096D2C4`; that baseline already contains Ribbon. It derives exactly one replacement beside Ribbon. Current committed loader text may equal either of those two complete texts, while working source must equal the latter. The prospective changed whole-file hash is `BF25ABBECA037FE02BD5B1E7DB3F60913C56068D4BFB0DB2CF1542D938B40AEA`, mechanically derived without editing product source. Root must verify that pin after applying `validation/ManipulationsIntegrationV383/03-loader.patch`.

`SourceFreeze.json` binds every harness `.cs`, `.csproj`, `.props` and `.targets` file and rejects changed or additional executable source. `Pack` and `Launcher` verify their own PE/PDB/source pairing. Actual Compatibility, Manipulations, focused runner and independent caller require complete CodeView GUID/stamp/age pairing, required handwritten source SHA256 documents, and matching bytes for every other portable-PDB source document. Embedded generated sources are accepted only after decompression and checksum verification; a missing source without embedded bytes fails closed. Existing on-disk PDB documents, including generated intermediates outside the repository, enter the immutable source manifests. Keep producer intermediate trees available throughout replay.

The single focused TUnit test is designed to make 47 public `WpfCompatibilityHost.Run` calls and one separate real Default-context preload. The independent framework-only caller uses public managed assembly/context APIs and public `Manipulator2D` construction/getters. No private loader member is invoked. Metadata inspection of the private predicate only establishes emitted source ownership and sequence points.

Cases cover full/simple canonical requests, app-local selection, resolver-mapped selection, local precedence over a distinct mapped path, separate fresh isolated contexts, canonical identity, actual bytes and MVID, Default isolation, missing-known-owner failure despite the Default preload, all previous known alternatives including Ribbon, Extensions case policy, RPF prefix policy, ordinary framework fallback, unknown names, an unknown same-basename file decoy, ordinal Manipulations case fallback, suffix near misses, and first/middle/last same-length near misses for every canonical pattern name. Local target cases deliberately have no target deps entry, so a file with the expected basename cannot by itself count as predicate selection; the separate Default preload makes a missing mapping observable. Mapped cases assert the exact expected path rather than accepting a successful load alone.

## Root execution contract

Use fresh external producer outputs and a fresh external pack root. Build with the actual net10 Compatibility actor, the independent new canonical Manipulations actor and the actual PresentationFramework runtime closure. The closure must also provide existing Ribbon and the reviewed complete net10 `System.Windows.Extensions.dll`. Do not use a synthetic owner assembly. Preserve the actor producer source/intermediate trees. Build Caller, Pack and Launcher strictly before packaging; `Pack` arguments are:

```text
REPOSITORY CALLER_OUTPUT COMPATIBILITY_OUTPUT FRAMEWORK_OUTPUT MANIPULATIONS_OUTPUT NEW_EXTERNAL_ROOT
```

The pack creates independent `actor/` and `fixture/` trees. Build Focused into a third independent tree with `ActorDir` set to the packaged `actor/`; then invoke the separately built Launcher through the real `dotnet` host:

```text
Launcher.dll ACTOR RUNNER FIXTURE REPOSITORY NEW_EXTERNAL_RESULT_PREFIX
  --coverage --coverage-output-format cobertura
  --coverage-output coverage.cobertura.xml --results-directory NEW_EXTERNAL_RESULTS_DIRECTORY
```

Launcher rejects filter/settings options, requires unfiltered Cobertura collection, records independently verified live kernel process lineage, and enforces a 180-second process-tree watchdog. Producer evidence and the launcher's atomic acceptance are retained as `-observations.json.lineage.json` and `-observations.json.lineage-accepted.json`; the restoration receipt binds the evidence hash and accepted collector/producer IDs. The producer has a 20-second acceptance deadline. Linux `/proc` is required for this profile. Prelaunch actor/runner equality includes complete file bytes, SHA256 and MVID. Recursive immutable-tree inventories, source documents, manifests, original producer inputs and harness binaries are checked in flight and after collection. Results must remain outside the repository and immutable input trees; use fresh names for every attempt.

Run the existing `validation/ChangedCodeCoverage` gate on that single raw, unfiltered Cobertura file with `--manifest validation/ManipulationsLoaderActualV390/ChangedSpan.json`. Require **at least 98% executable lines and 98% branches** across the complete changed predicate expression, lines 55–57. Preserve raw report, TUnit report, stdout/stderr, observations/audit, restoration receipt, full source/assembly manifest, PE/PDB scope and gate receipt. Review that the paired PDB covers every expression line and that all its reported branches enter the denominator. No collector exclusion may suppress uncovered predicate branches. If new runtime evidence requires any source edit, refresh the executable-source freeze, rebuild affected producers and recollect under a fresh prefix.

| Evidence | Status |
| --- | --- |
| Root-applied final source hash | Root confirmed exact BF25ABBE…B40AEA; no worker execution |
| Strict harness and actual product builds | v411 built; corrected harness rebuild PENDING |
| Precommit exact-source Pack guard | PENDING |
| Committed-addition exact-source Pack replay guard | PENDING |
| Public actual-loader cases and observations | v411 FAILED at third public call; corrected 47-call replay PENDING |
| Complete PE/PDB/current-source pairing | v411 passed prelaunch guards; corrected-source pairing PENDING |
| Recursive pristine bytes/source/restoration guards | v411 all five restoration flags true; corrected replay PENDING |
| Raw unfiltered predicate line/branch >=98% | v411 failed collection is incomplete; passing gate PENDING |

The independent 14-row public API/genuine-runtime Manipulator2D parity evidence remains a separate cohort. This loader profile makes no genuine Windows execution claim and does not promote prior Ribbon evidence into new Manipulations results.
