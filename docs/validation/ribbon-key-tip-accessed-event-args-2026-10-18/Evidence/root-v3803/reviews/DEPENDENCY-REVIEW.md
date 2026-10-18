# Ribbon KeyTip dependency review v3794

## Decision

**ACCEPT the live source, owner-project dependency, and focused-test changes for root verification.** No corrected code overlay is needed.

This is a static decision, not final product admission. The validation dossier still describes the pre-integration v3755 cohort and must be reconciled before publication: it says that no `RPF.Ribbon.csproj` edit is expected and records the old source/test/project-context hashes. The new project edge and analyzer-driven source adjustments are necessary and acceptable, but final documentation and evidence must bind the integrated hashes below.

## Reviewed live identities

| Path | Lines | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `src/RPF.Ribbon/KeyTipAccessedEventArgs.cs` | 41 | 2,047 | `2ae96122404dbd56b031a476f310a6e7d3a55a17a0fd2df455cb579e040f3f81` |
| `src/RPF.Ribbon/RPF.Ribbon.csproj` | 14 | 684 | `a31de3190b1687f674248a8737e682a2327decab0cab243f68c407aff6229020` |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/Contracts.cs` | 289 | 19,042 | `1ea75c7c988c6c154f2507331dde0b2ebe301ee884b878ca1b0edb7fad2d05f4` |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/RibbonKeyTipAccessedCarrierParityV3755.csproj` | 14 | 508 | `9bdbc5a565a08427e0cface133cf3228800efe07ecfa6ea875c137223425caa5` |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/coverage-scope.json` | 5 | 97 | `7d8159da62872e3f8bae1cd3ad9b3c9a19c451bab811d33bf643842e8976c1be` |
| `validation/RibbonKeyTipAccessedCarrierParityV3755/coverage-settings.xml` | 7 | 197 | `377f388e72a393bf4deaad3f362d00100c06822a1599f870e5073b998b71ffbf` |

The accepted v3755 preparation hashes were `78d307801968df2ffdcf48f49dbef80e727b8edf8b7847cdf846dc8651218a0d` for the product source, `ec9e7646e83614c11582b81746ec8f7d9af01f6acbe3f4aba036804d027b1416` for `Contracts.cs`, and the unchanged `9bdbc5a565a08427e0cface133cf3228800efe07ecfa6ea875c137223425caa5` for the focused project. The independent v3755 review is `8e480c655c323d45cfdeee3a8b2c9d45bb303eeabe4b9805e592ce0befc5a071`; its manifest is `0f972ba88ad41e3d2582229c59e39b04940698332af5c81fdc36ae4437694b59`.

The current dossier hashes are `e778105f6752649c7a523782bda78e76565603bd46e4e218eb8a67d208f9f40d` (`README.md`), `53f54a7d908d01bee98beed247a3d7e5de3a1ca86a4970499bc7cd19c7f9374d` (`PINS.md`), and `5fc88b4c4cb37e077ce960f9a94ae5daac1544458e9fb20ac023f474cd3048be` (`ROOT-RESULTS-PENDING.md`). They remain preparation/pending documents and do not yet bind this live cohort.

## Dependency review

The one direct edge from `RPF.Ribbon` to `RPF.PresentationCore` is the narrow correct dependency.

- `KeyTipAccessedEventArgs` directly derives from `System.Windows.RoutedEventArgs`, whose current owner is `src/RPF.PresentationCore/RoutedEventArgs.cs` (`dc71f7068ea3e97b24b5a48077b16e313cd84d2dff81d5bae124c3279ea35dae`). A direct PresentationCore project/package dependency is therefore required.
- `TargetKeyTipScope` uses `System.Windows.DependencyObject`, whose current owner is WindowsBase. `RPF.PresentationCore.csproj` already directly references `RPF.WindowsBase.csproj`, so WindowsBase is available transitively. A second direct Ribbon-to-WindowsBase project edge would widen the declared package dependency without being necessary.
- PresentationCore has no reciprocal Ribbon edge, so this does not create a cycle. PresentationFramework is not used by this carrier and must not be added.
- The live restore graph observed in root's retained net10 build has exactly `RPF.PresentationCore` as the Ribbon project's direct project dependency for `net8.0`, `net9.0`, `net10.0`, and `net11.0`; the generated test-host dependency entry likewise records `RPF.Ribbon -> RPF.PresentationCore`. Root must still verify the final packed nuspec/dependency group and consumer loading.

The v3755 statement that the owner project needed no edit was incomplete. SDK default compile inclusion discovers the new file, but it does not supply the assemblies that own its base class and property type. The live project reference corrects that omission.

## Source and suppression review

Apart from the `System.Windows` namespace import and the constructor suppression, the live product keeps the corrected v3755 auto-property and dispatch implementation byte-for-byte. The public owner, type names, constructor, property, override, delegate signatures, parameter names, nullable-oblivious directives, private auto-property field shape, and dispatch behavior remain the reviewed contract.

The constructor-level `SuppressMessage("Style", "SST1433")` is appropriately scoped to the explicit canonical constructor. `SuppressMessageAttribute` is conditional on `CODE_ANALYSIS`; no `CODE_ANALYSIS` definition appears in the inspected repository project, props, targets, or response-file configuration. Under that configuration the attribute is available to analyzers but is not emitted. The focused metadata test independently rejects any constructor attribute and requires the genuine `CompilerGeneratedAttribute` on both accessors and the backing field. Root's evaluated-symbol capture and raw metadata comparison remain authoritative.

The twelve new test-class suppressions do not compile into the product assembly and do not remove or alter any assertion. Eleven cover style, documentation, or test-only performance diagnostics. The semantic-looking `CA1508` suppression corresponds to state assigned inside delegate callbacks and then asserted after dispatch; the analyzer cannot model that callback mutation. The runtime assertions still test sender, payload, multicast order, and exception identity. Static review found no tautological or skipped contract assertion concealed by these suppressions. Class scope is broader than ideal for future edits, so later changes to this fixture should re-evaluate the suppressed diagnostics rather than inherit this conclusion mechanically.

## Root gates

1. **Cohort and documentation identity:** re-hash all final files; record the current product, owner-project, focused-test and configuration identities; retain the rejected v3743 disposition; update the dossier's “no project edit” statement and preparation-only tables without rewriting historical hashes as execution results.
2. **Strict owner builds:** build the real `RPF.Ribbon` owner with analyzers and warnings as errors for `net8.0`, `net9.0`, `net10.0`, and `net11.0`, the four frameworks in `RPFRuntimeTargetFrameworks`; retain commands, outputs, warnings/errors, DLL/PDB hashes, identities and MVIDs.
3. **Focused behavior and metadata tests:** explicitly run the v3755 project against the integrated owner on the pinned .NET 10.0.13 runtime; require exactly four discovered, four passed, zero failed and zero skipped. Retain raw TUnit output/report and actor binding.
4. **Exact metadata:** compare the candidate reference output to the pinned 10.0.13 REF DLL (`42a2ea8057eb03957bdc53fb12f9824a2570c55dbcf6111f37fb7dc4bbfab448`) and the implementation output to the pinned runtime DLL (`985fe06a61b1736170d66f8ac1fea06733bd621ec9631194268ead660a23a611`). Preserve owner/type/member/return/parameter rows, nullability, private backing field, accessor markers, generated delegate rows, and assembly references without normalization.
5. **Conditional-attribute proof:** retain evaluated `DefineConstants`; require no emitted `SuppressMessageAttribute` on the product type, constructor, property, accessors, hook, returns, parameters, field, or delegate while requiring genuine `CompilerGeneratedAttribute` on the auto-property field/accessors.
6. **Whole-file coverage and restoration:** measure the complete integrated product file from its Release DLL/PDB; require at least 98% executable lines and at least 98% branches when the measured denominator is nonzero; retain the raw report, source mapping and pre/post DLL/PDB hashes.
7. **Dependency/package regressions:** inspect the final package dependency group and deps graph, require only the direct `RPF.PresentationCore` dependency from Ribbon, and run the required Ribbon loader, package, SDK and external-consumer checks across the supported framework matrix.
8. **Body/provenance and admission:** bind source archive `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`, selected member `072d2ce72cb8bd9249971708d15663237a2a584448e183c9917ca7e105eda3fc`, licenses, reference/runtime actors, results and final manifest; preserve the carrier-only/platform claim limits and obtain independent final admission review.

Read-only inspection and ordinary hashing were used for this review. No managed program, build, test, metadata extractor, authored script, Git command, or network operation was run, and the live repository was not edited.
