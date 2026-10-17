# Root handoff — complete all95 PresentationFramework enum audit

Preparation is complete. The historical V224 actor fails all95 audit with 69 missing types and five existing shape errors. Root owns actual source promotion, builds/tests, final acceptance and commits. The five `ProductRepairDraft/*.patch` patches passed `git apply --check`; original source/patch/draft hashes are in `records/product-repair-drafts.json`. V224/V225/V226/V227 exactly partition all69 missing declarations and the all95 immutable scope includes every canonical owner-local public enum.

Apply the five repairs together after any source guard ends. **Require external consumers to recompile**: PlacementMode AbsolutePoint changes 7→5 and Mouse changes 5→7, and ShutdownMode changes Int32 storage to Byte. Do not claim old binaries or runtime shutdown/placement behavior were tested. The draft gives all PlacementMode literals explicit values so subsequent members retain their canonical constants.

From `/workspace/ReactivePresentationFoundation`, after promotion and the actual strict root build, set the actual stable actor and result directory:

```sh
V228_ACTOR=/absolute/stable/actor/PresentationFramework.dll
V228_RESULTS=/absolute/results/framework-enums-v228
mkdir -p "$V228_RESULTS"
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumCompleteAuditV228/Metadata.csproj -c Release -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumCompleteAuditV228/DeclarationProof/Proof.csproj -c Release -m:1 -p:UseSharedCompilation=false
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 "$V228_ACTOR" > "$V228_RESULTS/metadata-actual.json"
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 --compare validation/FrameworkEnumCompleteAuditV228/records/canonical-framework-enums-v228.json "$V228_RESULTS/metadata-actual.json" > "$V228_RESULTS/metadata-comparison.json"
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/DeclarationProof/bin/Release/net10.0/Proof.dll "$V228_ACTOR" validation/FrameworkEnumCompleteAuditV228/profiles/framework-enums-v228.scope.json > "$V228_RESULTS/declaration-proof.json"
```

Keep the matching actual PE/PDB and dependency cohort together. Preserve actual source/build-input hashes, root build logs and actor pair provenance using root policy. Do not add raw actual DLL/PDB files to Git. Root must inspect command exit codes and retain each exact output; helper preparation does not grant actual acceptance.

For complete diagnostics when actual strict extraction/comparison fails:

```sh
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 --audit-extract "$V228_ACTOR" > "$V228_RESULTS/audit-actual.json"
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 --audit-compare validation/FrameworkEnumCompleteAuditV228/records/canonical-framework-enums-v228.json "$V228_RESULTS/audit-actual.json" > "$V228_RESULTS/audit-comparison.json"
```

The audit mode is diagnostic only. Missing/shape errors return 1; malformed provenance or inventory returns 2. Complete exact audit output still requires the separate strict comparison and paired actual proof above.

Reproduce canonical/self/negative controls without any actual product build:

```sh
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 > "$V228_RESULTS/canonical-repeat.json"
cmp validation/FrameworkEnumCompleteAuditV228/records/canonical-framework-enums-v228.json "$V228_RESULTS/canonical-repeat.json"
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 --compare validation/FrameworkEnumCompleteAuditV228/records/canonical-framework-enums-v228.json validation/FrameworkEnumCompleteAuditV228/records/canonical-framework-enums-v228.json > "$V228_RESULTS/self-comparison.json"
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumCompleteAuditV228/bin/Release/net10.0/Metadata.dll --profile framework-enums-v228 --negative-fixtures validation/FrameworkEnumCompleteAuditV228/records/canonical-framework-enums-v228.json "$V228_RESULTS/negative-controls" > "$V228_RESULTS/negative-controls.log"
```
