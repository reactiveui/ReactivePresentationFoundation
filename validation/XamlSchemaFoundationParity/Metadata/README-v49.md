# Canonical metadata gate v49

Run from the repository root. The tool compares the exact authoritative 21 unique
scoped type identities. Both authoritative and copied scope files must match
SHA256 `a8e6d320c0f272d93ddee4847aa22e163abbbcb34bb8f58c3b666514703543f4`.
The Microsoft inputs are the 10.0.13 reference assemblies, loaded as metadata.

```sh
/workspace/toolchains/dotnet/dotnet build validation/XamlSchemaFoundationParity/Metadata/Metadata.csproj --no-restore -v:minimal
/workspace/toolchains/dotnet/dotnet validation/XamlSchemaFoundationParity/Metadata/bin/Debug/net10.0/Metadata.dll > validation/XamlSchemaFoundationParity/Metadata/records-v49/canonical-metadata-v49.json
/workspace/toolchains/dotnet/dotnet validation/XamlSchemaFoundationParity/Metadata/bin/Debug/net10.0/Metadata.dll /absolute/path/to/candidate.dll > /absolute/path/to/candidate-v49.json
/workspace/toolchains/dotnet/dotnet validation/XamlSchemaFoundationParity/Metadata/bin/Debug/net10.0/Metadata.dll --compare-source validation/XamlSchemaFoundationParity/Metadata/records-v49/canonical-metadata-v49.json /absolute/path/to/source-v49.json
/workspace/toolchains/dotnet/dotnet validation/XamlSchemaFoundationParity/Metadata/bin/Debug/net10.0/Metadata.dll --compare validation/XamlSchemaFoundationParity/Metadata/records-v49/canonical-metadata-v49.json /absolute/path/to/actual-v49.json
/workspace/toolchains/dotnet/dotnet validation/XamlSchemaFoundationParity/Metadata/bin/Debug/net10.0/Metadata.dll --compare validation/XamlSchemaFoundationParity/Metadata/records-v49/canonical-metadata-v49.json validation/XamlSchemaFoundationParity/Metadata/records-v49/canonical-metadata-v49.json
/workspace/toolchains/dotnet/dotnet validation/XamlSchemaFoundationParity/Metadata/bin/Debug/net10.0/Metadata.dll --negative-fixtures validation/XamlSchemaFoundationParity/Metadata/records-v49/canonical-metadata-v49.json validation/XamlSchemaFoundationParity/Metadata/records-v49/negative
```

Comparison emits JSON with paths and expected/actual values. Exit 0 means match,
1 means mismatch, and 2 means invalid input/extraction failure. Null values remain
observable. Only unordered member/interface/constraint collections are sorted;
parameter order, modifier order and attribute constructor signatures are retained.

Structural identities retain generic definitions and arguments, generic parameter
position and owner, array rank/SZ distinction, pointer/byref shape, and assembly
name/version/culture/token/flags/content type. Signatures include required/optional
custom modifiers. Metadata signature sidecars preserve reachable AssemblyRef
identities even when MetadataLoadContext resolves a different assembly version.
These sidecars cover selected signatures, bases/interfaces, constraints, attribute
constructors, and explicit MethodImpl declarations/bodies, not every AssemblyRef
or private implementation dependency.

The source mode exempts exactly the structurally identified declared source owner
only when its assembly name differs from the expected owner. A source assembly
already named System.Xaml receives no exemption. Actual comparison has none.

Interface maps contain MethodImpl table mappings, uniquely established implicit
signature mappings, and inherited base metadata mappings. Ambiguous or unresolved
implicit mappings fail extraction. Microsoft method bodies, private implementation
state and IL are never inspected. The gate does not execute any Microsoft assembly.
It does not replace runtime behavior validation, and no producer was built here.

The v47 canonical JSON and logs remain at their original paths, superseded by the
new records-v49 output. `records-v49/source-sha256.txt` hashes the complete tool
source/project; `build-v49.log`, `self-compare.log`, and `negative-fixtures.log`
record the build and checks. Eight rejection fixtures cover defaults, generic owner,
interface map, missing/duplicate scope rows, assembly version, null interface and
raw reference version. Source-owner tests additionally demonstrate the narrow
exemption and rejection of same-name version/reference changes.
