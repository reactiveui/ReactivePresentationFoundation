# Manipulations public loader validation — 17 October 2026

Root's fresh **V422** collection passes the actual public loader cases and the changed-predicate coverage gate: **47 `WpfCompatibilityHost.Run` calls**, one separate real Default-context preload, **3/3 executable lines and 16/16 branches (100% each)** in `CompatibilityLoadContext.IsPortableRuntime`, lines 55–57. The single unfiltered TUnit test passed with no skipped tests; collection and gate exit codes are zero. This result concerns the loader predicate and its actual loaded actors. It makes no genuine Windows runtime, whole-assembly coverage, complete Manipulations API, gesture, processor or package-delivery claim.

The guarded [V390 README](../../../validation/ManipulationsLoaderActualV390/README.md) and `SourceFreeze.json` remain unchanged, including their historical pending status. Their exact bytes belong to the measured source inventory. The README was copied [verbatim before this new status was written](evidence/frozen-readme/README.md); its SHA256 is `1602C7487F2000101E0FA2178E912A57539FD5E08D61DFC2228DA66D7105766D`. This separate document records the later root execution. The documentation worker only read files, copied evidence and wrote this documentation; it ran no builds, tests, Git, Python or Node.

## Source, actor and coverage identity

The immutable baseline is commit `30a3e309d6a23b66b9ecea663618d390a23532cc`, whose complete loader SHA256 is `FA70A70BB59D8F2AA892154233E0554F1D6C181E8836C24E35919C6BC096D2C4`. Ribbon was already present there. The only product change adds the exact `System.Windows.Input.Manipulations` alternative beside Ribbon. The measured complete loader SHA256 is `BF25ABBECA037FE02BD5B1E7DB3F60913C56068D4BFB0DB2CF1542D938B40AEA`. The [source capsule](source-capsule.sha256), [whole-file diff](evidence/v422/loader-against-HEAD.diff), and [changed-span manifest](evidence/v422/ChangedSpan.json) retain that boundary. The [baseline reconstruction](evidence/baseline-loader-reconstructed.cs) mechanically removes that single literal from the captured final source and matches the pinned baseline hash; it is explicitly a reconstruction, not a new Git read by the documentation worker.

| Measured object | SHA256 / identity |
| --- | --- |
| Compatibility DLL | `0EA3111FDBB40C28512DAE2D727C2435AA68C06A64FD03BB451EDDB8C40E3B1F` |
| Compatibility PDB | `6A6C71834B9F614BC289025C603C1A1A4B0661FE19D97C90AF661E1F0B94C51F` |
| Compatibility MVID | `563e8129-cae0-4b82-8077-0a7c2efdbbd9` |
| Actual Manipulations DLL | `796A5B9C11876F98863D8F158DDE2DBA08424E70FD7E0B5EA6F3BA2E4FE741E8` |
| Actual Manipulations PDB | `89A8B89FCF5E8B0AD54BF2C159469F569DA9E045F8CE726FDB04B6DA14C043F4` |
| Actual Manipulations MVID | `286c66a1-781b-4ad8-87be-f67e0660ace2` |
| Focused producer DLL | `46884301403BFABCD0465152BF39B1C9AEAE49BA3683EC74EAF90584D4FEC36B` |
| Independent caller DLL | `2545C4D0E52EB796A7885856CD84EDD5E296D676CEC6253A0057CBF43B30429C` |
| Single raw Cobertura report | `871D8C9C9E87F8FDC011616CAC475D05925E55441826C6AC8EDE4F1D0E091C86` |

The actual Manipulations producer is `/workspace/scratch/inertia-v417/actor`, with `Manipulator2D` plus the four Inertia classes, totaling 56 public declaration rows; its internal validation helper is also in the complete PDB source scope. It is **not** the earlier same-version `0.1.0-preview.0.525` package leaf with 14 rows. The [525 package/consumer evidence](../manipulations-package-integration-2026-10-17/README.md) is a separate cohort. V422 exercises public `Manipulator2D` construction/getters to establish loaded owner behavior; it does not validate the additional Inertia contracts or establish a new Inertia package cohort.

The [PE/PDB/source receipt](evidence/v422/predicate-pe-pdb-source.json) binds the actual Compatibility actor to the full loader source. Complete CodeView GUID, stamp and age pairing and every portable-PDB source checksum are guarded, including generated source documents. Its predicate sequence point spans lines 55–57. The [gate receipt](evidence/v422/predicate-receipt.json) consumes the one raw report and includes all 16 reported branches on that expression in the denominator. The global collector summary (0.4% total, 84.9% Compatibility) is outside this changed-predicate claim. No report merging, branch exclusions or private predicate invocation supplies the result.

