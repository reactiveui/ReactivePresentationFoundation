# BAML localization dictionary parity record

This focused validation covers `BamlLocalizationDictionary` and `BamlLocalizationDictionaryEnumerator`, complementing the API guide in [docs/baml-localization-dictionary.md](../../docs/baml-localization-dictionary.md).

## Result

The worker-v42 run and the independent root-v42 review both completed successfully. Root's frozen actual-product run is recorded in [`records/root-v42/verification.json`](records/root-v42/verification.json). It compared the actual `PresentationFramework.dll` against the public genuine Desktop 10.0.12 runtime and verified its API metadata against `Microsoft.WindowsDesktop.App.Ref 10.0.13`. The same-process comparison retained and matched all 443 rows, including expected exceptions; no observations were blocked or excluded. Full public metadata comparison includes explicit interface implementations.

Each run completed two focused tests in a plain invocation and the same two in a coverage invocation. The tests check canonical typed callers, consumer editing/copying of resources, and the collection's boundary and error behavior. One unfiltered Cobertura report for the actual product DLL covers both complete new files: 49 of 49 executable lines and 8 of 8 branches. The coverage gate passed its 98% minimum. The root receipt names the exact files and report hash.

## Frozen identities and restoration

Root-v42 prebound the actual product actor at `artifacts/pf-foundations-composed-v42/actor/PresentationFramework.dll` (SHA-256 `54762b53d91ddefd86d19b8c0cbb14cf941a6de1f94cf5d65a44d2e6deedefdf`, MVID `d4bc8986-2dcc-438a-832a-b0525a0a3205`) and the canonical caller at [`records/root-v42/caller/BamlLocalizationDictionary.Genuine.dll`](records/root-v42/caller/BamlLocalizationDictionary.Genuine.dll) (SHA-256 `ed712fec4a619e2504189f6bcfa15c9dcd6b0bc2acdca0db9cf79699f21dabe5`, MVID `242689e5-bf84-44e8-b894-4bfa974ba1a0`). The genuine oracle was `artifacts/resource-reference-exception/oracle/PresentationFramework.dll` (SHA-256 `2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID `1448376b-42a6-4f5a-a823-636433cb698d`). Runtime evidence checks loaded paths and MVIDs against the prelaunch manifest; the verification receipt confirms original files and recursive runner copies were restored.

The root coverage receipt pins source SHA-256 values `09a051b05ea3939a057772392283794dabaFFFFdc05685af866bb77066ea51fe` for `BamlLocalizationDictionary.cs` and `eddf1babdcb0dc71b45f0fefeb5b73688215fe6915a8bb40266b006a2a31fe7f` for `BamlLocalizationDictionaryEnumerator.cs`. Its uncompressed report SHA-256 is `382081ff81744ba72e3360a60c2055ac0022f093d31c4a6c6876f1c264386698`. The canonical caller and actor hashes, MVIDs, and restoration lists are also captured in the root manifest and verification receipt.

The worker and root receipts are retained separately. Their manifests, same-process observations, runtime evidence, build and test logs, coverage receipts, and restoration records remain under [`records/worker-v42`](records/worker-v42/) and [`records/root-v42`](records/root-v42/). The raw compressed coverage reports are [`records/worker-v42/coverage.cobertura.xml.gz`](records/worker-v42/coverage.cobertura.xml.gz) and [`records/root-v42/coverage.cobertura.xml.gz`](records/root-v42/coverage.cobertura.xml.gz). Each is the flattened copy of that run's nested report; the SHA-256 recorded by the coverage receipt is for the uncompressed Cobertura XML.

## What was checked

- Typed add, lookup, replacement, containment, removal, and clear behavior, including null keys, absent keys, duplicate keys, and null values.
- Explicit `IDictionary` handling for null and incompatible keys and values, as well as count, fixed-size, and read-only flags.
- Live key/value views, resource reference identity through copied entries, and typed and interface enumeration.
- `CopyTo` null, negative-index, end-index, insufficient-space, and multidimensional-array cases, retaining observed exception types and parameter names.
- Empty enumerator movement and reset behavior, plus `RootElementKey` on manually constructed dictionaries.
- Full canonical public metadata and caller compatibility, with runtime bindings checked in the same process.

## Evidence and limits

The root run summary is in [`records/root-v42/verification.json`](records/root-v42/verification.json); the exact whole-file coverage receipt is [`records/root-v42/coverage-receipt.json`](records/root-v42/coverage-receipt.json). The worker retains the corresponding independent files under its own record directory. Historical initial attempts and diagnostic logs are preserved beside the final receipts; acceptance claims here refer to the final worker-v42 and root-v42 records.

The current public dictionary construction and mutation surface does not populate `RootElementKey`. An eventual BAML localization extraction implementation would require internal root-key storage and wiring. These results do not claim an extraction or rewriting implementation, and the type exposes no public copy or clone API. They also do not establish native Windows runtime behavior.
