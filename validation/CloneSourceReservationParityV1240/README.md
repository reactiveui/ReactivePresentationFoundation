# Clone source reservation focused contracts

`FocusedTests.csproj` provides an explicit source-based net10 harness for `FocusedContracts.cs`, including its `System.Windows.PropertyMetadata` alias. From the repository root, restore/build this project and run its executable with TUnit coverage arguments as needed. Its project references build the local candidate; it does not supply a Windows oracle.

This newly checked-in standalone project has not been built or run in the evidence-sealing scope. The accepted 98-test recovery v1241 result used a different, combined private harness including these contracts, WindowsBase Freezable tests, collection callbacks and inheritance fixtures. Its exact sources and project files are retained in the [sealed evidence](../../docs/validation/freezable-clone-callbacks-2026-10-17/README.md). The frozen combined harness must have its private paths remapped, candidate physical assembly closure provided via `CandidateDir`, and genuine collection caller built against official references before reuse.

The accepted clone coverage gate was 92/92 executable lines and 58/58 branches, defined by the sealed manifest. It does not establish standalone harness coverage, complete suite acceptance, or full WPF clone parity.
