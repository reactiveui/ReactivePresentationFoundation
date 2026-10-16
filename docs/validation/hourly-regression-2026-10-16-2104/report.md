# Hourly regression — 2026-10-16 21:04 UTC

The six existing Release `net10.0` suites passed **2,884 / 2,884 tests**, with 0 failures and 0 skipped. Both headless examples exited successfully and produced their expected output. This was a Linux consumer rebuild and execution; it makes no Windows or all-target-framework claim.

| Entrypoint | Passed / total or output | Exit | Run start UTC | Run end UTC |
| --- | --- | --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 | 2026-10-16T21:03:45.923478858Z | 2026-10-16T21:03:47.437738330Z |
| RPF.WindowsBase.Tests | 716 / 716 | 0 | 2026-10-16T21:03:47.443241663Z | 2026-10-16T21:03:50.478472930Z |
| RPF.Presentation.Tests | 1893 / 1893 | 0 | 2026-10-16T21:03:50.483172043Z | 2026-10-16T21:04:02.276898525Z |
| RPF.Wpf.Skia.Tests | 175 / 175 | 0 | 2026-10-16T21:04:02.281512440Z | 2026-10-16T21:04:05.654363369Z |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 | 2026-10-16T21:04:05.658867619Z | 2026-10-16T21:04:07.035245048Z |
| RPF.Media.Tests | 62 / 62 | 0 | 2026-10-16T21:04:07.039622086Z | 2026-10-16T21:04:08.803338117Z |
| ValueSerializer.Direct | `12.5` | 0 | 2026-10-16T21:04:08.805544125Z | 2026-10-16T21:04:08.859884570Z |
| DateTimeSerialization | `2026-10-16T12:34:56.1234567Z` from both matching values | 0 | 2026-10-16T21:04:08.861989785Z | 2026-10-16T21:04:08.907091721Z |

Eight strict consumer rebuilds succeeded with 0 warnings and 0 errors. All 1,009 files in the eight copied runtimes were pinned before execution and passed the post-run hash check. Producer/copy hash comparisons match for all recorded producer copies. These guards identify the tested binaries; they do not establish that every current uncommitted source edit was built.

This run covered the six named suites and two examples only. Native Servo tests were not executed in this checkpoint; it makes no full functional parity claim.

The source artifacts remain under [artifacts/hourly-regression-v7](../../../artifacts/hourly-regression-v7/). This package retains lossless gzip build/run logs in [logs/](logs/), six gzip TRX records in [trx/](trx/), [exact build and run times](times.tsv), [before hashes](pinned-before.sha256), [after checks](pinned-after-check.txt), [producer-copy hash guards](producer-copy-sha256.txt), and SHA-256 hashes for the 16 currently modified or untracked source files in [source-sha256.txt](source-sha256.txt). The recorded Git HEAD is `d861a8c6ce75850654515afeadb3973bcb146882`; the source hash file captures workspace contents at documentation preparation time and does not imply they were all represented by the built outputs. [records.sha256](records.sha256) covers this documentation package. The machine-readable [receipt](receipt.json) records totals, provenance, and limits.

Documentation preparation ran no builds, tests, or examples and changed no product sources. The next existing suite or example run is eligible no earlier than **2026-10-16 22:04:09 UTC**.
