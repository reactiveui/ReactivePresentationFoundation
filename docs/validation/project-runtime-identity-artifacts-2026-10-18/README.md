# Project runtime identity: artifacts task loading — 18 October 2026

Status: source correction, strict build, eight regressions, full task suite and net10.0 repository integration passed; source-only sealing and independent extraction review passed. This source-only documentation proposal inspected root's original receipts and logs. It executed no builds, managed programs, tests, authored scripts, syntax checks or Git operations and wrote no live repository files.

The [consumer build guide](../../consumer/build-and-publish.md#repository-builds-with-artifacts-output) describes the practical restore/build requirements. This follow-up changes task-path registration and bootstrap properties in `Directory.Build.targets`; it adds no production C#. It does not change the runtime-version repair algorithm documented in the [earlier record](../project-runtime-identity-2026-10-18/README.md).

## Distinct observed failures

| Evidence | Actual result | Meaning |
| --- | --- | --- |
| `/tmp/family-v2772-main-build` | Exit 1; 26.54 s process elapsed; `MSB4062` loading the repair task from legacy `build/tasks/SystemWindowsExtensionsOwner/bin/Release/net8.0/RPF.System.Xaml.Build.dll` | Original repository integration failure with `UseArtifactsOutput=true` and explicit `/tmp/family-main-artifacts-v2772` root. |
| `/tmp/artifacts-v2807-before` | Exit 1; 6.54 s process elapsed; `NETSDK1004` for owner `obj/project.assets.json` | Fresh baseline restored artifacts intermediates, then bootstrap forced `UseArtifactsOutput=false` and looked in legacy intermediates. This is a real failure, but it does **not** reproduce the original `MSB4062`. |
| `/tmp/artifacts-v2807-after` | Exit 0; 6.97 s process elapsed; build reports 0 warnings/errors and 6.71 s | Fresh proposed explicit-root closure loaded the real repair task from its registered artifacts path and repaired the synthetic dependency file using a real reference DLL. |

All three receipts report `TimedOut: false`. The original integration failure is context, not a passing integration gate. The clean before/after pair establishes a bounded bootstrap correction across different observed failure and success outcomes; it cannot be described as an isolated reproduction of the original error code.

The clean closures are `/tmp/artifacts-v2807-before-source` and `/tmp/artifacts-v2807-after-source`. Each consumer declares `TargetFramework=net10.0` in its own project; neither command passes a global consumer TargetFramework to the isolated `net8.0` task project. Root invoked `msbuild -restore -t:LoadTaskProbe` with Release configuration, explicit artifacts mode/root, one MSBuild node, disabled node reuse/shared compilation, diagnostic logging and a binary log. Exact arguments, durations and output paths are in each `receipt.json`.

The passing diagnostic log explicitly records loading `RPF.System.Xaml.Build.RepairProjectRuntimeIdentity` from `/tmp/artifacts-v2807-after-source/artifacts/bin/SystemWindowsExtensionsOwner/release/RPF.System.Xaml.Build.dll`. The probe invokes that real task on `consumer.deps.json` with `/tmp/family-main-artifacts-v2772/bin/RPF.Presentation.Tests/release_net10.0/WindowsBase.dll` as the actual reference. The initial `WindowsBase.dll` entry has `assemblyVersion: "0.0.0.0"`; the final entry has `assemblyVersion: "10.0.0.0"`. Its `fileVersion` remains `"0.0.0.0"`, matching this reference's numeric file version. This synthetic deps document is a task-input probe, not a consumer application launch or a runtime binding oracle.

## Corrected behavior and executed acceptance

Production source: `/tmp/artifacts-task-path-v2795/proposed/Directory.Build.targets`. Final test source: `/tmp/artifacts-test-style-v2824/ProjectRuntimeIdentityTaskLoadTests.cs`, installed at `tests/RPF.Build.Tasks.Tests/ProjectRuntimeIdentityTaskLoadTests.cs`. Legacy registration and the existing external missing-task-file guard remain. Explicit artifacts roots are retained; implicit SDK roots use the task owner's nearest isolated props directory. The bootstrap receives the registered output path and inherits artifacts globals as restore did. It no longer forces legacy mode or promotes consumer-local mode/root properties to child globals.

The supported standard layouts are:

| Mode | Configuration | Task output and restore behavior |
| --- | --- | --- |
| 1: legacy | Artifacts output disabled | Owner `bin/Release/net8.0/`; restored owner `obj/project.assets.json`. |
| 2: explicit artifacts | Global `UseArtifactsOutput=true` and absolute `ArtifactsPath` | Selected root holds owner artifacts output and restored intermediates. |
| 3: implicit artifacts | Global `UseArtifactsOutput=true`, SDK default root | Owner's isolated props directory supplies its artifacts root. |
| 4: root-props-only opt-in | Root `Directory.Build.props` sets `UseArtifactsOutput=true` | The isolated owner does not inherit that local property during restore, so its assets stay in owner `obj/`. A fallback owner build writes the DLL at the registered owner artifacts location; a second owner build can occur. |

Eight executed regression cases cross these four modes with normal project-reference builds and bootstrap-only builds. Every case starts without a task DLL, loads the real production `UsingTask`, checks repaired JSON against independent reference metadata, verifies registered DLL and restored owner assets paths, and checks that a second preparation preserves an existing DLL's timestamp. The final test refactoring preserved these assertions and both MSBuild invocations. Its `CallerFilePath` source lookup was retained at the original source path; it requires that checkout path and no source-path remapping.

| Root evidence | Actual result |
| --- | --- |
| `/tmp/artifacts-final-review-v2805/REVIEW.md` | Source ready for the four standard layouts; source review only, not execution. |
| `/tmp/artifacts-v2831-main-build` | Strict Release build passed, 0 warnings/errors; exit 0, 8.10 s process elapsed. |
| `/tmp/artifacts-v2833-eight-regressions` | 8/8 passed, none skipped; exit 0, 20.86 s process elapsed. |
| `/tmp/artifacts-v2834-full-suite` | 36/36 passed, none skipped; exit 0, 18.86 s process elapsed. |
| `/tmp/artifacts-v2837-main-net10-integration` | Timed out at 180.12 s, exit 137; retained unsuccessful attempt. |
| `/tmp/artifacts-v2844-main-net10-integration` | Repository presentation-test project net10.0 build passed, 0 warnings/errors; exit 0, 73.48 s process elapsed, no timeout. |

The successful integration used the explicit artifacts root `/tmp/family-main-artifacts-v2772`. Root removed the prior task DLL/PDB into root-owned temporary retention before rebuilding. Actual stdout records `ROOT_TASK_REGISTRATION=/tmp/family-main-artifacts-v2772/bin/SystemWindowsExtensionsOwner/release/RPF.System.Xaml.Build.dll`. This establishes successful build integration after the timeout; it does not claim presentation tests or a consumer application ran. Exact commands and timings are retained in the receipts; the successful test runs use the net11.0 test host and net10.0 probe consumers with a net8.0 task owner.

Production C# changes are zero lines. Managed line/branch coverage for this XML-only production change is N/A; no 98% coverage claim is fabricated. The eight task-loading regressions provide executed behavioral evidence for the MSBuild configurations. Existing C# task coverage from the earlier record does not measure the XML.

Executed evidence is Linux with SDK `11.0.100-rc.2.26504.105`, with required net8.0/net10.0 packs available locally. Windows, other SDKs, arbitrary `ArtifactsProjectName`, `ArtifactsPivots`, `IncludeProjectNameInArtifactsPaths`, props-local `ArtifactsBinOutputName`, relative roots and consumer RIDs remain outside this bounded result. In mode 4, custom output settings can diverge from the registered path and require additional owner work; the pass applies to the standard layout above. No Windows behavior, complete WPF parity, all-framework repair execution, packaged-consumer import behavior or publish matrix is established.

## Retention and readiness

Original receipts, logs, binary-log identities, clean closure source, final production/test source and final documents must be retained and bound to the accepted revision before publication. Source-only sealing and independent extraction review passed. The separate acceptance below supersedes the immutable archive snapshot's preapproval archival status; no broader execution or platform scope is inferred. Root owns execution, evidence retention, final acceptance and Git operations.

## Durable acceptance

The [source-only archive](evidence.tar.gz) has SHA-256 `9f4ca1ed12410d207821130b65734e76a62b3dfa1707d5ce9df8acd92e1e98c6` (158,688 bytes). [Independent review v2856](independent-review-v2856/REVIEW.md) passed exact extraction, all 93 files, 92 internal hashes, 95 physical input pins, current source, documentation and execution-receipt checks. [Postseal acceptance](acceptance.json) closes the pending archival/approval statements in the preserved preapproval snapshot without changing the sealed archive.
