# BooleanToVisibilityConverter validation

This validation checks the public contract and behavior of the actual RPF `System.Windows.Controls.BooleanToVisibilityConverter` DLL. Consumer projects reference frozen binaries; they do not rebuild product projects or compile a replacement converter into the tests.

## Contract and behavior evidence

The canonical sources are Microsoft.WindowsDesktop.App.Ref **10.0.13** metadata and XML, retained as [canonical-contract.json](records/canonical-contract.json), [canonical-metadata.json](records/canonical-metadata.json) and [reference-xml.xml](records/reference-xml.xml). [actual-product-contract.json](records/actual-product-contract.json) and [metadata-comparison.json](records/metadata-comparison.json) establish the matching public surface: public sealed type, public parameterless constructor, sole `IValueConverter` interface, `Localizability(NeverLocalize)` as the sole type custom attribute, no `ValueConversionAttribute`, and public final virtual `Convert`/`ConvertBack` methods. Each returns `object` and has named parameters `value`, `targetType`, `parameter`, `culture` of types `object`, `Type`, `object`, `CultureInfo`. Parameters have no defaults, optional flags, custom attributes or custom modifiers. Effective return/parameter nullability is `Unknown`. There are no declared public fields, properties or events. Microsoft method bodies and private state were not inspected.

[Genuine/Calls.cs](Genuine/Calls.cs) is compiled solely against canonical Microsoft PF/PC/WB reference assemblies. Its original DLL SHA256 is `4A754AC26A608F3CB5D01B3A2337D20162370DC913426B065B3C5D97EE37E030`; the executed copy is unchanged. It exercises interface calls and concrete converter round trips against the product actor.

The public observations deliberately separate two runtime configurations:

| Configuration | Result | Evidence and limit |
| --- | --- | --- |
| Unmodified official PF 10.0.12 **with RPF PresentationCore and other RPF dependency substitutions** | 144/144 observations match the actual RPF converter | [genuine-pf-substituted-dependencies.json](records/genuine-pf-substituted-dependencies.json), [actual-public-probe.json](records/actual-public-probe.json), [substitution-comparison.json](records/substitution-comparison.json). Canonical visibility enum storage and literals are checked first. This is dependency-substituted evidence, not native or matching-official-runtime equivalence. |
| Official runtime 10.0.12 with matching official dependencies and `COMPlus_ReadyToRun=0` | 52 non-Visibility `ConvertBack` observations succeed and match; 52 forward observations are blocked | [genuine-matching-runtime-nonenum.json](records/genuine-matching-runtime-nonenum.json), [matching-runtime-comparison.json](records/matching-runtime-comparison.json). Official visibility input construction is also blocked. |

The matching official PresentationCore requires Windows C++ module initialization; Linux cannot load `api-ms-win-crt-heap-l1-1-0.dll`. The unmodified failure is retained in [genuine-matching-runtime-failure.txt](records/genuine-matching-runtime-failure.txt). No full native WPF behavior is claimed.

## Focused tests and coverage

[FocusedTests/Contracts.cs](FocusedTests/Contracts.cs) and [FocusedTests/RuntimeGuard.cs](FocusedTests/RuntimeGuard.cs) define five tests:

1. Forward conversion across an explicit 20-input table and four target/parameter/culture contexts, using both direct and unchanged canonical-caller paths.
2. Back conversion with the same matrix, plus nullable Boolean round trips.
3. Public metadata, attributes and oblivious nullability.
4. A real current RPF `TwoWay` `Binding` on a `Border`'s `UIElement.VisibilityProperty`, using source notifications and explicit `Hidden`/`Visible`/`Collapsed` target updates to update the Boolean source.
5. Loaded product/dependency/caller paths and original MVIDs against an independent prelaunch manifest.

The matrix covers nullable Booleans, null, wrong types, binding sentinels, invalid enum values, ignored arguments and hostile objects that throw if coerced or compared. The binding test establishes current RPF integration; it does not exercise a XAML parser or native WPF binding runtime.

The agent collection and separate plain execution each pass **5/5** tests. The independent root rerun in `artifacts/root-boolean-visibility-review-v5` also passes **5/5**. Its [coverage receipt](records/root/coverage-receipt.json) selects the entire `src/RPF.PresentationFramework/BooleanToVisibilityConverter.cs` file from one unfiltered actual product DLL/PDB coverage report: **2/2 executable lines, 6/6 branches, 100% each**, above the **98%** minimum. The retained [report](records/root/coverage.cobertura.xml.gz) and [run log](records/root/run.log.gz) preserve the root evidence. No source/member exclusions or merged reports are used. Whole-assembly percentages in the collector summary are not converter-file percentages.

## Actor identity and integrity

The strict own-project PresentationFramework producer build is retained at [build.log](records/product-build/build.log.gz): **42.66 seconds, 0 warnings, 0 errors**. The [source snapshot](records/product-build/sources-before.sha256), [source verification](records/product-build/sources-after-check.txt) and [actor hashes](records/product-build/actor.sha256) retain producer integrity evidence. The successful frozen actor is `artifacts/presentation-converters-composed-v5/actor`, with:

| Artifact | Identity |
| --- | --- |
| `PresentationFramework.dll` MVID | `c5f4d77c-1cc4-4f1f-962f-207c985eb545` |
| `PresentationFramework.dll` SHA256 | `BDC57D0F575742ADA19DD80A814B1DFA4A059F0B2240750E8598CE13E2952C55` |
| Converter source SHA256 | `2F97DF05D555CF727FE27D6842BEE14259A94BC08028F5CB9337D3A422AE896E` |

The independent manifest records actor/caller originals, prelaunch snapshots and runner copies. Runtime checks compare loaded paths and original MVIDs. The collector may instrument runner DLL/PDB bytes; it does not assert pristine hashes during instrumentation. Exact original/snapshot/runner SHA256 equality is checked before launch, after collector restoration, and after plain execution. See [provenance.json](records/provenance.json), [postrestore-integrity.json](records/postrestore-integrity.json), [postplain-integrity.json](records/postplain-integrity.json), and the independent root [manifest](records/root/manifest.json) and [restoration record](records/root/restoration.json).

## Reproducing the frozen-actor collection

Build consumer harnesses with `CandidateDir` explicitly set to the frozen actor above; the project default is not the recorded actor. Compile `Genuine` against the canonical reference pack, retain its unchanged outputs, prepare independent snapshots and a manifest with `Integrity`, and use the runner paths from that manifest. Do not let a consumer build overwrite the actor.

The independent root collection invocation is:

```bash
BOOLEAN_VISIBILITY_MANIFEST="$PWD/artifacts/root-boolean-visibility-review-v5/manifest.json" \
DOTNET_ROOT=/workspace/toolchains/dotnet \
/workspace/toolchains/dotnet/dotnet artifacts/root-boolean-visibility-review-v5/runner/FocusedTests.dll \
  --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml \
  --results-directory "$PWD/artifacts/root-boolean-visibility-review-v5/coverage"
```

Run the existing `ChangedCodeCoverage` gate against that single report with `--file src/RPF.PresentationFramework/BooleanToVisibilityConverter.cs` and no ranges or exclusions. Restore instrumentation, verify exact hashes with `Integrity`, then perform a separate plain invocation and verify hashes again. [provenance.json](records/provenance.json) also retains the original agent collection and gate commands.
