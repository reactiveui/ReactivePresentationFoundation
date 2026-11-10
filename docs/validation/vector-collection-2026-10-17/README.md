# VectorCollection — bounded verification dossier, 2026-10-17

This capsule retains the newly implemented `VectorCollection`, `VectorCollectionConverter`, and `VectorCollectionValueSerializer`, their validation sources, official implementation guidance, and the actual build, metadata, coverage, and replay receipts. It excludes binaries and makes no claim of native Windows runtime parity. See the [user guide](../../vector-collection.md).

## Recorded results

- Full semantic metadata comparison passed for all three public types and nested `Enumerator`, including public/protected member flags, parameter names/defaults, effective nullability, interfaces, custom attributes, and nested types. Only nullable encoding attributes (`NullableAttribute` and `NullableContextAttribute`) are excluded from raw attribute arrays; effective nullability is checked separately. Readonly and other compiler attributes remain compared. `metadata/VectorCollectionParityV779-compare.json` is the original passing receipt.
- Whitespace-only JSON reformatting passed. Six meaningful mutations (type name, type flags, parameter, readonly attribute, missing nested type, and serializer base) each failed with exit 1. `metadata-control-exits.tsv` also contains separately labeled DoubleCollection rows because the original run covered both collections; only VectorCollection is documented here.
- Strict product builds passed on net8.0, net9.0, net10.0, and net11.0, each with zero warnings/errors. Initial net10 V786 (70 style errors) and V790 (13 errors) are retained as history. V793 is the successful net10 result. Targeted member-level `SuppressMessage` annotations preserve genuine parameter names and readonly metadata; these are not blanket analyzer disables.
- Three actual TUnit tests passed. The final focused build (attempt 3) had zero warnings/errors. Attempt 2 failed with ten analyzer errors (CA2201 and CA1508), with zero warnings; the final test revision uses specific exception types, Interlocked/Volatile notification accounting, and a stronger thread assertion. Product source was unchanged by that test revision. No genuine goldens were supplied for this run: the test bearing a genuine-comparison name used its explicit product observation assertions. Source-guided tests cover parsing, list behavior, clone ownership, freezing/thread access, formatting, notification, and enumerator behavior.
- Coverage spans the whole three new product files: 189/189 executable lines and 76/76 branches, both 100%, exceeding the 98% gate. The full raw Cobertura report is retained losslessly as `coverage/coverage.cobertura.xml.gz`; the coverage receipt records its uncompressed SHA256. Paths in original receipts refer to the original `/tmp/rpf-converters-v704` workspace. They have not been rewritten.
- The genuine-reference caller, metadata helper, original caller host, and isolated `CollectionActorHostV796` built strictly with zero warnings/errors. The isolated host replay retained in `replay/` succeeded against the frozen product actor (exit 0). Its result is the actual returned string array. It failed against genuine WPF (exit 1), with nested `DirectWriteForwarder` diagnostics identifying missing `api-ms-win-crt-heap-l1-1-0.dll`. Genuine runtime availability and behavioral comparison remain **HOLD**; there are no genuine runtime goldens.
- Before/after actor and caller hash checks, exits, assembly identities, closure decisions, and replay envelopes are retained. The original hash/check files also mention the independently validated DoubleCollection; those labels do not broaden this dossier's product scope.

## Layout and integrity

`sources/Media/` contains the three complete product sources. `sources/validation/VectorCollectionParityV779/` retains validation sources and official guidance with license. `sources/validation/CollectionActorHostV796/` retains the independent replay host. `builds/`, `metadata/`, `coverage/`, and `replay/` retain original output without editing failed receipts into passes. `SHA256SUMS` hashes every retained file except itself using paths relative to this dossier. Binaries, generated HTML, and redundant build outputs are omitted to keep this capsule below 5 MB.

## Reproduction

Run from the repository root with the required SDKs/reference packs installed. These recipes require new output paths and do not replace the retained historical receipts. Review `validation/CollectionActorHostV796/README.md` for exact isolated-host replay flags and closure policy. Use the same unchanged reference-compiled caller for both product and genuine actor runs, and hash it and the frozen actor before/after. Genuine execution requires a working genuine Windows WPF environment.

```sh
dotnet build src/RPF.PresentationCore/RPF.PresentationCore.csproj -c Release -f net10.0 -o /absolute/new-product-actor
dotnet build validation/VectorCollectionParityV779/Metadata/Metadata.csproj -c Release
dotnet validation/VectorCollectionParityV779/Metadata/bin/Release/net10.0/Metadata.dll /absolute/genuine-reference/PresentationCore.dll > /absolute/new-reference.json
dotnet validation/VectorCollectionParityV779/Metadata/bin/Release/net10.0/Metadata.dll /absolute/new-product-actor/PresentationCore.dll > /absolute/new-product.json
dotnet validation/VectorCollectionParityV779/Metadata/bin/Release/net10.0/Metadata.dll compare /absolute/new-reference.json /absolute/new-product.json
dotnet build validation/VectorCollectionParityV779/GenuineCaller/GenuineCaller.csproj -c Release
dotnet build validation/CollectionActorHostV796/CollectionActorHostV796.csproj -c Release
```

Repeat the strict product build for net8.0, net9.0, and net11.0. The metadata tool emits JSON on stdout; its `compare` command compares parsed `contract` trees. Do not use the obsolete positional output-file syntax in historical guidance. Build focused tests with `-p:ProductRoot=/absolute/new-product-actor`; preserve their coverage output, use the complete three-file denominator, and supply `VECTOR_COLLECTION_GENUINE` only with independently captured successful genuine output from `dotnet run --project validation/VectorCollectionParityV779/Genuine/Genuine.csproj -c Release` on Windows, run from the repository root. A missing genuine result leaves the native parity gate on HOLD even when product tests pass.

The four-framework producer hash manifest is retained in `builds/four-tfm-producers.sha256`. Its binary paths refer to separately frozen originals; those binaries are deliberately omitted. Current working output directories may subsequently change, so they must not be substituted for the frozen run inputs.
