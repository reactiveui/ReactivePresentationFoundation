# NamespaceMapEntry parity evidence

This record documents the independent root validation of `System.Windows.Markup.NamespaceMapEntry` on 2026-10-16. The accepted run is `records/root-v20`, using the composed v20 actor. It is separate from the worker-v20 run.

## Result

- The genuine managed public oracle contains 253 rows; the candidate produced 253 rows with exact JSON equality in the single focused test. The typed caller exercises default and derived construction, the full three-argument constructor input matrix, each setter's null and non-null cases, first-assignment wins (including empty and whitespace strings), and a consumer roundtrip. Constructor arguments are evaluated in declaration order, so the first null is reported as `xmlNamespace`, then `assemblyName`, then `clrNamespace` as applicable. Every setter throws `ArgumentNullException` with parameter name `value` for null, even after an earlier assignment.
- Full selected public/protected declaration metadata comparison passed, covering constructor-aware attributes, recursive nullability, modifiers, names, flags, and defaults. The type reports `Public, BeforeFieldInit`, derives from `System.Object`, and declares a parameterless plus a three-string constructor and three read/write string properties (`XmlNamespace`, `AssemblyName`, `ClrNamespace`). The metadata record separately reports class layout: the reference's size of 1 is a reference-type placeholder; the candidate retains production storage.
- One test passed. The changed source coverage gate reports 22/22 executable lines and 6/6 branches (100%, above the 98% threshold).
- The prelaunch identity gate froze all 54 actor, runner, and caller inputs before launch. During the test the manifest checked loaded assemblies against the intended copies and checked original identities again. Post-run verification reports all 54 actor, runner, and canonical caller inputs restored byte-identically; the source and caller hash checks also passed.

The public oracle is a genuine managed reference execution, not a hand-written expected-results fixture. The candidate and genuine observations are produced through the same canonical typed caller contract, then compared in the test. This validates managed API behavior for the frozen products on Linux; it does not establish Windows rendering, native integration, or parity across every target framework.

## Retained evidence

All paths below are relative to this directory.

- `records/canonical-metadata.json`, `records/root-v20/actual-metadata.json`, and `records/root-v20/metadata-comparison.json`: reference and candidate declaration snapshots and passing comparison.
- `records/root-v20/genuine-public-oracle.json` and `records/root-v20/actual-public-results.json`: 253 genuine reference rows and candidate observations.
- `records/root-v20/prelaunch-manifest.json`, `records/root-v20/runtime-inputs.json`, and `records/root-v20/post-restore.txt`: frozen identities, loaded runtime identities, and restoration result. `records/root-v20/source-restore.txt` and `records/root-v20/caller-restore.txt` retain the source and caller hash checks.
- `records/root-v20/test-build.txt`, `records/root-v20/test-run.txt.gz`, and `records/root-v20/FocusedTests-linux-net10.0.tunit-report.json`: build output, compacted full test log, and structured test report.
- `records/root-v20/coverage-gate.txt`, `records/root-v20/coverage-receipt.json`, and `records/root-v20/coverage.cobertura.xml.gz`: compact coverage result, source-bound receipt, and compressed Cobertura report.

The canonical caller and genuine oracle source live under `Genuine/`; `FocusedTests/Contracts.cs` verifies the oracle equality and identity manifest. `run-focused.sh` documents the recorded collection sequence. The retained root artifacts preserve their original outputs and identities; use those records to review the completed run rather than assuming a replay would recreate the same binaries.
