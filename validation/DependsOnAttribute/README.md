# DependsOnAttribute validation

This fixture validates the bounded contract of [`System.Windows.Markup.DependsOnAttribute`](../../src/RPF.System.Xaml/Markup/DependsOnAttribute.cs). The [consumer guide](../../docs/depends-on-attribute.md) describes usage and runtime behavior. It does not establish parser dependency ordering, loader integration or full System.Xaml parity.

## Retained evidence

- [Canonical reference metadata](records/reference-metadata.json) comes from WindowsDesktop reference pack **10.0.13**. [Actual-product metadata](records/product-metadata.json) is compared for exact public/protected declarations and effective nullable metadata by [Compare](Compare/Program.cs).
- [Oracle observations](records/oracle.json) come from the separate genuine managed System.Xaml **10.0.12** runtime. [Actual-product observations](records/product-observations.json) use the unchanged reference-compiled [Probe](Probe/Program.cs). Its eight rows comprise seven name cases and a declaration/reflection fixture; these are bounded observations, not a general parity count.
- [Actual-product verification](records/product-verification.json) records comparison results, invocations, assembly/PDB/source/caller hashes and snapshot checks. The root built the actual net10.0 System.Xaml product; the verification used its snapshot. Source hashes were captured after compilation and checked before and after verification; no precompile source inventory was recorded or inferred.
- [Coverage receipt](records/product-coverage-receipt.json) and [single unmerged report](records/product-coverage.cobertura.xml) record **3/3 executable lines (100%)** across the entire selected product file and **0/0 branches (N/A)**, without configured exclusions. Whole-assembly collector line coverage was 0.8%; the 100% figure applies only to `DependsOnAttribute.cs`.

The canonical 10.0.13 reference has unknown effective nullable state for `name`, `Name` and `TypeId`. The 10.0.12 runtime oracle instead reports `Nullable`, `Nullable` and `NotNull`, respectively. The comparator explicitly checks each expected version-specific state, removes those three fields from the behavior rows, then requires the remaining rows to match. It does not claim identical nullable metadata between those two Microsoft versions.

The seven name cases are null, empty, whitespace, ordinary, embedded-null, Unicode and 4096-character strings. They check retained string identity; self-returning, stable `TypeId`; distinct identity but value equality for equal-name instances; `Equals`, `Match`, equal hash codes, different-name/null/wrong-type comparisons and default-attribute behavior. The declaration fixture checks usage metadata and repeated/inherited method/property metadata. Its recorded property sequence is `C, A, B, A`, and its method sequence is `Value, null`.

## Focused tests and reproduction

The two [focused tests](FocusedTests/Contracts.cs), `NamesAndIdentityHaveCanonicalSemantics` and `DeclarationAndRepeatedMemberMetadataMatch`, passed with zero failures against the actual product snapshot. [The focused project](FocusedTests/FocusedTests.csproj) defaults to the source-only module unless `ProductAssemblyPath` is supplied; the actual-product verification explicitly supplied the snapshot path and checked that the test output DLL/PDB matched that snapshot.

Use the exact `callerInvocation`, `metadataInvocation`, `comparisonInvocation`, `focusedBuild`, `focusedRun` and `gateInvocation` in [product-verification.json](records/product-verification.json) to reproduce the actual-product lane after producing the corresponding product snapshot and validation executables. Preserve the reference-compiled caller unchanged. [invocations.json](records/invocations.json) records the earlier source-module lane and reference/oracle locations; [source metadata](records/source-metadata.json) and [source observations](records/source-observations.json) belong to that lane and are not substitutes for actual-product verification.

This documentation update read existing evidence only; it did not rerun builds, tests or coverage.
