# FigureLength validation

This fixture checks `System.Windows.FigureLength`, `FigureLengthConverter`, and `FigureUnitType`. The [API notes](../../docs/figure-length.md) explain the observed units, bounds, exception precedence, cultures, conversion quirks, metadata, and layout distinction.

## Oracle and caller

The declaration baseline is canonical PresentationFramework 10.0.13. The behavior oracle is genuine managed PresentationFramework 10.0.12 at `artifacts/resource-reference-exception/oracle/PresentationFramework.dll`, SHA-256 `2446f9a76b605f910a3c90fe4134f7b9c96b13f4b742b646363e7c5a43d69609`, MVID `1448376b-42a6-4f5a-a823-636433cb698d`.

`Genuine` compiles typed public calls against the canonical 10.0.13 reference. The same frozen `FigureLength.ReferenceCalls.dll` executes against the genuine managed actor and candidate without recompilation: SHA-256 `9aa2c716fc36338009a9116042253102eae69f8d9e5a48bc2b660a699e7287f6`, MVID `2c294004-2403-4ed4-b35a-fcd6b7af8f2f`. `Shared/Actor.cs` loads the actor and caller in an isolated load context and checks their identities against independent prelaunch receipts. ReadyToRun is disabled for genuine managed execution. No native initializer blocked these probes.

The 930 rows include default values, `Marshal.SizeOf`, TypeDescriptor discovery, both constructors and adjacent bounds, invalid enum values, signed zero, NaN/infinities, equality through all public forms, hash codes, strings, converter capability queries, direct conversions, supported/unsupported suffixes, invariant/French/German/null cultures, current-culture changes, unused contexts, custom `IConvertible`, and complete/invocable `InstanceDescriptor` values. Each result or exception type, parameter name, and message is compared with the oracle. Capability queries deliberately coexist with direct-call cases: for example, byte/sbyte are not advertised but convert successfully, bool converts to a pixel value, and char throws.

## Retained result

| Check | Result |
| --- | --- |
| Actual root focused test | 1/1 passed; all 930 rows equal |
| Whole selected implementation files | 82/82 executable lines, 100% |
| Branches on executable lines | 58/58, 100% |
| `FigureUnitType` declaration coverage | N/A; no executable sequence points |
| Canonical selected declarations | Passed |
| Genuine managed runtime layout | Passed; sequential, metadata Size=0/Pack=0, public size 16 |
| Strict PresentationFramework product build | 50.97 seconds; 0 warnings, 0 errors |

The actual actor is `artifacts/figure-length-composed-v8/actor/PresentationFramework.dll`, SHA-256 `4315247b3d8a22aea8cdba6c67cef2c3ed637bcb2246db8a713f515243f819ca`, MVID `08cc27d4-ea8b-4dcb-9d30-e64683a9251c`. Coverage instruments an isolated execution copy. Receipts check loaded identities, prelaunch hashes, frozen caller identity, and restoration of receipted DLL/PDB/JSON inputs; producer sources and the canonical caller remain unchanged.

## Records and checks

- `records/oracle.json` and `oracle-rows.json`: genuine public observations and normalized rows.
- `records/product-rows.json`, `reference-caller-product.json`, and `validation-summary.json`: actual actor comparison and summarized identities/results.
- `records/reference-metadata.json`, `genuine-metadata.json`, and `product-metadata.json`: selected public metadata and layout observations.
- `records/product-declaration-comparison.json`: canonical declaration comparison and separate genuine runtime layout check. Method signatures are decoded so unrelated metadata token numbering is not treated as a signature difference. The comparison includes public method signatures, flags, parameter names, interfaces, enum literals, and declaration/member/parameter attribute owner names and raw value blobs, including nullable metadata absence. Attribute constructor signatures are not captured, so that narrower aspect of attribute identity is outside the fixture's claim. Assembly/module attributes are recorded separately and are not part of this selected-declaration equality check.
- A subsequent inspection of the 10.0.13 reference and installed runtime decoded the `TypeConverterAttribute` constructor parameter as `System.Type`. The earlier RPF string constructor produced the same value blob and passed the narrower comparison above, but differed in the actual constructor and runtime `ConverterTypeName`. The production declaration now uses the `Type` constructor; [FigureLengthAot](../FigureLengthAot/README.md) tests its metadata and converter discovery.
- `records/root/`: retained actual root run, coverage, identity, and restoration evidence. The original `root-coverage*` records and `coverage-artifacts.sha256` also retain the focused coverage receipt and runtime proof.
- `records/product-build/`: retained strict product-build log and actor/source integrity evidence. `records/source-preflight.txt` separately records the source analyzer preflight.
- `records/frozen-caller.sha256`, `frozen-source.sha256`, `validation-inputs.sha256`, and `provenance.json`: frozen input identities and evidence scope.

The canonical reference's empty struct stub has ClassLayout Size=1. `Verify` preserves canonical sequential flags while checking candidate layout against genuine runtime metadata separately. The public size row proves 16-byte managed size on both genuine and candidate actors. Enum constants are Int32 `Auto=0`, `Pixel=1`, `Column=2`, `Content=3`, and `Page=4`; their declaration has no executable coverage denominator.

`rerun.sh` accepts a frozen actual actor directory and an isolated execution directory. It checks the caller hash, runs the evidence harness with coverage, then applies the 98% line/branch gate using `records/coverage-manifest.json`. Its fixed dependencies, frozen caller, genuine oracle, harness, focused tests, and coverage gate must already be available; it is not a standalone clean-checkout bootstrap. It writes the original `root-coverage*` paths, so preserve retained evidence before rerunning. The retained root build/run and strict product build are the evidence for the result above; this documentation update did not rerun them.

## Scope

This is public managed behavior evidence from genuine 10.0.12 and declaration evidence from canonical 10.0.13. It does not claim genuine 10.0.13 runtime parity, native WPF behavior, document layout integration, or exhaustive behavior outside the retained cases. No target private fields or implementation bodies are used to derive the contract.
