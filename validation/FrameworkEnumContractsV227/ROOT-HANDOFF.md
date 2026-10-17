# Root handoff — V227 final nine PF enum declarations

Preparation is complete. Root owns product promotion, builds/tests and acceptance. This task changed only `validation/FrameworkEnumContractsV227`; it did not change actual product source or run a product build/test.

The exact frozen selection is indices 40–48 of V224's 49-type remaining inventory: `System.Windows.ResourceDictionaryLocation`; `System.Windows.Shell.JumpItemRejectionReason`, `NonClientFrameEdges`, `ResizeGripDirection`, `TaskbarItemProgressState`; `System.Windows.WindowStartupLocation`, `WindowState`, `WindowStyle`, `WrapDirection`. The scope hash is `65993227e617a0fdda1c5b044d47e9ce9ddba7c05fa96647e2cc127931647086`. The cohort has nine types, 49 fields, 40 literals and zero canonical MethodDefs.

Run from `/workspace/ReactivePresentationFoundation` after independently checking that no selected declaration has appeared since preparation:

```sh
sha256sum -c validation/FrameworkEnumContractsV227/records/product-drafts.sha256
bash validation/FrameworkEnumContractsV227/records/promote-drafts.sh
sha256sum -c validation/FrameworkEnumContractsV227/records/promoted-destinations.sha256
```

[The generated script](records/promote-drafts.sh) contains the exact source/destination paths and preflights all nine destinations before copying any. [The preparation receipt](records/preparation-receipt.json) retains every individual source hash. Five files target the PF root and four target `Shell/`; all preserve canonical namespaces. [The selection receipt](records/selection-and-duplicate-review.json) records the frozen discovery hash and a conservative all-visibility declaration-name scan over every actual source C# file, excluding bin/obj. No selected name or destination existed at that review. Review all new source declarations again if other work has intervened.

`NonClientFrameEdges` requires `[Flags]`. `WindowStartupLocation` requires `[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]`; its attribute constructor and named argument, including their PresentationCore ownership, are part of the strong comparison. These existing source dependencies were inspected without edits. Canonical XML summaries are wrapped within 200 columns, references to unavailable canonical APIs are rendered as `c` text, and no trailing blank remains before enum closing braces.

After the strict actual product build under root's established policy, retain the resulting actual `PresentationFramework.dll` and matching portable `PresentationFramework.pdb` together with their matching dependency cohort. Use ordinary strict comparison, never source mode, for acceptance:

```sh
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV227/Metadata.csproj -c Release
/workspace/toolchains/dotnet/dotnet build validation/FrameworkEnumContractsV227/DeclarationProof/Proof.csproj -c Release
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV227/bin/Release/net10.0/Metadata.dll --profile framework-enums-v227 /absolute/actual/PresentationFramework.dll > /absolute/results/metadata-actual.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV227/bin/Release/net10.0/Metadata.dll --profile framework-enums-v227 --compare validation/FrameworkEnumContractsV227/records/canonical-framework-enums-v227.json /absolute/results/metadata-actual.json > /absolute/results/metadata-comparison.json
/workspace/toolchains/dotnet/dotnet validation/FrameworkEnumContractsV227/DeclarationProof/bin/Release/net10.0/Proof.dll /absolute/actual/PresentationFramework.dll validation/FrameworkEnumContractsV227/profiles/framework-enums-v227.scope.json > /absolute/results/declaration-proof.json
```

Require comparison PASS with `sourceDeclaredOwnerExempt: false` and paired proof `passed: true`, `matchingPdb: true` across all nine scoped types. The proof checks CodeView GUID/stamp and age 1 against portable PDB identity. Sequence points come only from scoped TypeDefs' MethodDefs. PDB document matches are separate provenance, and empty matches remain empty. Coverage is N/A only after actual scoped MethodDefs and sequence points both equal zero.

Preparation verification passed: repeated canonical bytes, strict self-comparison, all 19 controls, independent physical inventory/raw table checks, and byte preservation against both V224 and V201 engines. Metadata/proof/preparation helper builds have zero warnings/errors. The source serializer, raw MappingReader, normalization and owner comparison remain unchanged. Scope copies and canonical inputs are hash pinned. Modified expected JSON rejects even against itself.

The old actual absence pair is read only and temporarily decompressed outside Git under `/tmp/framework-enums-v227-frozen`; the hashes match V224's frozen receipt. No actual binary was copied into V227. Do not use that old pair as the accepted candidate. Mutating preparation modes explain the retained evidence and should not overwrite it during actual acceptance. The retained repeat is compressed; reproduce a fresh extraction outside this folder if needed.

No enum runtime behavior or executable implementation is proposed or inferred. No product build/test, actual acceptance, commit or push was performed by this preparation.
