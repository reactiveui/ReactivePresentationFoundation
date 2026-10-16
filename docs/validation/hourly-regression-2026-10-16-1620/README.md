# Hourly regression — 2026-10-16 16:20 UTC

The five existing Release `net10.0` executable test suites passed **2,813/2,813 tests**, with zero failures or skips. Two existing headless sample entrypoints also passed. All seven entrypoints ran exactly once, from **16:20:26.524265 through 16:20:46.911509 UTC** on 2026-10-16.

| Existing suite | Passed |
| --- | ---: |
| RPF.Core.Tests | 34 |
| RPF.WindowsBase.Tests | 713 |
| RPF.Presentation.Tests (PresentationFramework suite) | 1,887 |
| RPF.Wpf.Skia.Tests | 175 |
| RPF.Rendering.Skia.Tests | 4 |
| Total | 2,813 |

`ValueSerializer.Direct` verified the custom Distance serializer roundtrip and printed `12.5`. `DateTimeSerialization` verified direct/discovered DateTime serializer ticks and Kind roundtrips and printed two timestamps. These are headless entrypoints; this receipt makes no display/server execution claim.

## Source identity and composed binaries

The pre-merge repository HEAD was **`85945b62a9f95dd021f43f1edc8f203212ab6b95`**. This identifies the source checkout context, not a rebuild of that entire revision. Results belong to the actual retained binary composition described below. They do not validate the upcoming main merge or the unbuilt Run, class-handler, resource-exception, or attribute work.

Only the seven consumers were built, using `dotnet build <project> --no-restore -c Release -f net10.0 -p:BuildProjectReferences=false -m:1 -v:minimal`; all builds exited 0 with no warnings or errors. The two samples first needed sample-only restores with `BuildProjectReferences=false` and `RestoreRecursive=false`. No product producer was rebuilt. Environment setup was `source /workspace/setup/activate.sh` with `DOTNET_PROCESSOR_COUNT=2`.

Product output reads were frozen from 16:18 until all consumer builds and copies completed. Complete consumer output directories were copied into `artifacts/hourly-regression-v3/pinned/` before execution. Each run invoked its copied DLL directly with `dotnet`. Exact commands, times, exits, counts, and entrypoint SHA-256 values are in [build-results.json](records/build-results.json) and [run-results.json](records/run-results.json).

The composition is intentionally recorded as mixed producer outputs: PresentationFramework had been compiled against the preceding PresentationCore `2d29dd7c9c3326af505818c63806fa14a0604f3c173dd99648190b7a0b8780f9`, while the actual PresentationCore runtime input was `51e3a8f94eb4d4e55ec820a7ca22a91e37172c1dc617181657706b81b654d12b`. The PresentationFramework runtime DLL was `7f0cf4f83242253c164dffa4d874ba7338ed5127f5c2b49c71a2763ad8f8e2a0`. Passing consumers establish this composition's observed behavior; they do not establish a synchronized producer rebuild.

[composed-product-inputs.json](records/composed-product-inputs.json) maps each loaded product DLL to its SHA-256 and matching original producer paths. [product-input-sha256.json](records/product-input-sha256.json) preserves the original producer own, transitive-copy, and reference-input hashes, including the preceding PresentationCore copy. The seven `*.pinned-sha256.json` records preserve the pre-run copied runtime manifests. All runtime DLL/SO/config hashes remained unchanged after execution. One copied previous WindowsBase generated TestResults JSON report was overwritten by the new run; its original hash remains in the manifest and the change is explicitly classified in [summary.json](records/summary.json).

## Retained evidence and cadence

[records.sha256](records.sha256) hashes the selected compact records. [summary.txt](records/summary.txt) supplies the concise result and entrypoint hashes; [receipt-notes.txt](records/receipt-notes.txt) records execution scope and limitations. Full logs, generated reports, and copied runtime binaries remain in the ignored `artifacts/hourly-regression-v3/` evidence directory; this documentation does not duplicate binaries or large HTML reports.

This receipt adds documentation and selected evidence only; source and test code are unaffected. No build, test run, or sample execution was performed while preparing it. The next execution of existing full suites/examples must be **no earlier than 2026-10-16 17:20:47 UTC**.
