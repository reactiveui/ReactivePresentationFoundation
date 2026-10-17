# Completed v9 runtime cleanup

The root agent reviewed `CleanupHourlyV9.cs`, completed `--verify-only`, and then executed `--delete`. The exact final execution log is retained in `receipt.txt`.

The cleanup retired 1,006 generated v9 runtime files (1,460,927,294 bytes). It preserved exactly three active v140 host dependencies (1,009,152 bytes total), with their original SHA-256 values, under `artifacts/hourly-regression-v9/pinned/RPF.WindowsBase.Tests/`:

- `ReactiveUI.Primitives.dll`
- `ReactiveUI.Primitives.Core.dll`
- `ReactiveUI.Disposables.dll`

All 1,009 v10 runtime files were verified unchanged before and after deletion. The v9 logs, results, manifests, and durable v9 documentation were retained.

## Verification and scope

The C# tool is deliberately specific to this completed run. It hardcodes accepted evidence commit `b765ed5705218b2f2fa9e2d70305d75f9e0932cd` and checks the original 53 durable v10 manifest records, including 16 consumer logs and two producer logs. Before any deletion, it rejects linked paths, requires exact file and directory inventories, verifies runtime hashes and restoration records, and compares durable evidence bytes with that commit. The original v10 `report.md`, `receipt.json`, and outer `records.sha256` remain unchanged.

The first verification attempt refused an overbroad log count of 18 against the expected 16; no files were deleted. The check was corrected to count only the exact consumer-log directory, and the root agent completed final verification before deletion.

This is a completed cleanup receipt, not a rerun procedure. Full v9 verification now intentionally refuses the partially retained tree because its original 1,009-file inventory has been retired. Do not run deletion again. The nested `records.sha256` pins the cleanup tool, this README, and the exact receipt independently of the immutable outer evidence manifest.
