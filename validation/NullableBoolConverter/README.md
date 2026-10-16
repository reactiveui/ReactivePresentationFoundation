# NullableBoolConverter validation

This fixture validates `System.Windows.NullableBoolConverter` against canonical WindowsDesktop 10.0.13 reference metadata and public observations from genuine Microsoft PresentationFramework 10.0.12. The frozen independent root review is dated 2026-10-16. See [the behavior documentation](../../docs/nullable-bool-converter.md).

## Accepted evidence

The independent root evidence uses prefix `records/root-v12`; worker evidence uses `records/worker-v12` and remains distinct. Root review output is [root-nullable-bool-review-v12.log](../../artifacts/root-nullable-bool-review-v12.log).

| Check | Independent root result | Retained evidence |
| --- | --- | --- |
| Focused tests | 4 passed, 0 failed, 0 skipped | [root-v12-run.log.gz](records/root-v12-run.log.gz) |
| Genuine public observations | All 121 rows matched, including 51 expected exceptions; no row filtering | [comparison](records/root-v12-observation-comparison.json), [actual observations](records/root-v12-observations.json), [genuine oracle](records/genuine-public-oracle.json) |
| Canonical metadata | Complete comparison passed | [comparison](records/root-v12-metadata-comparison.json), [actual](records/root-v12-metadata.json), [canonical](records/canonical-metadata.json) |
| Whole new source file coverage | 5/5 executable lines and 2/2 branches, both 100%; minimum 98% | [receipt](records/root-v12-coverage-receipt.json), [single raw report](records/root-v12.cobertura.xml.gz) |
| Prelaunch identity and restoration | Exit 0; all pinned files restored exactly; manifest unchanged | [manifest](records/root-v12-manifest.json), [restoration](records/root-v12-restoration.json) |

Coverage comes from one unfiltered collector report against the actual product DLL. There are no module, source, or member inclusion/exclusion filters and no merged reports. The shared `ChangedCodeCoverage` gate selects the whole `src/RPF.PresentationFramework/NullableBoolConverter.cs` file from that report. Its five executable lines are 19, 21, 26, 31, and 38; both branches occur on line 38. Overall collector percentages cover additional assemblies and are not the changed-file coverage result.

The metadata comparison includes all declared public/protected members, constructor-aware custom attributes, parameter names, flags, interfaces, and effective NRT. Matching serialized attribute payloads without their constructor signatures would be insufficient.

## Public caller and consumer scope

[Genuine/Calls.cs](Genuine/Calls.cs) is compiled against canonical references and reused unchanged for genuine and candidate observations. It calls only public APIs; no private Microsoft state or method bodies are inspected. Rows retain result type/value and exception type/message/argument parameter. Expected exception rows are successful observations, not omitted errors.

The caller measures standard values in `true`, `false`, `null` order, context independence, collection reuse across instances on one thread, isolation across threads, inherited `NullableConverter` capabilities and conversions, and `TypeDescriptor` property discovery. It tests null/type capability queries; null, Boolean, empty/valid/invalid/whitespace-bearing text, integer, and object inputs; and string, Boolean, nullable Boolean, numeric, object, and `InstanceDescriptor` destinations.

[FocusedTests/Contracts.cs](FocusedTests/Contracts.cs) runs the complete oracle comparison, exercises inherited convenience calls and a property-descriptor conversion roundtrip, checks virtual overriding and canonical declarations, and verifies loaded product/caller identity against the prelaunch manifest.

