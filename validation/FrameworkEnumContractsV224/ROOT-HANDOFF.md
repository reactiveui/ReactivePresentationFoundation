# Root handoff — V224 enum declaration batch

Status: preparation complete; actual product promotion, build and acceptance pending root. Work was based on main `b83136cdcefcfb374212235ded8cfa1abd94243e` and the frozen PF pair named in `records/frozen-actual-receipt.json`. Do not use the old actual PE as a candidate for acceptance: the 20 declarations are absent there.

The 20 source hashes and exact destination paths are recorded in `records/preparation-receipt.json`; the shell-verifiable manifest is `records/product-drafts.sha256`. All destinations are under `src/RPF.PresentationFramework/Controls/`, preserving the physical PresentationFramework owner and `System.Windows.Controls` namespace. No dependency stubs or executable implementation changes are proposed.

From the repository root, after root's current source freeze ends:

```sh
sha256sum -c validation/FrameworkEnumContractsV224/records/product-drafts.sha256
mkdir -p src/RPF.PresentationFramework/Controls
for draft in validation/FrameworkEnumContractsV224/ProductDraft/*.cs; do
    destination="src/RPF.PresentationFramework/Controls/${draft##*/}"
    test ! -e "$destination" || exit 1
done
for draft in validation/FrameworkEnumContractsV224/ProductDraft/*.cs; do
    cp "$draft" "src/RPF.PresentationFramework/Controls/${draft##*/}"
done
```

Recheck the discovery if other work has added any selected type since the retained snapshot; avoid creating duplicate public declarations. Root should retain hashes for promoted sources, the complete actual build inputs, and before/after guards, then run the strict actual PresentationFramework build under its established policy. The canonical XML docs retain upstream `T:`/`P:` cref identifiers; any necessary documentation/style-only adjustment should be recorded and rehashed. No private IL or Microsoft implementation code is needed.

Retain the resulting actual `PresentationFramework.dll` and matching portable `PresentationFramework.pdb` together. Also retain the build's matching dependency cohort for metadata resolution, particularly PresentationCore and WindowsBase. Run the normal strict owner comparison, never `--compare-source`, for actual acceptance:

```sh
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV224/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV224/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV224/bin/Release/net10.0/Metadata.dll --profile framework-enums-v224 /absolute/actor/PresentationFramework.dll > /absolute/results/metadata-actual.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV224/bin/Release/net10.0/Metadata.dll --profile framework-enums-v224 --compare validation/FrameworkEnumContractsV224/records/canonical-framework-enums-v224.json /absolute/results/metadata-actual.json > /absolute/results/metadata-comparison.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV224/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actor/PresentationFramework.dll validation/FrameworkEnumContractsV224/profiles/framework-enums-v224.scope.json > /absolute/results/declaration-proof.json
```

Require comparison PASS with `sourceDeclaredOwnerExempt: false`, and proof `passed: true`/`matchingPdb: true` for all 20 types. The proof checks CodeView GUID/stamp/age 1 against the portable PDB ID. Sequence points belong only to the scoped TypeDefs' MethodDefs; document matches are separate source provenance and empty arrays remain empty. Actual coverage is N/A only after zero scoped MethodDefs and sequence points are established.

To reproduce preparation checks without a product build:

```sh
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV224/bin/Release/net10.0/Metadata.dll --profile framework-enums-v224 > /absolute/results/canonical-repeat.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV224/bin/Release/net10.0/Metadata.dll --profile framework-enums-v224 --compare validation/FrameworkEnumContractsV224/records/canonical-framework-enums-v224.json /absolute/results/canonical-repeat.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV224/bin/Release/net10.0/Metadata.dll --profile framework-enums-v224 --negative-fixtures validation/FrameworkEnumContractsV224/records/canonical-framework-enums-v224.json /absolute/results/negative-controls
```

The preparation tool's mutating `discover`/`prepare`/`finalize` modes explain the retained inputs; they are not necessary for root acceptance and should not overwrite this frozen evidence. A later canonical or actual inventory needs a new receipt. Original helpers in V201/V209 were not modified.
