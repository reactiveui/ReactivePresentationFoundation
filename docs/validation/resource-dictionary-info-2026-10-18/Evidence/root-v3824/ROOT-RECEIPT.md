# ResourceDictionaryInfo root execution receipt

Execution date: 2026-10-18 UTC. Baseline commit: `eaae2c85b0e2d18777cd541cc5300da93f56896a`.

## Result

- Strict Release compilation passed with zero warnings and zero errors for `net8.0`, `net9.0`, `net10.0`, and `net11.0`. The net8 owner was also built independently; every test-project build compiled its PresentationFramework project reference under the same warnings-as-errors policy.
- The focused `ResourceDictionaryInfoTests` matrix passed 3/3 cases on each target, 12/12 total, with zero failures and zero skips.
- Whole-file coverage passed with 10/10 executable lines (100%) and a genuine 0/0 branch denominator. A coherent negative control cleared all 20 duplicated target line nodes, recomputed the method, class, package, and root aggregates, measured the target at 0/10, and was rejected by the repository's 98% gate. Replaying the gate left the covered product DLL and PDB byte-identical.
- The official WPF 10.0.13 runtime profile and all four candidate metadata/IL/raw-attribute profiles are identical after removing only the assembly/MVID header. The official reference profile retains the expected internal parameterless placeholder and getter-only public reference shape.
- A caller compiled against the official 10.0.13 reference assemblies passed against the candidate net10 closure and preserved the exact identity of all four stored references.
- Scoped API accounting records one absent-to-present public type and eight public declaration rows. Loaded/Unloaded payloads and `ResourceDictionaryDiagnostics` remain excluded.
- `RPF.PresentationFramework.0.1.0-preview.0.820.nupkg` has SHA-256 `f1276885e5ae90029c778bdff5c90b9c9563b798f461e936aee680d94d457782`. It contains four intended assets; every asset has an empty normalized runtime metadata/IL diff. Its README is byte-identical to the live package README, has 12 consumer links and one ResourceDictionaryInfo link, and no package entry belongs to tests or validation.

## Repair provenance and limits

The first product build retained in `build/net8.0/product.stdout.log` rejected the proposed constructor summary with `SST1642`. The first test build retained in `test/net8.0/build-v2.stdout.log` rejected four test-only analyzer issues. The corrected product and test then passed every target.

The existing full PresentationFramework suite was not repeated because the user limits repeated existing-code suites to hourly intervals. The new type is isolated passive storage; all four owner/test assemblies compiled, and every new focused case passed on every target. Separate source mutants were not compiled: exact runtime-to-candidate metadata/IL/raw-attribute equality and the reflection cases directly check the selected shape and behavior, while the coherent coverage mutation proves the coverage gate detects complete loss of the target's executable lines.

This receipt covers only `System.Windows.Diagnostics.ResourceDictionaryInfo`. It does not establish event producers, resource loading or lookup, BAML or URI resolution, Windows UI execution, or whole-WPF parity.
