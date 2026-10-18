# Give-feedback event root results

Root accepted this bounded carrier/delegate cohort on 18 October 2026. Raw evidence is retained under [`Evidence/root-v3826`](Evidence/root-v3826/). Its 85-file manifest has SHA-256 `7d1eac068108e3a11a204477fed47d90c608480428bfe60afb1e060dc2b1210a`. Every ignored evidence extension is force-added during staging, and the final tracked inventory must match `Evidence/root-v3826/MANIFEST.sha256`.

## Bound repository inputs

| Input | Bytes | SHA-256 |
| --- | ---: | --- |
| `src/RPF.PresentationCore/GiveFeedbackEventArgs.cs` | 3,743 | `d77f7b17e86b5b75eab69636893a3a6f46f77c3cc7a776f3563ad6f00d7d6592` |
| `src/RPF.PresentationCore/GiveFeedbackEventHandler.cs` | 1,073 | `84103768f1bd979c793aa0e153628191c95a412511d1b5626be6fd603f0349a1` |
| `tests/RPF.Presentation.Tests/GiveFeedbackEventArgsTests.cs` | 20,073 | `f0eb4c00330d1e91b9ff96947f7160e94090eaf9b887bc970d09cbc6038beb07` |
| Focused project | 771 | `a0826159e1922ca16482e8d6e08bdac0e70f5a5a5ce51fab5237da2c5f5806bb` |
| Tracked coverage selector | 121 | `24286cbeb08ca91105b399fa4973a50988db8220a4e3381353ab54943ef3c7d9` |

Collision inspection found no prior live declarations. The helper-bearing v3767 source is absent. The final type declares only its internal constructor, two mutable fields, two properties with three explicit accessors, and the dispatch override.

## Strict multi-target builds

All four actual owner builds used Release, warnings as errors, repository analyzers, SHA-256 checksums, one MSBuild worker, no shared compiler, and isolated artifacts. Each passed with zero warnings and errors.

| TFM | DLL SHA-256 | PDB SHA-256 | MVID |
| --- | --- | --- | --- |
| `net8.0` | `553264b5ff8642a65ea72aa218cfb928a3eb5a53590a620599e1a0a7ab20f278` | `91bb4630a6bb5e89a85f79f97f13a5d602fa194f40aa5f0b92103e92be542320` | `7101a5a6-4396-43f7-9f23-d2d4358632a3` |
| `net9.0` | `d29307757cba40d6ac96123194a6ea9d381af3a557a1e709f3b4b76f33ebc067` | `dbd3b404a2784586798fb44825c87ad674cacc8bbb01784328a11547018fbcb1` | `c848c639-4378-468d-b56a-1ad2ba1fb5f9` |
| `net10.0` | `5cf484d8f0cdd0a947e89e4843cba2a9c91a7d3948afd910a472863aadd1393c` | `14881663e6b940b761519ebf36b7b04056c9e14c8da3bb148cb0f5c7e9678c5d` | `2e5f34b4-54a2-4328-aff9-f192674db5b3` |
| `net11.0` | `307c452991464e0b2922d19e92d0b076aebcfb02629ec7d8adec3752ade6e5a3` | `730e0e12fa4e39ee3025b34ab978ee57235ddb4d95c900742eba42c9d71fc989` | `cab74d12-9a94-40c6-a57f-57305919f9d1` |

Every candidate reports `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`.

## Focused behavior and declared shape

The focused executable ran on Debian Linux with Microsoft.NETCore.App 10.0.13. It discovered exactly five tests: **5 passed, 0 failed, 0 skipped**.

The tests cover all 16 allowed masks, four representative undefined masks, both initial Boolean states, setter round trips, independent state, sender and payload identity, null sender, multicast order, visible handler mutation, wrong and null handler failures, handler exception identity, nullable-oblivious signatures, exact internal/private payload shape, and all generated delegate members.

## Coverage

The retained raw Cobertura report has SHA-256 `aab1863ca2c098105d8934dfd65a6e9e68d5155f41111c12323b6ff5de7bcc56`. The tracked complete-file selector and repository `ChangedCodeCoverage` gate produced receipt SHA-256 `ff77d7a7432e053908d077eba14a429be305e4a0b3ec25f1d66308917e246dfa`.

| Product file | Lines | Branches | Result |
| --- | --- | --- | --- |
| `GiveFeedbackEventArgs.cs` | 16/16 (100%) | 0/0 (N/A) | PASS at the 98% threshold |
| `GiveFeedbackEventHandler.cs` | declaration-only N/A | declaration-only N/A | Bound by source hash and exact delegate metadata test; confirmed absent from Cobertura |

Coverage execution used its own isolated product output. The strict build artifacts retained above were not instrumented.

## Genuine WPF metadata

| Actor | DLL SHA-256 | MVID |
| --- | --- | --- |
| WPF 10.0.13 REF | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` | `bdcaeba9-f472-4daf-93fa-96278e75bfdb` |
| WPF 10.0.13 win-x64 runtime | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` | `6cb5dedb-eea3-4832-9a08-c0225e9ff82f` |
| Final strict `net10.0` candidate | `5cf484d8f0cdd0a947e89e4843cba2a9c91a7d3948afd910a472863aadd1393c` | `2e5f34b4-54a2-4328-aff9-f192674db5b3` |

Reference, runtime, and candidate raw profiles are each 1,405 bytes with SHA-256 `c2f2d9db3cd4cd9b8fd1369bbb8e4b5dd269081def6764e49a731a39022d2352`. Both exact diffs are empty. Six mutation controls independently changed the event-args type, `Effects` property, and handler type against both genuine actors; every comparison rejected its mutation.

The runtime actor came from package SHA-256 `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`, and metadata loading used its complete extracted desktop closure. Focused reflection covers internal/private dimensions that the public profile intentionally omits.

A separate C# inspection enumerated custom attributes on both selected types and every declared constructor, field, property, method, parameter, and return row. It passed with no emitted `SuppressMessageAttribute`, confirming that analyzer-only source suppressions do not alter the accepted Release metadata.

## Package result

Strict packing passed with zero warnings and errors and created `RPF.PresentationCore.0.1.0-preview.0.817.nupkg`, SHA-256 `7fd20a56b717939c13182bc3a1389c5a39de6feea1b33de7f54539f9f1ee10cb`.

The archive contains `PresentationCore.dll` assets for all four target frameworks. A C# metadata inventory confirmed both selected type definitions in each asset. The embedded package README has SHA-256 `250041cd0713d43af6eab578ed2c683633bc63c711cb75dbeb93ed4239047827` and is byte-identical to the owner README used by the pack. Dependency groups for every TFM retain `RPF.Input.Manipulations`, `RPF.System.Xaml`, `RPF.WindowsBase.Canonical`, and `ReactiveUI.Primitives`.

## Disposition and boundary

The accepted claim covers managed storage, mutation, typed dispatch, exact declared shape, four-target compilation, package inclusion, and the recorded metadata actors. It does not cover drag-event registration or production, a drag loop, cursor selection, pointer or device integration, rendering, native behavior, RPF execution on Windows, or complete WPF drag-and-drop behavior.

The evidence directory includes source authority, license, genuine actors, candidate binaries and PDBs, build receipts, raw test results, raw Cobertura, coverage receipt, raw metadata, mutation controls, package, inspection source/results, and environment identity. The final staging gate force-adds ignored evidence formats and verifies that every manifest row is tracked.

