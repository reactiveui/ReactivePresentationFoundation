# Hourly regression — 2026-10-16 19:54 UTC

The six existing Release `net10.0` suites passed **2,884 / 2,884 tests**, with 0 failures and 0 skipped. Both headless examples exited successfully and produced their expected output. This was a Linux consumer rebuild and execution; it makes no Windows or all-target-framework claim.

| Entrypoint | Passed / total or output | Exit | Run start UTC | Run end UTC |
| --- | --- | --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 | 2026-10-16T19:53:59.616825790Z | 2026-10-16T19:54:01.542306929Z |
| RPF.WindowsBase.Tests | 716 / 716 | 0 | 2026-10-16T19:54:01.548167078Z | 2026-10-16T19:54:05.477780298Z |
| RPF.Presentation.Tests | 1893 / 1893 | 0 | 2026-10-16T19:54:05.483847426Z | 2026-10-16T19:54:22.875501078Z |
| RPF.Wpf.Skia.Tests | 175 / 175 | 0 | 2026-10-16T19:54:22.880983082Z | 2026-10-16T19:54:27.489345735Z |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 | 2026-10-16T19:54:27.503295595Z | 2026-10-16T19:54:29.455985600Z |
| RPF.Media.Tests | 62 / 62 | 0 | 2026-10-16T19:54:29.462761400Z | 2026-10-16T19:54:32.287987505Z |
| ValueSerializer.Direct | `12.5` | 0 | 2026-10-16T19:54:32.292191557Z | 2026-10-16T19:54:32.377818372Z |
| DateTimeSerialization | `2026-10-16T12:34:56.1234567Z` from both matching values | 0 | 2026-10-16T19:54:32.381581926Z | 2026-10-16T19:54:32.452738344Z |

Eight strict consumer rebuilds succeeded with 0 warnings and 0 errors. The first Media build stopped because `project.assets.json` was absent. The runner then restored Media alone and resumed with Media and the two examples; it did not rerun completed suites or run tests before resuming. The initial failure and targeted restore are retained alongside the successful build/run logs.

All 1,009 files in the eight copied runtimes were pinned before execution and passed the post-run hash check. The producer/copy manifest records matching DLL hashes for each present producer copy. These guards identify the tested binaries; they do not establish that every current uncommitted source edit was built. Git HEAD and root invocation provenance at run time were not captured.

The source artifacts remain under [artifacts/hourly-regression-v6](../../../artifacts/hourly-regression-v6/). This report retains lossless gzip build/run logs in [logs/](logs/), six gzip TRX records in [trx/](trx/), [exact build and run times](times.tsv), [before hashes](pinned-before.sha256), [after checks](pinned-after-check.txt), [producer-copy hash guards](producer-copy-sha256.txt), and copies of the [initial runner](run-hourly-v6.sh.txt) and [resume runner](resume-hourly-v6.sh.txt). [records.sha256](records.sha256) covers the documentation package. The machine-readable [receipt](receipt.json) records the same totals and limits.

Documentation preparation ran no builds, tests, or examples and changed no product sources. The next existing suite or example run is eligible no earlier than **2026-10-16 20:54:33 UTC**.
