# Generic forwarder download deduplication — 2026-10-18

Commit `5d8de9ec` introduces `RPFDeduplicateGenericForwarderDownloads` in `build/PresentationCore.GenericForwarders.props`. Local Linux graph checks of the retained props snapshots confirm that it replaces the SDK-generated current-framework WindowsDesktop download and the existing forwarder download with one item containing the three reviewed versions. It runs after `ProcessFrameworkReferences` and before `CollectPackageDownloads`. The pinned versions remain `8.0.32`, `9.0.21` and `10.0.13`; compiler input paths, hashes, aliases and file checks are unchanged. This is build XML with no executable C#/Rust production-body change; executable line/branch change coverage is inapplicable.

The corrected props snapshot is retained from `247e8bd5c3625cce578fc0774d8619c0062a197e`, which inherits the deduplication change; the baseline snapshot is from `178819a4a898b68519616c38c87adc680eabeb7a`. The original `source/pins.txt` preserves those snapshot identities. These checks exercise the selected build-file contents and production import graph, not a full build of the entire `5d8de9ec` Git tree.

## Local graph evidence

Root ran the isolated fixture with SDK `11.0.100-rc.2.26504.105` (MSBuild `18.12.0-1.26504.105+820230c38`) using `GenerateRestoreGraphFile`. The fixture enables Windows targeting and deliberately points `NetCoreTargetingPackRoot` at an absent private directory. It injects neither a synthetic WindowsDesktop download nor a WPF framework reference. A fixture assertion requires an actual SDK-generated WindowsDesktop request in every inner framework. Captures immediately before NuGet collection distinguish raw duplicate inputs from a graph that NuGet may itself deduplicate.

| Inner framework | SDK-generated WindowsDesktop version | Before: raw WindowsDesktop items | After: raw WindowsDesktop items | After graph |
|---|---|---|---|---|
| net8.0 | 8.0.32 | 2 | 1 | Exactly the three reviewed pins |
| net9.0 | 9.0.21 | 2 | 1 | Exactly the three reviewed pins |
| net10.0 | 10.0.13 | 2 | 1 | Exactly the three reviewed pins |
| net11.0 | 11.0.0-rc.2.26504.105 | 2 | 1 | Exactly the three reviewed pins |

The baseline emits `NU1505` for all four frameworks. The corrected graph generation completes with zero warnings/errors and no `NU1505`; the C# validator confirms one raw WindowsDesktop item and exactly the three pinned graph downloads in each framework. For net11.0, the reviewed forwarder contract remains net10.0, so the extra SDK-generated net11.0 WindowsDesktop download is removed from these requirements.

The initial fixture invocation failed with `NETSDK1226` because the deliberately absent targeting-pack root also hides net11.0 prune-package data. Both successful comparison runs therefore use fixture-only `-p:AllowMissingPrunePackageData=true`. This is a fixture accommodation, not a product correction or evidence of a product failure. The initial failed run is retained alongside the successful comparison.

Root also generated the actual `RPF.PresentationCore` production-project graph with `EnableWindowsTargeting=true`, without that fixture-only flag. The original retained graph validator confirms all three pinned downloads for net8.0, net9.0, net10.0 and net11.0. An initial attempt to execute that file-based validator inside the repository failed its inherited repository analyzer rules. Root reran the exact original private validator outside the repository successfully; product analyzers were not disabled. Those validator-compilation diagnostics do not invalidate the separately generated graph.

## Evidence and acceptance boundaries

Retained source snapshots, fixture and C# validators accompany the before/after graphs, per-framework generated/raw captures, graph-generation logs and validator logs. The successful comparison is root's `dedup-restore-v1870` run; the actual graph is `dedup-restore-v1869-actual.graph.json`, validated by `dedup-restore-v1872-actual-validation.log`. Initial `dedup-restore-v1866-before.log` and `dedup-restore-v1869-actual-validation.log` preserve the fixture and validator setup failures described above. The evidence seal pins the retained bytes.

These are local restore-input graph checks. They do not materialize packages, verify fresh-cache files or hashes, compile the product, or establish Windows build/pack/dashboard success. The [00:12 UTC external report](../dashboard-build-report-2026-10-18/README.md) tests older source `eaaa28d5`; it does not verify this incoming change. Fresh-cache materialization and a later Windows report at a source containing the correction remain pending. No network or SDK cause is established for the earlier missing compiler inputs.

Windows clipboard remains **OPEN / runtime acceptance HOLD**, cause **UNKNOWN**. The earlier `RichTextBox.Copy()` Open / Win32 5 / native -6 failure and the five external Servo engine failures remain unresolved. This graph work supplies no new runtime observation. The next approximate report publication check is 2026-10-18 03:12 UTC; this is a cadence estimate, with no polling or automation installed by this documentation.