The genuine oracle used `artifacts/resource-reference-exception/oracle/PresentationFramework.dll`, SHA-256 `2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID `1448376b-42a6-4f5a-a823-636433cb698d`. This public runtime probe succeeded with `COMPlus_ReadyToRun=0`; there was no PresentationCore native dependency blocker for these observations. Runtime evidence is for 10.0.12, while declaration evidence is for 10.0.13.

## Frozen identity and collector lifecycle

The frozen actor directory is `artifacts/input-culture-converters-composed-v12/actor`; the independent root runner is `validation/NullableBoolConverter/bin/root-v12-execution`. [Launcher/Program.cs](Launcher/Program.cs) compares every actor DLL/PDB and the canonical caller DLL/PDB with its runner copy before starting collection. It writes an immutable manifest with original and copy absolute paths, SHA-256 values, and DLL MVIDs, and passes its path to the child process. The runtime identity test checks the loaded PresentationFramework and caller paths and MVIDs against these prebound values.

The strict Release/net10.0 product build succeeded in 54.79 seconds with zero warnings and zero errors: [curated build log](records/product-build/pf-build.log). Its durable provenance includes [source hashes](records/product-build/pf-sources-before.sha256), [unchanged-source checks](records/product-build/pf-sources-after-check.txt), [dependency hashes](records/product-build/pf-deps-before.sha256), [unchanged-dependency checks](records/product-build/pf-deps-after-check.txt), and [final actor hashes](records/product-build/actor.sha256). These product-build records precede the independently executed root focused review.

| Frozen item | SHA-256 | DLL MVID |
| --- | --- | --- |
| `src/RPF.PresentationFramework/NullableBoolConverter.cs` | `c8d6f0b8d5e9b9423f95001b352ffedef9c8ef758987cf3608e687cd21cc34e9` | N/A |
| Actor `PresentationFramework.dll` | `820eabe09d565f051a407dc6448689a374e5e855318c0a329e27ca090126fdaa` | `5ced638b-fb5e-4ed1-975c-9e83861d13ca` |
| Actor `PresentationFramework.pdb` | `dac4d60275bff459f92b772378462d434c1fe0d089b6f4a8916f231e1106eb5f` | N/A |
| `Genuine/bin/Release/net10.0/NullableBoolConverter.Genuine.dll` | `ee0d6bef301cfdfd48635ab7afa175f4c1a5986a1cb6b4d732e3a164d9f5d5e1` | `ce01b925-787a-4e81-8f62-953541057f06` |
| `Genuine/bin/Release/net10.0/NullableBoolConverter.Genuine.pdb` | `5adc53a5367489bc8dab813677e935d3ad5c82952f4e51da89ef34bd9d73a3f2` | N/A |

The collector may rewrite runner DLL/PDB bytes while collecting. Tests therefore do not demand pristine runner SHA values during collection. After the child exits, the launcher verifies exact SHA restoration for every pinned DLL/PDB in the frozen actor, runner, and canonical-caller locations, including test and collector dependencies. The restoration record preserves all resulting hashes and confirms the manifest was unchanged. Full dependency paths, hashes, and DLL MVID bindings are retained in the manifest rather than inferred from the runner after launch.

## Reproduction

The root run used the following command from the repository root, with a fresh empty runner directory:

```bash
bash validation/NullableBoolConverter/run-actual.sh \
  artifacts/input-culture-converters-composed-v12/actor \
  validation/NullableBoolConverter/bin/root-v12-execution \
  validation/NullableBoolConverter/records/root-v12 \
  > artifacts/root-nullable-bool-review-v12.log 2>&1
```

Use a new runner directory and evidence prefix for another run so accepted records remain intact. The script activates `/workspace/setup/activate.sh`, sets `DOTNET_PROCESSOR_COUNT=2`, checks [frozen source](records/frozen-source.sha256) and [caller](records/frozen-caller.sha256) hashes, builds only validation projects, compares metadata and all observations, launches collection, applies the coverage gate, rechecks frozen hashes, and compresses raw logs/XML. It requires the already-built frozen actor, canonical caller, and shared `validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll`; it does not build product projects.

## Earlier source-guidance experiments

[Evidence/provenance.json](Evidence/provenance.json) records public MIT WPF `v10.0.0` guidance from [NullableBoolConverter.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/NullableBoolConverter.cs) and its [license](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT). Retained source SHA-256 is `65747cb5dbb7a38643e021dcf809dd76e64e6b5f972c8fbcf22e26bd6a76f0df`; license SHA-256 is `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b`. See [source-guidance.sha256](records/source-guidance.sha256).

These exploratory records are separate from accepted actual-product evidence. [source-guidance-stale-probe-failure.json](records/source-guidance-stale-probe-failure.json) retains a stale probe invocation that interpreted `compare` as an actor and attempted to load oracle JSON as an assembly, producing `BadImageFormatException`. Its `blocked` status describes that invocation, not a genuine-oracle native dependency failure. The rebuilt guidance comparison subsequently matched all 121 genuine rows in [source-guidance-genuine-comparison.json](records/source-guidance-genuine-comparison.json).

[source-guidance-run.log.gz](records/source-guidance-run.log.gz) separately retains an exploratory focused run with 3/4 passes and one failure: the canonical typed caller could not resolve strong-named `PresentationFramework, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` against the guidance assembly. The associated manifest, restoration record, and build logs remain under the `source-guidance-*` prefix. Neither this assembly-identity failure nor guidance-only success is substituted for the final independent root actual-DLL run.
