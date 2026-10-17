# Root handoff — V225 first 20 frozen enum declarations

Preparation is complete. Root owns actual source promotion, product build/test, strict comparison, proof, and commit. The immutable profile is `framework-enums-v225`, selecting precisely frozen V224 missing-list indices 0–19. There are 20 enums and 111 public field rows.

The exact source/destination pairs are in `records/product-promotion.tsv`; their hashes are in `records/preparation-receipt.json` and `records/product-drafts.sha256`. Destination paths follow each exact canonical namespace. Do not flatten `Controls/Primitives` into `Controls`, or move `Annotations` types into another owner. Check the entire cohort for duplicate type declarations before promotion if the source tree has changed since discovery.

From the repository root:

```sh
sha256sum -c validation/FrameworkEnumContractsV225/records/product-drafts.sha256
while IFS="$(printf '\t')" read -r draft destination; do
    test ! -e "$destination" || exit 1
done < validation/FrameworkEnumContractsV225/records/product-promotion.tsv
while IFS="$(printf '\t')" read -r draft destination; do
    mkdir -p "${destination%/*}"
    cp "$draft" "$destination"
done < validation/FrameworkEnumContractsV225/records/product-promotion.tsv
```

Freeze and hash promoted sources, product build inputs and before/after guards under root's established policy. Run the actual strict PresentationFramework product build. Keep the resulting `PresentationFramework.dll`, matching portable `PresentationFramework.pdb`, and matching dependency cohort together. The historical frozen V224 PE lacks this cohort and cannot establish acceptance.

```sh
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV225/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV225/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV225/bin/Release/net10.0/Metadata.dll --profile framework-enums-v225 /absolute/actual/PresentationFramework.dll > /absolute/results/metadata-actual.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV225/bin/Release/net10.0/Metadata.dll --profile framework-enums-v225 --compare validation/FrameworkEnumContractsV225/records/canonical-framework-enums-v225.json /absolute/results/metadata-actual.json > /absolute/results/metadata-comparison.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV225/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actual/PresentationFramework.dll validation/FrameworkEnumContractsV225/profiles/framework-enums-v225.scope.json > /absolute/results/declaration-proof.json
```

Require normal comparison PASS with `sourceDeclaredOwnerExempt: false`, plus proof `passed: true` and `matchingPdb: true` for all 20 exact types. The proof checks PE CodeView GUID/stamp/age against the portable PDB ID. Sequence points are counted only for the selected TypeDefs' MethodDefs. PDB document matches are separate provenance; empty arrays remain empty. Coverage becomes N/A only after the actual zero-MethodDef/zero-sequence-point proof passes.

Preparation checks can be repeated without a product build:

```sh
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV225/bin/Release/net10.0/Metadata.dll --profile framework-enums-v225 > /absolute/results/canonical-repeat.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV225/bin/Release/net10.0/Metadata.dll --profile framework-enums-v225 --compare validation/FrameworkEnumContractsV225/records/canonical-framework-enums-v225.json /absolute/results/canonical-repeat.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV225/bin/Release/net10.0/Metadata.dll --profile framework-enums-v225 --negative-fixtures validation/FrameworkEnumContractsV225/records/canonical-framework-enums-v225.json /absolute/results/negative-controls
```

The two attribute controls use retained V224 canonical metadata because this cohort has no type/field attributes. The comparison baseline is always the hash-pinned V225 canonical JSON. `PreparationTool` mutating preparation modes explain retained inputs and should not overwrite this frozen evidence during root acceptance. An external `/tmp/rpf-framework-v225-frozen` pair was used for read-only discovery only; its hashes match the linked V224 receipt, and no actual binaries were copied into this folder. See `records/preparation-final-checks.json`.
