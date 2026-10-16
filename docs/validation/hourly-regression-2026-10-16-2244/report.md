# Hourly regression — 2026-10-16 22:44 UTC

The six existing Release `net10.0` suites passed **2,884 / 2,884 tests**, with 0 failures and 0 skipped. Both headless examples exited successfully with the expected values. This was a Linux consumer rebuild and execution; it makes no Windows or all-target-framework claim.

| Entrypoint | Passed / total or output | Exit | Run start UTC | Run end UTC |
| --- | --- | --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 | 2026-10-16T22:44:21.279969200Z | 2026-10-16T22:44:22.672218512Z |
| RPF.WindowsBase.Tests | 716 / 716 | 0 | 2026-10-16T22:44:22.678327029Z | 2026-10-16T22:44:25.802391449Z |
| RPF.Presentation.Tests | 1893 / 1893 | 0 | 2026-10-16T22:44:25.806741290Z | 2026-10-16T22:44:37.636777667Z |
| RPF.Wpf.Skia.Tests | 175 / 175 | 0 | 2026-10-16T22:44:37.640933066Z | 2026-10-16T22:44:40.687910821Z |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 | 2026-10-16T22:44:40.692004513Z | 2026-10-16T22:44:42.071544932Z |
| RPF.Media.Tests | 62 / 62 | 0 | 2026-10-16T22:44:42.086932509Z | 2026-10-16T22:44:43.875780251Z |
| ValueSerializer.Direct | `12.5` | 0 | 2026-10-16T22:44:43.877893498Z | 2026-10-16T22:44:43.929157977Z |
| DateTimeSerialization | `2026-10-16T12:34:56.1234567Z` from both matching values | 0 | 2026-10-16T22:44:43.931842022Z | 2026-10-16T22:44:43.977434716Z |

Eight strict consumer rebuilds succeeded with 0 warnings and 0 errors. All 1,009 files across the eight copied runtimes were pinned before execution and passed the post-run hash check. Producer/copy hash comparisons match for the recorded producer copies. These guards identify the tested binaries; they do not establish that every current source edit was built.

The producer build captured `bba41c4c71fa1e284394ea84d0c8a516c0fcd2a8` (`4e08c0572378fd77b98d37b4ccbc30bb2beda3f6` parent) before commit `f2dea177d094e6a742458e60ebb78f00ae29e646` was created. That later commit records source already compiled in the captured build; it is not the Git HEAD at capture time. The producer/copy hash record preserves binary identity. A separate focused SX actor v66 cohort (SHA-256 `197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162`, 490 rows and 6,296 oracle cases) passed separately; those cases are not part of the hourly 2,884 total.

This run covered the six named suites and two examples only. Native Servo tests were not executed; it makes no full functional parity claim.

This package retains lossless gzip build/run logs in [logs/](logs/), six gzip TRX records in [trx/](trx/), [exact build and run times](times.tsv), [before hashes](pinned-before.sha256), [after checks](pinned-after-check.txt), [producer-copy hash guards](producer-copy-sha256.txt), [machine-readable receipt](receipt.json), and [package checksums](records.sha256). Pinned runtimes remain under [artifacts/hourly-regression-v8](../../../artifacts/hourly-regression-v8/); only reports and compact raw evidence are retained here. The older v7 report remains available at [21:04 UTC](../hourly-regression-2026-10-16-2104/report.md). Its generated ignored runtimes have been retired after v8 verification; the retained logs, TRX, and hash receipts are durable records, not a promise of exact replay from those retired binaries.

Documentation preparation copied and compressed captured evidence and changed no product sources; it ran no builds, tests, or examples. The next hourly suite or example run is eligible no earlier than **2026-10-16 23:44:44 UTC**.
