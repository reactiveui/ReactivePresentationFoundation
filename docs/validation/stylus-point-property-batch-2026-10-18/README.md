# Stylus point property batch — 2026-10-18

Status: **accepted for the managed cross-platform metadata layer**. This record covers six `PresentationCore` files: the property identity class, 22 canonical identifiers, the public catalog, property information, defaults, and unit validation. `StylusPointPropertyUnit` is an existing prerequisite.

## Result

| Gate | Result |
| --- | --- |
| Strict merged-tree builds | `PresentationCore` passes on `net8.0`, `net9.0`, `net10.0`, and `net11.0`, with warnings treated as errors |
| Focused managed behavior | 21 discovered / 21 passed / 0 failed / 0 skipped on Linux .NET 10.0.13 |
| Whole-cohort coverage | 240/240 lines and 156/156 branches, 100% |
| Per-file coverage | Every file has 100% line coverage; every applicable branch denominator is 100% |
| Runtime metadata | All three public types are raw-exact against genuine WPF runtime 10.0.13 |
| Reference metadata | `StylusPointProperty` and `StylusPointProperties` are raw-exact; `StylusPointPropertyInfo` differs only in `Resolution` write nullability because the genuine runtime/source has an internal setter that REF omits |
| Source/test integrity | All 12 rows in `SOURCE-TEST-SHA256SUMS` passed before and after execution |

The public catalog has zero authored branches, so its branch metric is N/A. Its 22 executable field-initializer lines are all covered.

## Coverage

| Product file | Lines | Branches |
| --- | --- | --- |
| `StylusPointProperty.cs` | 20/20 (100%) | 6/6 (100%) |
| `StylusPointPropertyIds.cs` | 88/88 (100%) | 90/90 (100%) |
| `StylusPointProperties.cs` | 22/22 (100%) | 0/0 (N/A) |
| `StylusPointPropertyInfo.cs` | 28/28 (100%) | 12/12 (100%) |
| `StylusPointPropertyInfoDefaults.cs` | 81/81 (100%) | 46/46 (100%) |
| `StylusPointPropertyUnitHelper.cs` | 1/1 (100%) | 2/2 (100%) |

Coverage instrumentation changed the staged candidate and PDB, so the uninstrumented pair was restored from exact backups. `actor-restored-check.txt` and `cohort-restored-check.txt` are empty successful comparisons.

## Metadata authority

The pinned authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` and WindowsDesktop 10.0.13. The retained WPF source, neutral resources, REF/runtime manifests, and MIT license explain both the public contract and the single REF/runtime difference.

The current candidate assembly hash for the accepted .NET 10 metadata comparison is `8c5c0981f34a7894e27a9d91cf791cdf9b12f106297a866a99562c8fdbbd112e`. Its three runtime comparisons pass raw equality. The `StylusPointPropertyInfo` REF diff is exactly:

```text
/contract/properties/Resolution/nullability/write: Unknown -> NotNull
```

RPF follows the licensed implementation source and genuine runtime: `Resolution` has an internal setter. No normalization converts the raw REF result into an exact pass.

## Evidence layout

- `evidence/focused-current/` contains the merged-tree strict build, TUnit report, Cobertura report, per-file coverage gates, and restoration checks.
- `evidence/metadata-current/` contains the fresh candidate extraction, pinned REF/runtime contracts, raw comparison receipts, and hashes.
- `evidence/current-four-target/` contains the accepted merged-tree `net8.0`, `net9.0`, and `net11.0` owner-build receipts; the merged-tree `net10.0` receipt is in `focused-current/build`.
- `evidence/four-target-source-cohort/` preserves the earlier four-target pass for the same stylus source cohort before the concurrent logical-focus merge.
- `evidence/current-recheck-attempts/` retains the failed missing-assets and oversubscribed parallel attempts. They are not acceptance evidence.
- `evidence/upstream/` retains the exact WPF source inputs, neutral resource file, and license.

`EVIDENCE-SHA256SUMS` covers every evidence file. `SHA256SUMS` seals the dossier except itself.

## Scope boundary

This cohort supplies managed property metadata. It does not add `StylusPointDescription`, `StylusPoint`, collections, device discovery, HID translation, packet delivery, routed stylus events, or native OS integration. Tests ran on Linux and did not execute genuine Windows WPF. Direct English neutral messages match the pinned source, but satellite-resource localization remains absent.
