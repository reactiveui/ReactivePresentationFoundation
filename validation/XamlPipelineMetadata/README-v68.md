# Pipeline canonical metadata gate v68

## Current status

The v68 cohort is now accepted for the four public `System.Xaml` types listed
below. The original preparation note follows as dated history; its statement
that actual comparison and acceptance were pending no longer describes current
status. The accepted source comparison is preserved in
`records-root-v78/source-metadata-comparison.json`; the accepted actual-DLL
comparison is in `records-root-v79/actual-metadata-comparison.json`. Both are
PASS with no source-owner exemption and no differences. The actual assembly is
the full composed `System.Xaml.dll`, SHA256
`16fcb384bdf3076389bf8f677d031cbe9262d2c3e977e79d7539633d706c792a`, MVID
`bdfc5425-6334-4673-8e4e-94fce3862f98`. The 57 declared member rows cover
`XamlWriter`, `XamlNodeList`, `XamlNodeQueue`, and `XamlBackgroundReader`.

The independent canonical-byte comparison, self-checks, eight negative fixtures,
and owner-boundary checks are preserved in `records-root-v77/`. The original
21-type metadata regression is also retained; its historical runtime was not
rerun as part of this four-type acceptance. Canonical metadata comes from the
Microsoft 10.0.13 reference assemblies; the actual assembly observation is
separate and does not execute those references.

For a fresh reproduction, use the repository's full source module output and
the composed actual actor as described in the records below. Do not use foreign
stub assemblies assembled from only these four declarations.

### Accepted source comparison

The source artifact recorded at `records-root-v78/source-metadata.json` is
`validation/XamlSchemaFoundationParity/Module/bin/Release/net10.0/System.Xaml.dll`.
It has the full real cohort and the declared 57 rows. The comparison and source
receipt are retained in `records-root-v78/`; the scope hash is
`d9957ff84e1cea142eb4e68a1afca4e5d4a689ae035011fb352dec464f62405a`.

### Accepted actual-DLL comparison

The actual product artifact is
`artifacts/xaml-pipeline-composed-v79/actor/System.Xaml.dll`. The source and
actual extraction/comparison JSON and their results are retained in
`records-root-v79/`. This is metadata-only comparison; managed behavior and
actual-DLL pipeline evidence are recorded separately in
`validation/XamlPipelineParity/records/root-review-v82/`.

Historical preparation status (before root acceptance): gate for exactly four unique public System.Xaml type identities:
`XamlWriter`, `XamlNodeList`, `XamlNodeQueue`, and `XamlBackgroundReader`.
The declared public/protected API inventory is 57 rows (15/8/9/25 respectively).
At that preparation stage no actual producer was available and actual-DLL
comparison was pending. That historical state was superseded by the accepted
records-root-v78/v79 comparisons above.

This isolated clone reuses the strong gate in
`validation/XamlSchemaFoundationParity/Metadata/Program.cs` and its README-v49
workflow. The original tool, original authoritative/copied 21-type scopes and
original canonical records are untouched. `records-v68/original-source-guard.json`
captures their initial file hashes; `original-source-guard.log` confirms them.
Only scope/count/hash/output provenance and the non-generic-cohort fixture adapter
differ in the cloned gate. The preparation helper is excluded from gate compilation.

Both local scope copies must match SHA256
`d9957ff84e1cea142eb4e68a1afca4e5d4a689ae035011fb352dec464f62405a`.
Extraction and comparison require exactly those four unique scoped identities,
with row owners/identities matching the declared assembly. Missing/duplicate rows
are rejected. Canonical metadata comes from Microsoft 10.0.13 reference assemblies,
read through MetadataLoadContext and PE metadata tables only.

Run these commands from the repository root:

```sh
/workspace/toolchains/dotnet/dotnet build validation/XamlPipelineMetadata/Metadata.csproj --no-restore -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -v:minimal
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll > /absolute/path/to/canonical-review.json
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll /absolute/path/to/selected-source-contract.dll > /absolute/path/to/source-v68.json
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll --compare-source validation/XamlPipelineMetadata/records-v68/canonical-metadata-v68.json /absolute/path/to/source-v68.json
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll /absolute/path/to/actual/System.Xaml.dll > /absolute/path/to/actual-v68.json
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll --compare validation/XamlPipelineMetadata/records-v68/canonical-metadata-v68.json /absolute/path/to/actual-v68.json
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll --compare validation/XamlPipelineMetadata/records-v68/canonical-metadata-v68.json validation/XamlPipelineMetadata/records-v68/canonical-metadata-v68.json
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/bin/Debug/net10.0/Metadata.dll --negative-fixtures validation/XamlPipelineMetadata/records-v68/canonical-metadata-v68.json /absolute/path/to/negative-output
/workspace/toolchains/dotnet/dotnet validation/XamlPipelineMetadata/Preparation/bin/Debug/net10.0/Preparation.dll --guard
```

For a source comparison, pass the full source module assembly at
`validation/XamlSchemaFoundationParity/Module/bin/Release/net10.0/System.Xaml.dll`;
for the actual comparison, pass
`artifacts/xaml-pipeline-composed-v79/actor/System.Xaml.dll`. These are the
recorded real-cohort artifacts. The accepted extractions and comparisons are
already preserved in `records-root-v78/` and `records-root-v79/`; do not substitute
an assembly made from isolated declaration stubs.

Comparison emits JSON paths and expected/actual values. Exit 0 means match, 1
means mismatch, and 2 means invalid input/extraction failure. Null values remain
observable. Only unordered member/interface/constraint collections are sorted;
parameter order, modifier order and attribute constructor signatures are retained.

Structural identities retain generic definitions and arguments, generic parameter
position and owner, array rank/SZ distinction, pointer/byref shape, and assembly
name/version/culture/token/flags/content type. Signatures include required/optional
custom modifiers, NRT, defaults, attributes, accessors, method implementation flags,
generic constraints and explicit MethodImpl mappings. Metadata signature sidecars
preserve reachable AssemblyRef identities even if MetadataLoadContext resolves a
different version. These sidecars cover selected signatures, bases/interfaces,
constraints, attribute constructors, and explicit MethodImpl declarations/bodies.

Source mode exempts exactly the structurally identified declared source owner only
when its assembly name differs from the expected owner. An assembly already named
System.Xaml receives no exemption. Actual comparison has no owner exemption.
Interface maps contain MethodImpl table mappings, uniquely established implicit
signature mappings and inherited base metadata mappings; ambiguity fails extraction.
No Microsoft method body, private implementation state or IL was inspected, and no
Microsoft assembly was executed.

`self-compare.log` records PASS. `negative-fixtures.log` records all eight expected
rejections: defaults, generic owner, interface map, missing/duplicate rows, assembly
version, null interface and raw reference version. These four types are non-generic,
so the generic-owner fixture adds a synthetic probe solely to the separately named
`negative/comparator-selftest-only-baseline.json`, with the exact four-type scope
retained. Its sole difference is asserted at `.identity.owner.type.name`; it is not
canonical metadata or an actual contract. Source-owner checks prove the narrow
source-only exemption and reject same-name version/reference changes.

`source-sha256.txt` hashes retained tool/helper sources, scopes, canonical output,
logs, fixtures and this handoff. `build-receipt.json` records hashes and outcomes.
Use the `--guard` and `--receipt` modes of the preparation helper to verify originals
and refresh receipts; running it without arguments is a one-time preparation action
that recreates the clone and initial guard manifest.
