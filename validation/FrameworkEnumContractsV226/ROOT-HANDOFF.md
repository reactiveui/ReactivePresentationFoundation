# Root handoff — V226 enum declarations

The exact V224 frozen missing-type entries 20..39 are prepared in `ProductDraft`. The batch contains 20 types, 121 field rows, and 101 constants. No product source was changed. Root owns actual promotion, strict product build/tests, paired declaration proof, and any commit.

Canonical details requiring preservation: `ReasonSessionEnding : byte`; MessageBoxImage aliases; `[Flags]` on MessageBoxOptions; `[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]` on ResizeMode. The remaining enums use int. The draft summary XML converts upstream cref targets into `<c>` names and wraps lines below 200 characters. Three conditional analyzer suppressions preserve icon aliases; one preserves required byte storage. No API dependency stubs or behavior changes are proposed.

All exact source and destination paths and SHA-256 hashes appear in `records/preparation-receipt.json`. The independent source audit found zero matching declarations across every visibility in 1,039 `src` files; recheck this if sources change. From the repository root, review and run this recipe after the active product-source freeze ends:

```sh
set -eu
sha256sum -c validation/FrameworkEnumContractsV226/records/frozen-inputs.sha256
sha256sum -c validation/FrameworkEnumContractsV226/records/product-drafts.sha256
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/PreparationTool/bin/Release/net10.0/Preparation.dll source-audit
jq -r '.draftFiles[] | [.source, .destination] | @tsv' validation/FrameworkEnumContractsV226/records/preparation-receipt.json |
while IFS="$(printf '\t')" read -r source destination; do
    test ! -e "$destination" || exit 1
done
jq -r '.draftFiles[] | [.source, .destination] | @tsv' validation/FrameworkEnumContractsV226/records/preparation-receipt.json |
while IFS="$(printf '\t')" read -r source destination; do
    mkdir -p "$(dirname "$destination")"
    cp "$source" "$destination"
done
sha256sum -c validation/FrameworkEnumContractsV226/records/product-destinations.sha256
```

The mapping puts root namespace types directly in `src/RPF.PresentationFramework/`, and the other types under Controls, Data, Documents, Documents/Serialization, Input, Markup, and Navigation as appropriate. The destination manifest is intentionally checked after promotion. The preparation tool's mutating `prepare` and `finalize` modes should not overwrite the frozen preparation evidence.

Run the established strict actual PresentationFramework product build/tests. Retain the resulting actual `PresentationFramework.dll` together with its matching portable `PresentationFramework.pdb` and matching dependency cohort. Compare the actual owner using normal `--compare`, then run the paired scoped declaration proof:

```sh
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV226/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV226/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/bin/Release/net10.0/Metadata.dll --profile framework-enums-v226 /absolute/actual/PresentationFramework.dll > /absolute/results/metadata-actual-v226.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/bin/Release/net10.0/Metadata.dll --profile framework-enums-v226 --compare validation/FrameworkEnumContractsV226/records/canonical-framework-enums-v226.json /absolute/results/metadata-actual-v226.json > /absolute/results/metadata-comparison-v226.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actual/PresentationFramework.dll validation/FrameworkEnumContractsV226/profiles/framework-enums-v226.scope.json > /absolute/results/declaration-proof-v226.json
```

Require strict comparison PASS with `sourceDeclaredOwnerExempt: false` and proof `passed: true`, `matchingPdb: true`, and zero MethodDefs/sequence points for all 20 selected types. The proof pairs CodeView GUID/stamp/age 1 with the portable PDB ID. Method sequence points are counted only from the scoped TypeDefs' own MethodDefs; source document matches remain separate provenance and empty arrays remain empty.

Preparation reproduction requires no product build:

```sh
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/bin/Release/net10.0/Metadata.dll --profile framework-enums-v226 > /absolute/results/canonical-repeat-v226.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/bin/Release/net10.0/Metadata.dll --profile framework-enums-v226 --compare validation/FrameworkEnumContractsV226/records/canonical-framework-enums-v226.json /absolute/results/canonical-repeat-v226.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV226/bin/Release/net10.0/Metadata.dll --profile framework-enums-v226 --negative-fixtures validation/FrameworkEnumContractsV226/records/canonical-framework-enums-v226.json /absolute/results/negative-controls-v226
```

No actual runtime behavior or coverage percentage is certified here. Declaration-only coverage becomes N/A only after actual paired proof succeeds.
