# XamlDesignerSerializationManager parity evidence

This validation records the independent root run for `System.Windows.Markup.XamlDesignerSerializationManager` and `XamlWriterMode`. Acceptance is based on `records/root-v25`.

## Result

- The independently executed genuine public oracle and RPF candidate agree across all 33 canonical caller rows. The observations cover a null writer, the default and both valid modes, invalid enum assignments and preservation of the old mode, inherited service registration and lookup, writer use by a consumer, a derived manager, and the enum values.
- The complete selected public/protected metadata comparison passed. It includes constructor-aware declarations, attributes, recursive nullability, parameter and return metadata, modifiers, names, flags, and defaults. The sole identity normalization maps the repository's `RPF.WindowsBase` base-type owner to canonical `WindowsBase`; the unnormalized metadata is retained.
- The whole manager source passed its coverage gate: 7/7 executable lines and 4/4 branches (100%). `XamlWriterMode` is a declaration-only enum with zero method definitions and zero sequence points; executable coverage is not applicable.
- The canonical caller showed that a null `XmlWriter` is accepted, the initial mode is `Value`, invalid mode values throw `InvalidEnumArgumentException` for `value` and preserve the existing mode, and a derived manager can set its mode. The constructor retains its writer internally without exposing it through a public property. Separately, inherited service storage starts without an automatically registered writer or manager, supports explicit registration, and keeps the original registered writer after a conflicting registration is rejected.
- The actual runtime record includes paths, MVIDs, and hashes for all seven loaded assemblies. Post-run restoration confirms that all 54 actor, runner, and canonical-caller inputs were restored byte-identically.

The accepted scope is the manager contract, the enum, and inherited service-provider behavior used by the canonical caller. It does not claim coverage of the full `XamlWriter` pipeline or complete serialization.

## Product build

The retained strict builds succeeded with zero warnings and errors:

- [`records/product-build/RPF.PresentationFramework-retry-build.log.gz`](records/product-build/RPF.PresentationFramework-retry-build.log.gz) — 48.20 seconds.
- [`records/product-build/RPF.PresentationCore-build.log.gz`](records/product-build/RPF.PresentationCore-build.log.gz) — 22.53 seconds.
- [`records/product-build/RPF.WindowsBase-build.log.gz`](records/product-build/RPF.WindowsBase-build.log.gz) — 15.05 seconds.
- [`records/product-build/RPF.WindowsBase.Facade-build.log.gz`](records/product-build/RPF.WindowsBase.Facade-build.log.gz) — 5.61 seconds.

[`records/product-build/initial-pf-analyzer-failure.log.gz`](records/product-build/initial-pf-analyzer-failure.log.gz) preserves an earlier PresentationFramework build failure on SST1116 diagnostics in `TemplateKey.cs`. The retry log is the accepted PresentationFramework build. The retained dependency and source check logs record integrity checks around the builds.

## Retained records

All paths below are relative to this directory.

- `records/root-v25/genuine-public-oracle.json`, `records/root-v25/actual-public-results.json`, and `records/root-v25/FocusedTests-linux-net10.0.tunit-report.json` retain the official oracle, candidate observations, and the passing single focused test report.
- `records/root-v25/actual-metadata.json`, `records/root-v25/metadata-comparison.json`, `records/root-v25/enum-executable-proof.json`, and `records/root-v25/coverage-gate.txt` retain the actor metadata, comparison result, enum proof, and line/branch gate.
- `records/root-v25/runtime-inputs.json`, `records/root-v25/prelaunch-manifest.json`, `records/root-v25/post-restore.txt`, and `records/root-v25/coverage-receipt.json` retain runtime identities, frozen-input manifest, restoration result, and source-bound coverage receipt.
- `records/root-v25/test-run.txt.gz`, `records/root-v25/coverage.cobertura.xml.gz`, and `records/root-v25/caller-restore.txt` retain the compressed run output, compressed coverage report, and caller restoration evidence.
- `records/product-build/` contains the compressed strict build logs and associated source/dependency integrity checks.
- `records/failed-attempts.json` records historical attempts and why they are not acceptance evidence. The accepted independent worker record is `records/worker-v25-final2`; earlier worker facade-binding and orchestration failures remain historical only.

The canonical caller and genuine oracle source are retained in the adjacent `Genuine/` directory, with the focused contract assertion in `FocusedTests/`. This guide describes the recorded run; its binaries and output are retained evidence rather than an instruction to replay the run.
