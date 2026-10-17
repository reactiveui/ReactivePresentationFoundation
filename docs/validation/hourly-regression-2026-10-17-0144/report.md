# Hourly regression — 2026-10-17 01:44 UTC

The six existing Release `net10.0` suites passed **2,884 / 2,884 tests**, with 0 failures and 0 skipped. Both headless examples produced their expected values and exited 0. This receipt covers Linux consumer rebuilds and execution.

| Entrypoint | Passed / total or output | Exit | Run start UTC | Run end UTC |
| --- | --- | --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 | 2026-10-17T01:43:53.889481945Z | 2026-10-17T01:43:55.472938715Z |
| RPF.WindowsBase.Tests | 716 / 716 | 0 | 2026-10-17T01:43:55.478648488Z | 2026-10-17T01:43:58.585782666Z |
| RPF.Presentation.Tests | 1893 / 1893 | 0 | 2026-10-17T01:43:58.590271375Z | 2026-10-17T01:44:14.177568209Z |
| RPF.Wpf.Skia.Tests | 175 / 175 | 0 | 2026-10-17T01:44:14.182163136Z | 2026-10-17T01:44:21.179774039Z |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 | 2026-10-17T01:44:21.194597237Z | 2026-10-17T01:44:25.573141208Z |
| RPF.Media.Tests | 62 / 62 | 0 | 2026-10-17T01:44:25.585931651Z | 2026-10-17T01:44:31.195484749Z |
| ValueSerializer.Direct | `12.5` | 0 | 2026-10-17T01:44:31.200971197Z | 2026-10-17T01:44:31.467301236Z |
| DateTimeSerialization | two identical lines: `2026-10-16T12:34:56.1234567Z` | 0 | 2026-10-17T01:44:31.472580896Z | 2026-10-17T01:44:31.675351182Z |

Eight strict consumer rebuilds completed with 0 warnings and 0 errors, using `Release`, `net10.0`, `BuildProjectReferences=false`, `UseSharedCompilation=false`, and disabled build servers. Core and WindowsBase completed at 01:01:42.929680731Z and 01:02:22.065380316Z. The initial Presentation build started at **01:02:22.294483119Z** and was interrupted before any test execution; the exact interruption instant was not captured. Its completed build resumed at **01:40:02.969169012Z**. The two earlier completed consumers were reused, and the remaining six completed rebuilds followed. The overwritten partial Presentation build log is unavailable; the two start records remain in [times.tsv](times.tsv). No test or example ran before **01:43:53.889481945Z**. Each suite and example then ran exactly once, with no test retries. The [initial](run-hourly-v10.sh.txt) and [resume](resume-hourly-v10.sh.txt) scripts preserve the commands and reuse policy.

All **1,009 files** across the eight copied runtimes were pinned before execution. The original post-run SHA-256 check and root's independent post-run check both passed all 1,009 entries. The complete recursive [before](pinned-before.sha256) and [after](pinned-after.sha256) inventories use identical absolute paths and compare byte-for-byte equal. An initial root inventory used relative paths and therefore differed in path text; the corrected absolute-path inventory proves byte equality without another execution. The [producer/copy guard](producer-copy-sha256.txt) records identical producer and copied DLL hashes; the runner also compared available PDB bytes. There is no separate loaded-MVID audit.

The compiled producer closure includes the twenty text/font enum contracts associated with `b42ddd52d5120c923ad9351bcb1b4ed4be1c726b` and the incremental XAML XML writer associated with `cef4cf77a4ed104f5822d86ac431bce6a12e70ab`. PresentationCore came from the guarded [text-enums-composed-v189](producers/text-enums-composed-v189/) build (33.62 s, 0 warnings/errors); System.Xaml came from the guarded [xaml-writer-composed-v180](producers/xaml-writer-composed-v180/) build (12.62 s, 0 warnings/errors). Retained source, dependency, and actor hash receipts distinguish these producer snapshots from repository HEAD. Other producer bytes belong to the pre-existing verified closure.

The consumer-start Git HEAD was not captured, so this report does not assert a single HEAD for the entire interrupted build and execution. Root observed `b42ddd52` before checks; `fb1d6b99` (01:43:15 UTC) and `0cddca9b` (01:43:38 UTC) were recorded during the rebuild window as validation-evidence/documentation changes. SHA-256 receipts identify the binaries actually executed even when HEAD changes. New API or behavior certification remains in the separate focused validations; this existing-suite result adds no cases from those validations to the 2,884 total.

The latest entrypoint ended at **2026-10-17T01:44:31.675351182Z**. The earliest safe next complete existing suite/example run is **2026-10-17 02:44:32 UTC**, rounded up beyond one hour after the latest start (and also beyond one hour after the final end). This package makes no Windows, native UI, native Servo, all-target-framework, or full functional parity claim.

Retained evidence includes lossless gzip [build/run logs](logs/), six gzip [TRX records](trx/), [TRX counts](trx-summary.tsv) parsed with the DTD-disabled [C# XML helper](ParseTrx.cs), [exact times](times.tsv), hash inventories and checks, [machine-readable receipt](receipt.json), and [package checksums](records.sha256). Gzip records were decompressed and compared to their captured originals. The latest [v10 raw pinned runtimes](../../../artifacts/hourly-regression-v10/) remain intact; this documentation task deleted no artifact and copied no large runtime or HTML/JSON test report.

Documentation preparation read and compressed captured evidence and compiled/executed only the C# TRX-reading utility. It ran no product or consumer build, suite, example, or source change.
