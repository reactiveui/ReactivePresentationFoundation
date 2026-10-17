# Internal Freezable default factory — 2026-10-17

This record accepts the internal factory implementation only. Its source is the frozen five-file snapshot `/tmp/freezable-default-v873-source`, built in `/tmp/rpf-converters-v704` and exercised through `/tmp/freezable-transform-v855-actor`. Later working-tree collection clone changes and `GeneralTransform3DGroup` migration are outside this acceptance scope.

| Check | Result |
| --- | --- |
| Focused TUnit contracts | 12 succeeded, 0 failed, 0 skipped; exit 0 |
| Changed executable lines | 75/76 (98.6842105263%); minimum 98% passed |
| Branches on selected executable lines | 44/44 (100%) |
| New `Freezable.DefaultValues.cs` | Every reported executable line and branch covered (whole-file selection) |
| Strict product builds | net8.0, net9.0, net10.0, net11.0; zero warnings and errors |
| Raw declared public/protected metadata equality | False; retained without alteration |
| Semantic declared public/protected metadata equality | Passed; no API delta |
| Comparison controls | Five negative controls and one nullable-encoding positive control passed |
| Candidate and baseline immutability | Before/after SHA-256 manifests match |

The sole uncovered selected line is `DependencyObject.cs:415`, the internal base no-op `GetFactoryDefault`; it is not in the new factory implementation file. Coverage is scoped to reported executable lines in the frozen changed ranges plus the complete new file. It is not whole-assembly coverage. The broad test runner's assembly-level coverage summary has a different denominator. `wb-changed-lines.json`, diffs, the receipt, and original Cobertura XML retain the exact selection and counts.

Metadata captures cover all declared public/protected members on the complete `DependencyObject`, `Freezable`, and `PropertyMetadata` types, including RPF infrastructure overrides, without API-delta filtering. The raw comparison fails because compiler nullable attribute encoding moved between members and enclosing context. The semantic comparison excludes only `NullableAttribute`/`NullableContextAttribute` encoding while retaining effective read/write nullability and all other captured flags. Controls reject effective nullability, member flags, added protected members, parameter names, and type identity changes. The baseline `/tmp/freezable-baseline-v829-actor/RPF.WindowsBase.dll` is existing RPF, not genuine Windows WPF. This establishes no public/protected API delta against that baseline; it does not certify whole-type WPF parity.

[evidence.tar.xz](evidence.tar.xz) contains:

- `source/`: the exact five accepted factory source files and MIT license. In particular, `Freezable.GraphOperations.cs` is the v873 frozen source, not later working-tree collection changes.
- `validation/`: focused test and metadata helper sources, project configuration, and changed-code coverage helper sources.
- `results/`: actual test logs/exit, raw test JSON and HTML, original Cobertura XML, coverage receipt/selection/diffs, raw metadata captures/comparison, corrected semantic comparison, and control inputs/output.
- `results/compressed/`: a lossless gzip of the original coverage XML and its original-byte SHA-256; this gzip was created for packaging, not emitted by the test runner.
- `builds/`: successful strict build logs and bounded original failed v829/v835 attempts, plus intervening build attempts. Earlier failures remain evidence of the build history, not accepted results.
- `provenance/`: actor and baseline before/after hashes and retained orchestration/resume logs. Original absolute paths in logs and receipts identify the producer workspace.

Binary DLLs/PDBs and runtime distributions are deliberately excluded from this capsule. Their original paths and hashes remain in captures and provenance manifests; reproducing execution requires rebuilding or separately retaining those exact actors. No upstream WPF source is quoted or redistributed here. `manifest.sha256` inside the archive hashes every retained payload file, and [evidence.sha256](evidence.sha256) hashes the archive. Verify the outer hash with `sha256sum -c evidence.sha256` from this directory; after extracting the archive, verify its internal manifest from the extracted root.

The validation project [README](../../../validation/FreezableDefaultFactoryV825/README.md) explains execution. The [user guide](../../freezable-default-values.md) describes observable ownership, promotion, replacement, clone, freeze, and lifetime behavior.
