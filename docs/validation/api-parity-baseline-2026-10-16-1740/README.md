# API baseline provenance — 16 October 2026, 17:40 UTC

Frozen capture time: `2026-10-16T17:39:29.8733486+00:00`. Capture HEAD: `088f403d7b2dd6e4cf79c7e42e01cb1b23523bdf`, with a dirty working tree and 1,141 source fingerprints, including pending ContentFocus and concurrent presentation/platform changes.

This is a selected-binary snapshot. The six frozen DLLs match the selected own-project Release .NET 10 outputs; all 22 original reference and six producer path/length/SHA-256 guards remained unchanged before and after capture, scan, plan and summary. Source fingerprints and HEAD do not establish source-to-binary correspondence. No producer build or functional test was run for this refresh.

## Frozen products

| Assembly | SHA-256 |
| --- | --- |
| `RPF.Core.dll` | `ef882dce4759ef38504ddfbf6b26769633504fccd85589073c903c13d1aa630b` |
| `RPF.WindowsBase.dll` | `2e537dfc147cb726a71ef08f2b0ad0d07284b8c5b334fd81021d66025a8b2c34` |
| `WindowsBase.dll` | `a8db641d5ee15a6e24675d0422e6127f18f4be35fdebcd455af773ed539a76a9` |
| `PresentationCore.dll` | `ce9bbfc1c6ffc46e95767944bc18f40862e435f74d5641333b975d2454ed7be6` |
| `PresentationFramework.dll` | `b54ef116722c346140cd0627c3f4ca288fd41a91c119db3c4ff4340e4375640e` |
| `System.Xaml.dll` | `df9552d203578b19727063f75388e8448fed5df8e225dba6d1b7b806c5911e12` |

The reference scope is 22 Microsoft.WindowsDesktop.App.Ref 10.0.13 assemblies, with Microsoft.NETCore.App.Ref 10.0.13 for dependency resolution. Root independently verified the guarded inputs and evidence, recomputed byte-identical summary and worklist outputs, and ran a fresh SupportingAudit with a byte-identical independent summary. No Microsoft implementation bodies were read or executed.

## Retained compact receipts

- [Published summary](../../api-parity-baseline-2026-10-16-1740.json): 453/2,428 present types, 6,057 SDK-key and 5,794 strict matches out of 37,100 reference rows. The [worklist](../../api-parity-worklist-2026-10-16-1740.json) contains 2,428 nodes and 1,557 edges, with zero types certified complete. WebBrowser and BrowserInteropHelper remain user-owned excluded work.
- [Core manifest](core-inputs.json) and [expanded manifest](expanded-inputs.json): exact candidate/reference and evidence guards.
- [Source provenance summary](source-provenance-summary.json): captured status, producer mappings and timestamps; the full 1,141 fingerprints remain in the raw capture.
- [Original inputs before](original-inputs-before.json), [after](original-inputs-after.json) and [stability result](input-stability-result.json): unchanged input and frozen-copy evidence.
- [Execution receipt](execution.json), [consumer commands](capture-commands.json) and [tool identities](tool-identities-after-execution.json): metadata execution scope and consumer identities.
- [Raw artifact hashes](raw-artifact-hashes.json): guards for raw artifacts without duplicating binaries or large audit JSONL files.
- [Root verification](root-verification.json): independent comparison results and hashes of root review artifacts, including the fresh audit.
- [Retained metadata hashes](retained-metadata.sha256): integrity receipt for compact files here.

The capture attached no producer build receipts. Separate ContentFocus product-build and System.Xaml attribute strict-build records are now available as compilation context; they are not retroactively treated as capture inputs or proof that every dirty source produced the frozen binaries.

The [raw capture](../../../artifacts/api-parity-baseline-2026-10-16-1740/) retains binaries, full provenance and audit rows; [root review artifacts](../../../artifacts/root-api-baseline-review-v4/) retain the independent scan. These ignored artifacts require separate preservation when sharing. Use the [reproduction instructions](../../../validation/ApiBaseline/README.md) for a fresh observation. Strict keys do not cover all custom attributes, nullable annotations or behavior; these counts are not a functional parity percentage. The older 16:30 and 420-type snapshots remain unchanged.
