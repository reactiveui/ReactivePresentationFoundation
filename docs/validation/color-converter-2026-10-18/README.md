# ColorConverter validation — 18 October 2026

The source-only archive retains executed evidence for the bounded gates below. Independent review is required before publication.

The cohort adds `ColorConverter.cs`, `ColorParser.cs` and converter discovery on `Color`. Existing numeric bodies, the retained `Color.Parse` extension and `BrushConverter` are unchanged. Public validation sources belong in `validation/ColorConverterParityV2260`.

## Executed evidence

| Gate | Observed result |
| --- | --- |
| Strict product build | PresentationFramework closure: 35.01 seconds, zero warnings/errors; WindowsBase facade: 2.64 seconds, zero warnings/errors. Logs: `color-converter-v2263-pf-strict.log`, `color-converter-v2263-facade-strict.log`. |
| Focused fixture build | 3.82 seconds, zero warnings/errors (`color-converter-v2266-focused-build.log`). |
| Actual product tests | Plain 20/20; instrumented behavioral cohort 19/19; restored uninstrumented physical-closure guard 1/1. All bounded receipts exit zero without timeout or runner error. |
| Source-derived oracle | Frozen `converter.csv`: 7,207 rows, 18 fields, SHA-256 `222e51c63b0e2f1e6a03dcee1faca7954879a58f158a3aa7b6cecb3bea30c986`. The focused comparison passes on Linux/.NET 10.0.13. This is a pinned-source managed oracle, not genuine Windows execution. Historical core 1,056 and numeric 1,760 cohorts retain their original evidence. |
| Complete ColorConverter metadata | Exact raw equality of all declared public/protected metadata; 223 leaf, 102 cardinality and seven raw mutation controls rejected. No attribute or nullability normalization. |
| Selected Color metadata | 35 methods, eight properties and two ordered type attributes compare exactly; 1,484 leaf, 661 cardinality and 22 raw controls rejected. Full type-attribute equality passes. Full Color equality does not pass: four ICC method signatures including the ColorContext getter are absent, while three retained RPF extensions remain. |
| Genuine official-reference caller | Same frozen 49-check caller replays successfully against eight verified physical actor assemblies. Caller SHA-256 `f15941abea049cc80bcf81b9f6f47ad7d63d1252aae49ae47b1f6c868d4ab0b1`; all serializer and discovery checks remain enabled. |
| Closure controls | Fifteen copied negative controls reject missing actors, damaged assemblies and malformed/incomplete manifests for the intended reasons. |
| Genuine compiler negatives | `context:` is rejected on `CanConvertFrom` and `ConvertFrom` with CS1739; instance access to static `ConvertFromString` is rejected with CS0176. Canonical override parameter names remain `td`/`t` and `td`/`ci`/`value`. |

The final physical inputs are `/tmp/recovery-v2263-actor`, `/tmp/recovery-v2263-sources` and `/tmp/recovery-v2263-results`: 1,147 PDB source-document records mapping to 1,142 unique retained source paths, six DLL/PDB pairs, ten root DLLs, 26 satellites and eight manifest actors. Coverage and caller replay use that final cohort. Runtime receipts identify `/tmp/recovery-v1201-runtime13/dotnet` with SHA-256 `3502c571a71e45a540a21c62f0a7963c60f5ce34bb039fd9c3ba144d0fcf99e9`.

## Whole-file executable coverage

No line ranges or branch exclusions are used. Non-executable declarations do not enter the denominators.

| File | Lines | Branches | Source SHA-256 |
| --- | --- | --- | --- |
| ColorConverter.cs | 15/15 (100%) | 16/16 (100%) | `a6d0df731f13bb3e6cb12377169dceecaab8edf9345260d78f02ed6b156a4c85` |
| ColorParser.cs, including nested token handling | 88/88 (100%) | 71/71 (100%) | `dabdca66590734a2e8bb8ab8e2529a172c0a9f8f537733be25c5c55d39f09b45` |
| Color.cs | 152/152 (100%) | 60/60 (100%) | `891a6d15bd9e0255469fdd797bcd4fd9db3dc70d292819f5c4dd1fd6673982fe` |
| Combined | 255/255 (100%) | 147/147 (100%) | Both 98% gates pass. |

The attribute-only Color edit introduces no executable bodies; its whole-file measurement covers existing bodies rather than inventing an attribute coverage percentage. The retained report `color-converter-v2266.cobertura.xml` has SHA-256 `5425824c8ebb7e3bc7a276510034e3064819269c8bc5d9b61379ba38dc73968f`; `color-converter-v2266-coverage-receipt.json` supplies denominators and source pins. The instrumented run excludes only the physical-closure test because instrumentation changes binaries; that guard passes separately after restoration.

## Retained receipts and diagnostic history

The `/tmp/color-converter-v2266-{plain,covered,restored-closure,caller}` directories retain bounded receipts, stdout and stderr. Full converter and selected Color gates are retained in `/tmp/color-converter-v2266-full-gate` and `/tmp/color-converter-v2266-shared-gate`; the latter's `limitations.json` preserves complete unmatched metadata. Caller inputs and replay receipt remain under `/tmp/color-converter-caller-v2253`, including `receipts/replay-final.json`. Closure controls remain under `/tmp/color-converter-v2266-closure-controls`; compiler-negative logs are `/tmp/color-converter-v2265-negative-*.log`.

Two earlier failures on 18 October are retained as diagnostic history. The v2256 fixture incorrectly expected alpha 128 for a setter-origin descriptor; the existing setter contract yields 127, unlike factory rounding. Only two expected bytes were corrected; product code was unchanged. The v2257 isolated host omitted contextual reflection during invocation, preventing converter discovery. The host correction replays the same frozen 49-check caller with all assertions retained; it establishes no product serializer gap. See `color-converter-v2256-failure-analysis.txt` and `serializer-caller-failure-v2258.txt`.

## Boundaries

No genuine Windows WPF runtime execution is established. ICC/profile/native state and APIs, full Colors declarations, complete Color metadata, localized UI-culture diagnostics, rendering and full brush/XAML receiver integration remain outside scope. No public ColorValueSerializer is introduced. Diagnostics use retained English resources. The existing serializer adapter supplies invariant conversion only within its established discovery path.

The earlier dated [value-core](../color-value-core-2026-10-18/README.md) and [numeric](../color-numeric-api-2026-10-18/README.md) dossiers are historical and remain unchanged. Their then-current converter gaps are superseded only within this cohort's explicit scope. Independent root review must still verify the final source-only artifact and receipts before acceptance is recorded.
