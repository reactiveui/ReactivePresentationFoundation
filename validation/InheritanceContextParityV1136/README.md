# Freezable inheritance-context focused validation

The current accepted recovery run contains 21 passing focused tests on .NET 10.0.13. Its independent launcher returned 0 without timeout or error. The [retained evidence](../../docs/validation/freezable-inheritance-contexts-2026-10-17/README.md) contains the exact harness, scoped product sources, canonical Microsoft source guidance, raw reports, receipts and coverage manifest.

Coverage is 203/203 executable lines and 147/148 branches (99.32%), above both 98% gates. One branch at `DependencyObject.InheritanceContext.cs:115` is uncovered. Whole-assembly coverage and genuine Windows execution are not claimed. The prior 18-test passing run failed its branch gate at 144/148 (97.29%); it remains historical evidence.

`FocusedTests/BoundaryContracts.cs` uses the explicit `System.Windows.PropertyMetadata` alias retained in the successful frozen harness; its initial compilation had an ambiguous TUnit property-metadata name. These fixtures reference a candidate actor via `CandidateDir`. Full WindowsBase regression and same-source multi-target cohort acceptance are separate checks.
