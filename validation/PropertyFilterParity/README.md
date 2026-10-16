# PropertyFilterAttribute parity evidence

This validation compares the selected public contract and observable behavior of `System.ComponentModel.PropertyFilterAttribute` and `PropertyFilterOptions` against a genuine WindowsBase reference. It covers this metadata attribute and its mask semantics only; it does not claim to implement or validate a designer property-query engine.

## Recorded result

The retained `root-v34` run passed. The canonical typed caller matched all 346 genuine public rows. Declaration comparison passed for seven public/protected declaration rows on each type, including constructor-aware attributes, effective recursive nullability, interfaces, modifiers, names, flags, and defaults. Only the physical WindowsBase owner identity is normalized for comparison; the actual assembly identity, path, SHA-256, and MVID remain recorded.

The actual public probe contains 18 single-value rows and all 324 ordered pairs across the 18 input values `0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 15, 16, 31, -1, -2, int.MinValue, int.MaxValue`. It also checks the enum contract, attribute usage and default field, and a TypeDescriptor consumer/inheritance case. Each ordered pair records equality in both directions, `Match` in both directions, and attribute-collection behavior. In particular, the evidence records `0.Match(1) == true` and `1.Match(0) == false`; equality remains false in both directions for that pair. This confirms that matching is directional subset inclusion, including for unnamed enum values.

Coverage of the attribute implementation was 8/8 lines and 4/4 branches. The enum is declaration-only: its actual PE and matching portable PDB contain zero enum method definitions and zero source sequence points, so executable coverage is not applicable. The actor binary is identified by MVID `ed9e3509-7fb2-4e91-84a3-dbf9cf0d511c`, SHA-256 `87a5317456ea0440aec90fc727410fff317373acea0b2345f640ac6eba8efe16`; the matching PDB SHA-256 is `33b6e2beaa6bdd60ca5e265d4baeae499dedf74d9dee8e100b2780c642e1f031`.

## Evidence files

The JSON records are directly readable. Build, restore, and test console captures are retained as gzip files to keep the repository compact.

- [Genuine public oracle](records/root-v34/genuine-public-oracle.json) and [actual public results](records/root-v34/actual-public-results.json): full row-level results, including the complete ordered pair matrix.
- [Metadata comparison](records/root-v34/metadata-comparison.json): declaration parity result and comparison scope.
- [Actual metadata](records/root-v34/actual-metadata.json), [enum declaration proof](records/root-v34/enum-declaration-proof.json), and [prelaunch manifest](records/root-v34/prelaunch-manifest.json): actor PE/PDB identity and enum sequence-point evidence.
- [Coverage gate](records/root-v34/coverage-gate.txt) and compressed [coverage report](records/root-v34/coverage.cobertura.xml.gz): attribute line and branch coverage.
- [Focused test report](records/root-v34/FocusedTests-linux-net10.0.tunit-report.json): one focused contract test passed; [compressed run log](records/root-v34/test-run.txt.gz) and [build log](records/root-v34/test-build.txt) are retained.
- [Source restore record](records/root-v34/source-restore.txt) and [post-restore record](records/root-v34/post-restore.txt): both source files match their frozen digests, and all 54 bound actor, runner, and canonical caller inputs were restored byte-identically.

The stable entry point for this validation is [`run-focused.sh`](run-focused.sh). The generated actor was exercised from the recorded isolated runtime inputs; product and facade composition are separately tracked by the root build record.
