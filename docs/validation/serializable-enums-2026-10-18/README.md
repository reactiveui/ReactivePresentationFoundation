# Serializable enum metadata correction — 2026-10-18

Status: **accepted**. This record covers the runtime-authoritative `Serializable` metadata on `System.Windows.Input.TabletHardwareCapabilities` and `System.Windows.Navigation.JournalOwnership`.

## Result

Two source-only metadata annotations close the last runtime differences in the 310-enum WPF audit. No names, values, underlying types, owner assemblies, visibility, or `Flags` semantics changed.

| Gate | Result |
| --- | --- |
| Strict owner builds | 8/8 passed: both owners on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| `net8.0` full audit | Runtime 310 equal / 0 different; REF 268 equal / 42 different |
| `net9.0` full audit | Runtime 310 equal / 0 different; REF 268 equal / 42 different |
| `net10.0` full audit | Runtime 310 equal / 0 different; REF 268 equal / 42 different |
| `net11.0` raw full audit | 620 comparisons differ; runtime differences are exactly 310 `System.Runtime` 10→11 field-type identities; REF adds the same established 42 metadata differences |
| Scoped enum bodies | 0 methods and 0 constructors in all eight compiled contracts |
| Coverage | Executable line/branch denominators are zero; N/A |

The .NET 11 result is deliberately reported as raw inequality. The pinned WPF authority targets .NET 10 and names `System.Int32, System.Runtime, Version=10.0.0.0`; the RPF .NET 11 outputs correctly name version 11. No runtime comparison has any non-version difference. The REF side has the same 310 framework-version differences plus the established 42 reference/runtime metadata differences. For the two types in this correction, those additional REF differences are only `/contract/flags` because REF omits `Serializable`.

## Source cohort

| Owner | Source SHA-256 | Output SHA-256 by target |
| --- | --- | --- |
| `PresentationCore` | `4413e66c...e5d` | net8 `ffdf1bb8...3e68`; net9 `bc34b6d2...2fba`; net10 `6ddc5143...70b`; net11 `d4fe6e37...bf47` |
| `PresentationFramework` | `d9c64f67...a68c` | net8 `c3288889...0a5`; net9 `77c24a69...388`; net10 `84f7b6cc...381`; net11 `40044e4b...b47` |

The complete hashes are retained in `evidence/actual-builds/actors.sha256`. The validation started from repository revision `4a2dfcc6a4f701c437f106bd65150c1b595267c1` with the two exact source hashes above applied in the working tree.

## Authority

The WPF source authority is dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` for WPF 10.0.13. The retained implementation source contains `[Serializable]`; the retained generated reference excerpts omit it. `evidence/upstream/LICENSE.TXT` retains the MIT license.

| Genuine authority | SHA-256 |
| --- | --- |
| REF `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Runtime `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |
| REF `PresentationFramework.dll` | `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8` |
| Runtime `PresentationFramework.dll` | `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019` |

## Evidence layout

- `evidence/actual-builds/` contains bounded receipts, stdout/stderr logs, and output hashes for all eight strict builds.
- `evidence/actual-audits/net8.0` through `net11.0` retain input manifests, bounded receipts, full summaries, and complete contracts for the two corrected types.
- `evidence/net11-audit-tool/` retains the bounded audit source adjustment and its pinned 167-file .NET 11 reference-pack manifest. This permits the existing raw audit to resolve candidate .NET 11 identities without changing comparison semantics.
- `evidence/baseline-inputs/` preserves the pre-correction 308/2 runtime baseline.
- `evidence/upstream/` retains licensed source/reference excerpts and provenance.
- `SOURCE-PROVENANCE-SHA256SUMS` covers the original source packet. `EVIDENCE-SHA256SUMS` covers every retained evidence file, and `SHA256SUMS` seals the complete accepted dossier except itself.

Metadata inspection does not execute genuine WPF. Hardware tablet packets, `Frame` navigation, Windows serialization, and native backend behavior remain outside this declaration-only scope.
