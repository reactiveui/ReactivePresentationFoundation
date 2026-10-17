# DataGridLength strict metadata V244

Immutable scope: exactly System.Windows.Controls.DataGridLength and DataGridLengthConverter, 34 and 5 declared public/protected rows respectively. The unit enum is referenced by signatures but is not a scoped row.

The canonical PE is validation/ApiBaselineV134/capture/references/PresentationFramework.dll (WindowsDesktop 10.0.13), pinned by SHA256. The helper preserves the trusted XamlXmlWriterMetadata serialization, normalization/diff and raw PE signature/interface mapping sections byte for byte. --verify-preparation writes section hash receipts before running canonical extraction twice, self comparison, all negative fixtures in both strict comparison modes, immutable scope argument rejection and expected-file pin rejection.

Both --compare and --compare-source reject foreign declared owners and changed owner versions; there is no source-owner exemption. Records include type/member flags, attributes and attribute constructor identities, full signatures, parameter names/flags/defaults/modifiers/nullability, accessor associations, operators, raw AssemblyRef identities, and the IEquatable<DataGridLength> mapping.

## Root-verified result — 2026-10-17

The prepared helper has since passed root verification. Its pinned `CanonicalJsonHash` is `d730db52aefe188f0aefa8baece8f45aab76a9f6a263fe7fca5699d44e456ca7`. Two canonical extractions were byte-identical; strict `--compare` and `--compare-source` self-comparisons passed; all 18 mutation controls were independently rejected in both modes. The actual v272 actor also passed strict metadata comparison for both scoped types and all 39 declared public member rows, with no owner exemption. See the dated [actual validation receipt](../../docs/validation/data-grid-length-2026-10-17/README.md) and its `evidence/metadata-helper/` records.

The historical statement above describes the preparer's scope at that time: preparation performed no product edits, builds, tests or actual extraction. Root verification and actual acceptance were performed later and are recorded in the dated receipt.

Run from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet build validation/DataGridLengthMetadataV244/Metadata.csproj -p:TargetFramework=net10.0
/workspace/toolchains/dotnet/dotnet validation/DataGridLengthMetadataV244/bin/Debug/net10.0/Metadata.dll > /tmp/datagrid-canonical.json
# The expected hash is pinned in Metadata.cs; rebuild after any intentional change.
/workspace/toolchains/dotnet/dotnet validation/DataGridLengthMetadataV244/bin/Debug/net10.0/Metadata.dll --verify-preparation /tmp/datagrid-metadata-v244
```

The explicit target framework avoids inheriting the repository's default .NET 11 target. The reproduction must match the pinned hash; do not update the pin to make a differing extraction pass. The archived root verification is the authoritative completed result.

Controls mutate defaults, accessor flags, interface maps, missing/duplicate rows, owner versions, interface identities, raw AssemblyRef versions, struct layout/readonly annotation, return modifiers, operator flags, constructor names/flags, TypeConverter attribute value, and converter override/parameter metadata. Negative fixtures are generated only in the chosen reproduction destination and need not be checked in.
