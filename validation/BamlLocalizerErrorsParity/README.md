# BAML localizer errors parity record

This focused validation covers `BamlLocalizerError`, `BamlLocalizerErrorNotifyEventArgs`, and `BamlLocalizerErrorNotifyEventHandler`, with the API guide in [docs/baml-localizer-errors.md](../../docs/baml-localizer-errors.md).

## Result

The independently frozen worker-v50b run and root-v50 review both passed. Each compared the actual `PresentationFramework.dll` against the genuine public Desktop 10.0.12 runtime and checked public API metadata against `Microsoft.WindowsDesktop.App.Ref` 10.0.13. Keep these version labels distinct: 10.0.13 is the reference pack used for metadata comparison, not the runtime oracle. The same-process checks retained all 16 genuine public oracle rows, including enum literals, the delegate API, and the absent accessible argument constructor. Both runs passed two focused tests in a plain invocation and in a coverage invocation.

Event-argument construction and property reads are separately identified as actual-product-only coverage guided by the public MIT v10.0.0 source. That construction is internal and is not claimed as genuine-runtime construction equivalence; there is no public constructor.

One unfiltered Cobertura report for the actual product DLL covers the complete `BamlLocalizerErrorNotifyEventArgs.cs` file: 6 of 6 executable lines (100%). It reports no branches (0 of 0, not applicable). The enum has no methods. The delegate's four runtime method definitions have RVA 0 and zero sequence points, so method-body coverage is not applicable. The exact report scope and source hash are in the coverage receipt.

## Frozen identities and restoration

The worker actor was prebound at `artifacts/baml-errors-composed-v50/actor/PresentationFramework.dll` (SHA-256 `123fe5707c47d14e892b2cdebb50166addac1e08b259d7873a0dfe98156c6c0e`, MVID `597a28ad-e6e0-4300-9090-ef89250e35f0`). Its genuine runtime oracle was `artifacts/resource-reference-exception/oracle/PresentationFramework.dll` (SHA-256 `2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID `1448376b-42a6-4f5a-a823-636433cb698d`). The frozen canonical caller is [`records/frozen-caller/BamlLocalizerErrors.Genuine.dll.gz`](records/frozen-caller/BamlLocalizerErrors.Genuine.dll.gz) (uncompressed SHA-256 `78bc30ba385b0753e42b442c0cbc30f980704951464031900349fec0b6fc47f6`, MVID `d67a0b7e-7cf5-4be2-b3f1-debdb6ad415f`); the adjacent PDB is preserved as well. Runtime evidence records loaded paths and MVIDs, and the prelaunch manifest and verification receipt record restoration of the pinned originals and recursive DLL/PDB copies.

Source hashes for the enum, arguments, and delegate, along with actor, caller, oracle, runtime binding, and restoration receipts, are recorded in [`records/worker-v50b/verification.json`](records/worker-v50b/verification.json) and [`records/worker-v50b/prelaunch-manifest.json`](records/worker-v50b/prelaunch-manifest.json). The coverage receipt is [`records/worker-v50b/coverage-receipt.json`](records/worker-v50b/coverage-receipt.json); the compressed flattened worker report is [`records/worker-v50b/coverage.cobertura.xml.gz`](records/worker-v50b/coverage.cobertura.xml.gz), and the compressed flattened root report is [`records/root-v50/coverage.cobertura.xml.gz`](records/root-v50/coverage.cobertura.xml.gz); each receipt hash refers to its uncompressed XML.

The worker's test logs, runtime evidence, metadata, same-process observations, and restoration records remain under [`records/worker-v50b`](records/worker-v50b/). The historical stale initial caller and the initial native-DLL-MVID launcher/worker attempt are retained in the records; acceptance claims refer to the final worker-v50b run. SDK `11.0.100-rc.2.26504.105` was used to run the validation; it is not the target runtime version.

## What was checked

- All eleven enum names and integral values, and the public metadata shape of all three declarations.
- The delegate's public signature and runtime-defined delegate methods.
- The absence of a public `BamlLocalizerErrorNotifyEventArgs` constructor and the public read-only `Key` and `Error` properties.
- Actual-product internal argument construction and property reads, tracked separately from genuine public-oracle parity.
- Exact loaded assembly paths and MVIDs, plus restoration of actor and recursive runtime files.

## Evidence and limits

The worker summary is [`records/worker-v50b/verification.json`](records/worker-v50b/verification.json), and its launch record is [`records/worker-v50b-launch.log`](records/worker-v50b-launch.log). The independent root-v50 review and receipts are retained under [`records/root-v50`](records/root-v50/), with the completion result in [`records/root-v50/verification.json`](records/root-v50/verification.json).

These declarations describe error identifiers and notification arguments only. They do not implement BAML extraction, error detection, or a report-emission pipeline. Native platform behavior has not been tested.

## Reproduction

From the repository root, with the frozen actor available:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet \
  validation/BamlLocalizerErrorsParity/Verify/bin/Release/net10.0/Verify.dll \
  /workspace/ReactivePresentationFoundation \
  /workspace/ReactivePresentationFoundation/artifacts/baml-errors-composed-v50/actor \
  /workspace/ReactivePresentationFoundation/validation/BamlLocalizerErrorsParity/records/root-v50
```

Use a fresh evidence directory for another review. The [source provenance](records/provenance.json), [original guidance](records/official-eventargs.cs.txt), [MIT license](records/official-source-license.txt), and [source hashes](records/official-source.sha256) preserve the basis of the internal-construction supplement. The strict producer command, successful build, and source/dependency guards are retained in [product-build-v50](records/product-build-v50/).
