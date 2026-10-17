# Completion data contracts — 2026-10-17

This evidence set accepts four standalone WPF public types: `ContentPosition`, `GetPageNumberCompletedEventArgs`, `GetPageNumberCompletedEventHandler`, and `DataTransferEventArgs`.

The strict framework second build passed with zero warnings and errors in 2:02.18. A separate PDB review verifies six modules and all 1,068 source documents. Each contract passed its focused suite and its caller compiled against genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 reference assemblies and executed against the candidate implementation. DataTransferEventArgs acceptance uses the final caller third-launcher pass; the earlier binding failure and bad variance fixture assertion remain in the retained run history, and the corrected unrelated `Action` delegate strict-invalid-cast check passed.

| Contract | Focused cases | Executable lines | Branches | Raw metadata mutation controls rejected |
| --- | ---: | ---: | ---: | ---: |
| ContentPosition | 6 | 1/1 (100%) | 0 measured | 20 |
| GetPageNumberCompletedEventArgs | 8 | 8/8 (100%) | 0 measured | 147 |
| GetPageNumberCompletedEventHandler | Included above | Declaration only; N/A | N/A | 159 |
| DataTransferEventArgs | 3 | 9/9 (100%) | 0 measured | 126 |
| **Total** | **17** | **18/18 (100%)** | **0 measured** | **452** |

The metadata comparisons report raw and semantic equality. Each set of mutation controls was rejected. The handler declaration associated with the page-number event has no executable behavior to cover. Branch percentages are not applicable because no branches were measured.

## Evidence layout

The [evidence archive](evidence.tar.gz) contains root-level `results/`, `sources/`, and `fixture/` directories. Results retain the complete run history, comparison JSON, focused coverage JSON, Cobertura reports, and PDB/source proof. Sources retain source and configuration inputs; fixture retains the final caller fixtures and tooling sources. Verify the outer [SHA-256 manifest](SHA256SUMS), then the archive's inner `SHA256SUMS` after extraction.

The strict build receipt is `results/framework-second.log`; `results/pdb-review/identity-receipt.json` independently verifies six modules and all 1,068 source documents. Focused coverage receipts are `results/{ContentPositionParityV1433,GetPageNumberCompletedEventArgsParityV1434,DataTransferEventArgsParityV1435}/whole-source-coverage.json`. ContentPosition and page-number caller receipts are their `caller-launcher/receipt.json`; the final data-transfer caller receipt is `results/DataTransferEventArgsParityV1435/caller-third-launcher/receipt.json`. The first acceptance script stopped at an earlier data-transfer failure and is retained as history, not an aggregate success receipt. All four `*-comparison.json` files record raw equality and mutation controls.

This evidence supports only the named API contracts, the stated .NET 10.0.13 reference caller checks, and focused coverage. It makes no full-engine, all-target-framework, Windows-runtime-oracle, pagination, or binding-transfer-engine claim.