## Public cases and process provenance

The [observations](evidence/v422/manipulations-loader-v422-result-observations.json) contain 48 rows: the real Default preload and 47 public host calls. The independent caller uses public assembly/context APIs and `Manipulator2D`; private-method metadata is read only to bind source and sequence points. Passing cases establish:

- Full and simple canonical names select the actual app-local owner in fresh isolated contexts, with exact path, identity, bytes and MVID. The Default preload remains separate, and missing known owners fail despite that preload.
- The current-RID `runtimeTargets` fixture maps the exact distinct `mapped/` path. Public `AssemblyDependencyResolver` preflight checks the path before host invocation. A separate app-local owner takes precedence over that mapped path; cases without mapping require a null resolver result.
- Existing WindowsBase, PresentationCore, PresentationFramework, System.Xaml, Ribbon, RPF prefix and approved full Extensions behavior remains exercised, including Extensions case handling. Ordinary framework fallback, unknown names, an unknown same-basename decoy, ordinal case/prefix controls, and first/middle/last same-length near misses cover the remaining predicate alternatives.

The [loaded-assembly audit](evidence/v422/manipulations-loader-v422-result-observations.json.audit.json) binds observations to the fixture manifest. The [producer's kernel-lineage evidence](evidence/v422/manipulations-loader-v422-result-observations.json.lineage.json) records the live Linux chain **producer 536767 → collector 536740 → launcher 536731**, with `/proc` PID/PPID, start ticks, executable, command line and shared boot ID. The launcher independently verified this chain and the producer DLL path/SHA256/MVID, then wrote [atomic acceptance](evidence/v422/manipulations-loader-v422-result-observations.json.lineage-accepted.json) before public cases began. Different collector and producer PIDs are accepted only through that verified live ancestry.

The [restoration receipt](evidence/v422/manipulations-loader-v422-result-restoration.json) has `ExitCode=0`, `timedOut=false`, no lineage failure, and `lineageUnchanged`, `unchanged`, `sourcesUnchanged`, `manifestUnchanged`, `restoredBindings` and `restoredHarness` all true. Its inventories cover 162 immutable actor, runner and fixture files; the fixture retains 67 original producer/source inputs. Actor and runner Compatibility bytes, source documents, original producer files and harness binaries were checked before, during and after collection. The 180-second process-tree watchdog was not triggered.

## Attempts and retained failures

| Attempt | Result and implication |
| --- | --- |
| V411 | Failed at `manipulations-resolver-mapped-only` after the Default preload and two successful public local cases. An ordinary `runtime` asset was flattened by native host probing, so the mapped subdirectory was not resolved. The launcher also incorrectly assumed producer PID equaled collector PID and failed with that diagnostic. Collection exit code 2; all five original restoration flags true, timeout false. Failed observations, audit, reports, manifests and logs are preserved under [V411](evidence/v411/). No complete predicate result is claimed. |
| Corrected V414 source | Uses RID `runtimeTargets`, public resolver preflight, and independently verified live kernel lineage. The executable source freeze binds those corrected files. |
| V415 strict harness builds | Caller, Pack and Launcher built successfully with warnings as errors, zero warnings and zero errors. Their immutable outputs remain under `/workspace/scratch/manipulations-loader-v415-tools`; logs and exit codes are [retained](evidence/build-logs/). |
| V415 Pack | **Failed** because root selected the old Manipulations producer after rebuilding Manipulations following a commit; MinVer changed generated `RPF.Input.Manipulations.AssemblyInfo.cs`, so its current source checksum disagreed with the old producer PDB. This was root's producer-path mistake. The exact-source guard rejected it; there was no result waiver. The [failure log](evidence/build-logs/pack-v415.log) is retained. |
| V422 Pack, Focused, collection, gate | Root selected the current actual `/workspace/scratch/inertia-v417/actor` producer. Pack passed; Focused built strictly with zero warnings/errors; collection and gate passed. Each exit code/log is retained. |

V422's fixture records `currentHead=4d8c858fbd62ee0c4827bcced217dede67c5712e`; its loader diff is nonempty. This establishes the **precommit** exact-source Pack guard. The harness accepts either the whole pinned baseline or its exact committed addition, but a successful Pack replay after committing that addition is a separate gate and is not asserted by V422.

## Evidence and verification

The evidence directory retains both attempts' stdout/stderr, observations/audits, full assembly/source/restoration manifests, V422 lineage and gate receipts, all available loader build/pack/collection/gate logs, and raw reports. Each `raw-reports.tar.gz` contains the unchanged Cobertura XML, TUnit JSON and HTML report. The two archives together are under 0.5 MB. The approximately 54 MB actor/runner binaries are retained at their measured external paths rather than duplicated here.

The source capsule holds **46 exact files** from the union of the launch manifest's sources and fixture producer PDB/source inputs: every harness source/project/props/targets file, original README and freeze, complete loader and related Compatibility sources, current Manipulations source documents, generated intermediates and the external TUnit generated namespace. [Original path-to-hash mapping](evidence/source-origin-hashes.json) preserves their absolute origins. Generated files are evidence snapshots; copying them into a new build does not replace the producer pairing requirements.

From this directory, these read-only checks verify the portable archive and retained source capsule:

```sh
sha256sum -c SHA256SUMS
sha256sum -c source-capsule.sha256
tar -tzf evidence/v422/raw-reports.tar.gz
tar -xOf evidence/v422/raw-reports.tar.gz coverage.cobertura.xml | sha256sum
```

The final command must print `871d8c9c9e87f8fdc011616cac475d05925e55441826c6ac8ede4f1d0e091c86`. When the retained external trees are available, these checks also verify all recorded runtime files, original inputs and strict tools; the documentation worker performed them successfully and retained their [verification outputs](evidence/retained-trees-verification.txt):

```sh
sha256sum -c retained-trees.sha256
sha256sum -c retained-originals.sha256
sha256sum -c retained-tools.sha256
```

## Root replay recipe

Preserve the producer intermediate/source trees and matching generated files. A rebuild that changes a PDB document requires matching rebuilt producer outputs and fresh evidence names; do not bypass a checksum failure. The captured sources and `SourceFreeze.json` are the execution contract. Root's successful packaging inputs were:

```text
dotnet /workspace/scratch/manipulations-loader-v415-tools/pack/ManipulationsLoaderPackV390.dll
  /workspace/ReactivePresentationFoundation
  /workspace/scratch/manipulations-loader-v415-tools/caller
  /workspace/scratch/manipulations-loader-v390/compatibility
  /workspace/scratch/manipulations-loader-v390/framework
  /workspace/scratch/inertia-v417/actor
  NEW_EXTERNAL_ROOT
```

Build the captured `Focused.csproj` strictly into `NEW_EXTERNAL_ROOT/runner`, with `ActorDir=NEW_EXTERNAL_ROOT/actor`. Then launch the unfiltered collector through the separately built launcher, using fresh external result paths:

```text
dotnet /workspace/scratch/manipulations-loader-v415-tools/launcher/ManipulationsLoaderLauncherV390.dll
  NEW_EXTERNAL_ROOT/actor NEW_EXTERNAL_ROOT/runner NEW_EXTERNAL_ROOT/fixture
  /workspace/ReactivePresentationFoundation NEW_EXTERNAL_RESULT_PREFIX
  --coverage --coverage-output-format cobertura
  --coverage-output coverage.cobertura.xml --results-directory NEW_EXTERNAL_RESULTS
```

Finally use the existing `validation/ChangedCodeCoverage` gate with `--source-root /workspace/ReactivePresentationFoundation`, `--report NEW_EXTERNAL_RESULTS/coverage.cobertura.xml`, `--receipt NEW_EXTERNAL_RESULTS/predicate-receipt.json`, and `--manifest validation/ManipulationsLoaderActualV390/ChangedSpan.json`. Require both percentages to be at least 98%, then review the unfiltered reports, complete source/PE/PDB pairing, live lineage and pristine restoration receipts together. Linux `/proc` and the pinned .NET SDK `11.0.100-rc.2.26504.105` are prerequisites for this profile. The measured test target was net10.0 on Linux x64.

Root subsequently ran the unchanged Pack tool and actual producer inputs against committed loader source at `60ffb8e6`. The fresh V431 postcommit replay passed with exit 0 and an empty `loader-against-HEAD.diff`; its source/PE/PDB guard and committed baseline/head receipt are retained in `evidence/v431-postcommit/`. This supplements the original V422 precommit runtime collection without claiming another test run or new coverage.
