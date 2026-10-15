# Unchanged managed actor replay

These four test sources are unchanged in this feature. Existing test actors were copied into new private runtime directories and replayed against all eighteen final-007 DLL/PDB/XML products. This is fresh execution of frozen actors, not fresh test compilation. Presentation and SDK tests, which have new source, are recorded separately in [compatibility](../compatibility/README.md).

| Suite | Passed | Failed / skipped | Duration |
| --- | ---: | ---: | --- |
| WindowsBase | 137 | 0 / 0 | 3.811 s |
| Skia | 159 | 0 / 0 | 6.543 s |
| Binary compatibility | 10 | 0 / 0 | 2.908 s |
| Core | 34 | 0 / 0 | 2.819 s |

All 340 cases passed. Each process used Linux x64 .NET 10.0.12, a 768 MiB managed heap limit, a 120-second timeout and separate result directory. Timing is test duration, not a performance comparison.

The WindowsBase actor is `2dee203ce9c7cf128d45cf246d2ed6c57f19f8133a8f157a3107c84953b73b29`, retained by the preceding read-only-registration tests. Skia `7c4c9f77…` and compatibility `22c98dab…` come from the framework metadata regression runtimes. Core is `772e6df7…`, previously retained by the prepared-property protocol tests. The sixteen original DLL/PDB/deps/runtimeconfig identities, 79 current source/config files and all copied runtime files are pinned in the published ledgers.

After execution, the original actors, all 578 copied runtime files, all 79 sources, eighteen producer products and 23 changed product sources passed their original SHA256 checks. Native Skia/HarfBuzz assets came from the frozen Skia runtime; they were not rebuilt. Product and source builds are recorded in the compatibility group.

The actual invocation, with the suite's actor and new directory substituted, was:

```text
dotnet /absolute/private-runtime/SUITE.dll --report-trx --report-trx-filename full.trx --results-directory /absolute/new-results --progress off
```

The root also independently compared the before and after declaration records for all 318 accessible candidate classes. Exactly twenty classes changed: all twenty became unsealed. The only additional declaration changes were the protected `DrawingContext.Dispose(bool)` extension and removal of FontFamily's typed equality member and self-IEquatable interface. `declaration-deltas.json` retains this comparison. Broader WPF discrepancies remain in the declaration audit.

Raw test summaries, exit codes and complete TRX text are retained. No failures, skips or filtering were used in these four suites.
