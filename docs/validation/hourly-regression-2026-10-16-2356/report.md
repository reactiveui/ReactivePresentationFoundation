# Hourly regression — 2026-10-16 23:56 UTC

The six existing Release `net10.0` suites passed **2,884 / 2,884 tests**, with 0 failures and 0 skipped. Both headless examples exited successfully with their expected values. This was a Linux consumer rebuild and execution; it makes no Windows or all-target-framework claim.

| Entrypoint | Passed / total or output | Exit | Run start UTC | Run end UTC |
| --- | --- | --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 | 2026-10-16T23:55:55.689736657Z | 2026-10-16T23:55:57.139736620Z |
| RPF.WindowsBase.Tests | 716 / 716 | 0 | 2026-10-16T23:55:57.143745111Z | 2026-10-16T23:56:00.434729812Z |
| RPF.Presentation.Tests | 1893 / 1893 | 0 | 2026-10-16T23:56:00.439475097Z | 2026-10-16T23:56:12.460970052Z |
| RPF.Wpf.Skia.Tests | 175 / 175 | 0 | 2026-10-16T23:56:12.475521057Z | 2026-10-16T23:56:15.769969244Z |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 | 2026-10-16T23:56:15.774355099Z | 2026-10-16T23:56:17.030771461Z |
| RPF.Media.Tests | 62 / 62 | 0 | 2026-10-16T23:56:17.035273974Z | 2026-10-16T23:56:18.734264284Z |
| ValueSerializer.Direct | `12.5` | 0 | 2026-10-16T23:56:18.736439087Z | 2026-10-16T23:56:18.789585084Z |
| DateTimeSerialization | `2026-10-16T12:34:56.1234567Z` from both matching values | 0 | 2026-10-16T23:56:18.791864243Z | 2026-10-16T23:56:18.839435587Z |

Eight strict consumer rebuilds succeeded with 0 warnings and 0 errors. All 1,009 files across the eight copied runtimes were pinned before execution and passed the post-run hash check. A final comparison using absolute paths confirmed the before and after manifests were byte-identical across all files. Producer/copy byte equality is recorded with SHA-256, alongside the complete post-run inventory; the hourly package has no separate loaded-MVID audit. These receipts identify the tested binaries; the Git HEAD by itself does not describe all source represented by them.

The producer build and all runs occurred with HEAD `16ea03a4`. Commit `77a0ad3f` was recorded at 23:57:43 UTC, after the final run ended at 23:56:18. The tested binaries include newly guarded compiled input-enum sources and readers from before their later commits. The retained producer/copy receipt preserves their byte hashes. The authoritative producers were System.Xaml `xaml-readers-composed-v130` (strict build: 10.15 s, 0 warnings, 0 errors) and PresentationCore `input-enums-composed-v127` (strict build: 32.40 s, 0 warnings, 0 errors); the other producer bytes were from the pre-existing verified closure.

Two newer focused validations are recorded separately: XML reader: 167 cases, 606/609 lines and 499/504 branches and object reader: 178 cases, 502/502 lines and 431/436 branches. These scopes do not add to the hourly 2,884 total and are not merged into it. Pipeline166 was not rerun: its last actual run was 2026-10-16 22:59:18 UTC, so it became eligible again at 23:59:19 UTC. The newer results there were data-only metadata passes, not test executions.

This run covered the six named suites and two examples only. Native Servo tests were not executed; it makes no full functional parity claim. The next complete existing suite/example run is eligible at **2026-10-17 00:56:19 UTC**, one hour after the latest first-run start in this bundle (`DateTimeSerialization`, 23:56:18.791864243Z).

This package retains lossless gzip build/run logs in [logs/](logs/), six gzip TRX records in [trx/](trx/), [exact build and run times](times.tsv), [before hashes](pinned-before.sha256), [after hashes](pinned-after.sha256), [after checks](pinned-after-check.txt), [producer/copy hash guards](producer-copy-sha256.txt), [machine-readable receipt](receipt.json), and [package checksums](records.sha256). The latest v9 pinned runtimes remain under the read-only source artifacts at [artifacts/hourly-regression-v9](../../../artifacts/hourly-regression-v9/); this report does not copy raw runtimes or large HTML/JSON test reports. The older generated v8 raw runtime was later retired: 1,009 hash-verified files totaling 1,460,555,908 bytes were removed after guarded SHA-256, exact file and directory inventory, confinement, and no-reparse-point checks. The v9 runtime hashes, restoration check, and accepted report were verified before deletion. All v8 logs, results, and manifests remain preserved. The empty `RPF.WindowsBase.Tests/artifacts` directory was explicitly included in the expected inventory and removed with the retired v8 tree. See the [retirement receipt](cleanup/retirement-receipt-v4.log), [cleanup helper source](cleanup/CleanupHourlyV8.cs), and [project file](cleanup/CleanupHourlyV8.csproj).

Documentation preparation copied and compressed captured evidence only; it ran no builds, tests, examples, or source changes.
