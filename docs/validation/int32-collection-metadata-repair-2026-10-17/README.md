# Int32Collection metadata repair — verified result, 2026-10-17

This report records the strict net10 metadata repair build and its evidence. The source repair removed nullable reference annotations and three emitted `IsReadOnlyAttribute` markers, changed the explicit `IFormattable.ToString` parameter name to `provider`, and removed two sequence-zero Param rows emitted only for `NullableAttribute(1)`. The exact final product source and pre-repair source are retained in [sources](sources/), with the applied patch alongside them.

The strict product build passed with zero warnings and zero errors in 32.99 seconds. The body proof passed: all 52 declared methods across `Int32Collection` and its nested `Enumerator` had identical raw IL bytes and identical semantic bodies. The proof accepted exactly one parameter rename and exactly two nullable-only return Param row removals; it reported no other difference. The before actor was `/workspace/scratch/int32-parameters-v322/actor/PresentationCore.dll`, SHA256 `5901e3d98e029db5639987449fe47c01ec0afaa9ebee4da3425fbd1a295c955e`. The after actor was `/workspace/scratch/int32-metadata-repair-v345/actor/PresentationCore.dll`, SHA256 `adadd457923e5b74c0a07f24e31adc9c7fc1e0a141f4a1fc0ca5836ba1c26481`.

Strict canonical metadata acceptance remains **FAIL** in both `--compare` and `--compare-source`. Each comparison retains 54 physical identity leaves for the inherited `System.Windows.Freezable` owner: canonical `WindowsBase, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` versus actual unsigned `RPF.WindowsBase, Version=0.0.0.0`. The unchanged V309 comparator has no owner exception. All other compared metadata paths and values match. The two raw comparison receipts are in [v345 evidence](evidence/v345/).

The V358 executable negative-control file changes only `Enumerator::.ctor`'s initial index from `-1` to `0`. Its receipt shows the intended failure: 51/52 raw and semantic body matches, with the constructor body mismatch identified. The control binary is retained only as a disposable artifact and must never be executed or promoted. The control generation and comparison logs and receipt are in [v358 evidence](evidence/v358/).

The existing six public named-argument forms compiled and ran successfully against the actual actor. Their build and run logs are retained. This verifies those named call forms only; it does not establish runtime behavior of the collection. Genuine runtime execution remains blocked by native DirectWrite/CRT dependencies in this Linux environment. This report makes no claim of full collection coverage, Windows runtime parity, package or all-TFM acceptance, or strict metadata acceptance while the 54 owner leaves remain.

## Reproduction commands

Run from `/workspace/ReactivePresentationFoundation`. These commands describe the retained root-owned runs; their original stdout/stderr and JSON receipts are bundled here. The product build used the repository's strict net10 configuration and wrote to the actor path above.

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f net10.0 -o /workspace/scratch/int32-metadata-repair-v345/actor
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll /workspace/scratch/int32-metadata-repair-v345/actor/PresentationCore.dll > /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/actual-after.json 2> /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/extraction.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll --compare /workspace/ReactivePresentationFoundation/artifacts/int32-collection-metadata-v309/canonical-v315.json /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/actual-after.json > /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/comparison.json 2> /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/comparison.stderr
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet validation/Int32CollectionMetadataV309/bin/Release/net10.0/Metadata.dll --compare-source /workspace/ReactivePresentationFoundation/artifacts/int32-collection-metadata-v309/canonical-v315.json /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/actual-after.json > /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/comparison-source.json 2> /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v345/comparison-source.stderr
```

The actual body proof used the V358 version of `BodyIdentity/Program.cs`, built into `/workspace/scratch/int32-metadata-repair-v358/body-tool`; its prior V339 version and the unchanged V345 failed comparison are retained separately. The successful proof command was:

```sh
DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet /workspace/scratch/int32-metadata-repair-v358/body-tool/Int32CollectionBodyIdentityV339.dll /workspace/scratch/int32-parameters-v322/actor/PresentationCore.dll /workspace/scratch/int32-metadata-repair-v345/actor/PresentationCore.dll /workspace/ReactivePresentationFoundation/artifacts/int32-metadata-repair-v358/body-identity.json
```

The product input and final source SHA256 values are `4eb25583c4ee2111d40e34f67c28bfbd0d1495ac2ef7e68581ea5c2508aa74c5` and `8358991eec962fc4f4adb12faaa5e43e29ea9e222074be95e09f10cf6d1e7351`, respectively. The body tool's retained V339 source snapshot SHA256 is `4c4ef1413bf736bc45b0689a8078d637585d1a15243b44774bfcdc85cc8e63f0`; the V358 body-tool source SHA256 is recorded in `SHA256SUMS`. The current helper source has assembly name `Int32CollectionBodyIdentityV339`; V358 identifies the corrected guard revision, not a different comparison scope.

## Evidence layout

- `sources/Int32Collection.before.cs` and `sources/Int32Collection.after.cs`: exact complete source files before and after this repair.
- `sources/metadata-repair.patch`: exact source patch.
- `evidence/v345/`: strict build, extraction, both failing comparison receipts and stderr, named-caller results, patch application records, source identity checks, and the original failed body-proof record.
- `evidence/v358/`: passing body receipt, corrected tool build log, disposable negative-control receipt, and its creation/comparison logs.
- `tools/`: byte-exact original V339 tool source and the V358 corrected tool source.
- `evidence/source-triage.json`: stable member-identity triage of the initial strict metadata differences. It does not replace the strict helper or its complete receipts.

`SHA256SUMS` pins every file in this bundle except itself. Hashes are relative to this directory. The run receipts are preserved as produced; in particular, the V345 failed body receipt has not been overwritten by the V358 pass.
