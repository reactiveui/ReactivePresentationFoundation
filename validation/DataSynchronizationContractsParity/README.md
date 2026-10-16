# Data synchronization contracts parity record

This focused validation covers `CollectionSynchronizationCallback` and `ValueUnavailableException`, with the API guide in [docs/data-synchronization-contracts.md](../../docs/data-synchronization-contracts.md).

## Result

The independently frozen worker-v55b run passed, and the independently recorded root-v55b review also passed. Both compared the actual `PresentationFramework.dll` with the genuine public Windows Desktop 10.0.12 runtime and checked public API metadata against `Microsoft.WindowsDesktop.App.Ref` 10.0.13. These are distinct baselines: 10.0.12 is the genuine runtime oracle; 10.0.13 is the canonical reference pack. The SDK used to run the validation was `11.0.100-rc.2.26504.105`, not the target runtime.

All 49 genuine public oracle rows matched. The observations include null, empty, and explicit messages across cultures; typed and derived exception behavior; the protected formatter constructor exercised by a derived consumer; serialization and inherited exception state; delegate consumer integration; multicast invocation; and legacy asynchronous delegate APIs. The callback has the four runtime-defined delegate methods (`.ctor`, `Invoke`, `BeginInvoke`, and `EndInvoke`); the PE/PDB body audit confirms each has RVA 0 and zero sequence points, so method-body coverage is not applicable.

The focused actual-product run used strict producer PF55b: 45.06 seconds, zero warnings, and zero errors. Worker-v55b passed one focused test in a plain invocation and one in a coverage invocation. Its single unfiltered actual-DLL Cobertura report covers the complete `ValueUnavailableException.cs` file: 8 of 8 executable lines (100%), with 0 of 0 branches (not applicable). The independent root-v55b run also passed one test in each invocation and recorded the same whole-file coverage result. These figures describe the actual product DLL report, not coverage of the separate genuine-oracle consumer.

## Frozen identities, source history, and restoration

The accepted source freeze is [`records/source-freeze-pf55b.sha256`](records/source-freeze-pf55b.sha256): callback SHA-256 `33625ccb3d7ddd246e39a03e389c941e9eec2156c38de2bd30091c1d58eb0d27` and exception SHA-256 `a9d238a1faecdb6f962584e84352a0ed1f6068b5df4fbc0923ac27d26c0a4904`. The genuine oracle is the official Windows Desktop 10.0.12 `PresentationFramework.dll` (SHA-256 `2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID `1448376b-42a6-4f5a-a823-636433cb698d`). The actual actor is `artifacts/pf-foundations-composed-v55b/actor/PresentationFramework.dll` (SHA-256 `6832910aa05bfdf76c7bece84e421d6685167a0b18ff6cf9950310cf2dec9fb9`, MVID `93981b2a-52ae-4866-a8e3-f289be3e012b`). The frozen canonical consumer is [`records/frozen-caller/DataSynchronization.Genuine.dll.gz`](records/frozen-caller/DataSynchronization.Genuine.dll.gz), with its matching PDB alongside it. Runtime evidence records loaded paths, hashes, and MVIDs; both verification receipts report that pinned originals and recursive actor/runner copies were restored.

The pre-repair source freeze is retained in [`records/source-freeze-before-pf55-repair.sha256`](records/source-freeze-before-pf55-repair.sha256). The [initial strict producer log](records/product-build-v55-initial/pf-build.log.gz) reported SST1116 for the callback declaration; the source was corrected, producing the accepted callback hash above, and the producer then succeeded under PF55b. The post-repair analyzer receipt is [`records/source-analyzer-pf55-repair.log.gz`](records/source-analyzer-pf55-repair.log.gz). Acceptance claims refer to the successful frozen worker-v55b run and the independently completed root-v55b review.

Source hashes, actor and caller identities, runtime binding, and restoration receipts are recorded in [`records/worker-v55b/verification.json`](records/worker-v55b/verification.json), [`records/worker-v55b/prelaunch-manifest.json`](records/worker-v55b/prelaunch-manifest.json), and the corresponding files under [`records/root-v55b`](records/root-v55b/). The worker coverage receipt is [`records/worker-v55b/coverage-receipt.json`](records/worker-v55b/coverage-receipt.json); the root receipt is [`records/root-v55b/coverage-receipt.json`](records/root-v55b/coverage-receipt.json). The flattened compressed Cobertura reports are [`records/worker-v55b/coverage.cobertura.xml.gz`](records/worker-v55b/coverage.cobertura.xml.gz) and [`records/root-v55b/coverage.cobertura.xml.gz`](records/root-v55b/coverage.cobertura.xml.gz); each receipt hash is for the uncompressed XML. Raw JSON and compressed evidence preserve the complete observations.

## What was checked

- Public metadata for both declarations against the .NET 10.0.13 reference contract and all 49 public observations from the genuine .NET 10.0.12 runtime.
- `ValueUnavailableException` message and `HResult` behavior, inner exception, derived type, protected formatter constructor, serialization round-trip, and inherited exception state.
- Callback parameter types and consumer invocation behavior for read and write access, multicast delegates, and the legacy asynchronous delegate methods.
- Actual PE/PDB delegate method body metadata, exact loaded assembly paths and MVIDs, and restoration of pinned actor and recursive runtime files.
- One complete, unfiltered actual-DLL coverage report and whole-file coverage gate for `ValueUnavailableException.cs`.

These declarations do not implement collection synchronization or a binding pipeline. The callback alone does not provide locking, cross-thread UI marshalling, rendering, or native behavior. Native platform execution was not tested.

## Reproduction

From the repository root, using the frozen actor and the validation runner built with SDK `11.0.100-rc.2.26504.105`, invoke the verifier with a fresh evidence directory:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet \
  validation/DataSynchronizationContractsParity/Verify/bin/Release/net10.0/Verify.dll \
  /workspace/ReactivePresentationFoundation \
  /workspace/ReactivePresentationFoundation/artifacts/pf-foundations-composed-v55b/actor \
  /workspace/ReactivePresentationFoundation/validation/DataSynchronizationContractsParity/records/review
```

The frozen worker result, including focused build, plain and coverage invocations, metadata, same-process observations, and restoration evidence, is under [`records/worker-v55b`](records/worker-v55b/). The independent root review is under [`records/root-v55b`](records/root-v55b/). Provenance, source hashes before and after the producer repair, genuine runtime observations, and the frozen consumer artifacts remain in `records/`.
