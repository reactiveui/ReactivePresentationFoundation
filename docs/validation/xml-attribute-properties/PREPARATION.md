# XmlAttributeProperties validation proposal

Status: documentation and source review only. The implementation proposal resides at `/workspace/scratch/xml-attribute-properties-v3046/product/`; root owns integration, builds, metadata inspection, tests, coverage and main-suite results. Nothing in this dossier reports a completed runtime or metadata validation.

The one proposed product section is `src/RPF.PresentationFramework/Markup/XmlAttributeProperties.cs`, with tests in `tests/RPF.Presentation.Tests/XmlAttributePropertiesTests.cs`. It adds 12 public member rows: four readonly static DP fields and eight static methods on one sealed non-static class with a private constructor. The existing dependency-property storage, logical inheritance and Freezable mutation machinery are reused; no engine changes are proposed.

| Proposed test method | Expected cases | Expected assertions |
| --- | ---: | --- |
| `RegistrationPreservesDefaultsAndMetadata` | 1 | Four original names, types, owner, defaults and inheritance flags; no validation callback, layout flags or initial local values |
| `PublicShapeAndConstructionMatchRuntimeSource` | 1 | Sealed non-static class, private construction, four fields/eight accessors, no `BeforeFieldInit` |
| `MemberMetadataPreservesDesignerAttributes` | 4 | Per-property designer/localization attributes, accessor parameter names/types and nullable-oblivious return/value annotations |
| `AllAccessorsRejectNullTargets` | 1 | All eight accessors reject null with `ParamName` `dependencyObject` |
| `LocalValuesUseDependencyPropertyStorageAndPreserveReferences` | 1 | Direct DP interoperability, arbitrary strings, live dictionary/map reference identity |
| `NullValuesRemainLocalUntilCleared` | 1 | Explicit nulls remain local; clearing restores defaults |
| `LogicalTreeInheritsOnlyTheThreeNamespaceProperties` | 1 | Real ContentControl/StackPanel/TextBlock chain, overrides, local null suppression, clearing and detachment; XmlSpace stays local |
| `FrozenTargetsIgnoreOnlyDictionaryAssignments` | 1 | Frozen SolidColorBrush preserves original dictionary for replacement/null writes; other setters reject mutation |
| Total | 11 | Eight test methods; EXPECTED only, execution pending |

The proposed coverage scope is the single new product file. Mutable/frozen targets are intended to cover both outcomes of its explicit `IsSealed` conditional; normal/null calls cover the accessors, registration exercises the static constructor and reflection invokes the private constructor. Expected coverage is subject to root measurement. Root must establish at least 98% new product line and branch coverage; a zero branch denominator is N/A. There is no measured percentage in this dossier.

The genuine runtime-source branch contains an explicit static constructor. The proposal follows that initialization timing and its test expects `BeforeFieldInit` to be absent. Reference metadata may carry `BeforeFieldInit`; root must retain any observed reference/runtime-source discrepancy instead of changing the source-based contract to satisfy a reference-only flag. No independent Windows runtime flag observation was made here. Exact pinned public metadata comparison, reference-flag extraction, strict builds/analyzers, focused test execution, coverage and main-suite regression remain pending root.

Source provenance is pinned to .NET WPF guidance for Desktop 10.0.13, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The [original source record](source/PROVENANCE.txt) names the complete archive and original member paths. The copied original files below are unmodified, with hashes transcribed from that record:

| Original archive member | Retained file | SHA-256 |
| --- | --- | --- |
| `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XmlAttributeProperties.cs` | [XmlAttributeProperties.upstream.cs.txt](source/XmlAttributeProperties.upstream.cs.txt) | `04c1ce4a86abac8d4a8522fb36fca71e55bb112d26bf6d4d6f622d2c97a87415` |
| `src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlReaderConstants.cs` | [XamlReaderConstants.upstream.cs.txt](source/XamlReaderConstants.upstream.cs.txt) | `f6277015a283775696b55f4c4b2648d62a7c3f5d5fcabff34d77ab4eef7145e0` |
| `LICENSE.TXT` | [LICENSE.TXT](source/LICENSE.TXT) | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

Archive origin: <https://codeload.github.com/dotnet/wpf/tar.gz/4726a1a94599e1c2aa090f5326e2ca930f016c7d>. Archive SHA-256: `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`. The complete archive is retained at `/workspace/scratch/genuine-source-recovery-v3035/wpf-4726a1a94599e1c2aa090f5326e2ca930f016c7d.tar.gz`.

The original is copyright .NET Foundation and Contributors, under the MIT license; the adapted product retains MIT attribution. Only the non-PBTCOMPILER, non-Lookups public API branch is adapted. The default definition URI comes from `XamlReaderConstants.cs` line 31. No internal parser-only lookup stubs are added. This provenance establishes source origin, not compiled metadata parity or native behavior. Full XAML parsing, native Windows/macOS execution, allocation and performance claims are outside the evidence prepared here.

See the [API guide](../../xml-attribute-properties.md).
