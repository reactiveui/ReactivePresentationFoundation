# Grid RemoveRange focused validation

This fixture uses the actual PresentationFramework collections through real Grid instances. It checks exception order, type, ParamName and message; invalid-call immutability; valid zero-count iterator/layout invalidation; removal order and ownership; reassignment and subsequent layout effects for rows and columns.

Dated validation: strict product and private fixture builds completed with zero warnings/errors. Bounded plain and covered runs each passed 2/2 tests. The single actual Cobertura report and ChangedCodeCoverage receipt measured 26/26 lines and 24/24 branches across both complete constructors (line 14) and complete RemoveRange methods (lines 19–47), including initialization. Both independently exceed the 98% minimum. Instrumented product DLLs/PDBs were restored and original hashes rechecked.

Set `CandidateDir` to an actual built product output when reproducing; the prepared private harness used `/tmp/rpf-recovery-v1201/src/RPF.PresentationFramework/bin/Release/net10.0`. Run the FocusedTests project with `--coverage --coverage-output-format cobertura`, then run `validation/ChangedCodeCoverage` against that single report and `changed-methods.json`. Use matching source, DLLs and PDBs; retain bounded process receipts and restore any instrumented binaries.

Read [the contract guide](../../docs/grid-remove-range.md) for known layout-readonly and notification-timing differences. This fixture does not establish full collection parity. See [dated evidence](../../docs/validation/grid-remove-range-2026-10-18/README.md).

The actual test directory contains five product DLL/PDB pairs. Its PresentationFramework subject pair matches the frozen metadata actor exactly. The frozen actor's six PDB pairs and eight candidate pins document provenance; the fixture has no eight-assembly runtime guard, and these results do not imply that every frozen assembly loaded. The SDK omitted the unused WindowsBase facade reference from the test output. Restoration checks cover all actual test-directory DLLs/PDBs.
