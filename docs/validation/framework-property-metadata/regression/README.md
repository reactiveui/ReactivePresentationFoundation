# Unchanged regression actors on metadata final-005

The SDK, Skia and compatibility actors are byte-identical to the preceding content-ownership increment. Each executes once in a separate copied runtime with all eighteen final-005 product files substituted. Runtime manifests cover managed dependencies, symbols, configuration and native Skia/HarfBuzz libraries. No test or product rebuild occurs in this gate.

| Suite | Passed | Failed/skipped | Duration |
| --- | ---: | ---: | --- |
| SDK | 365 | 0/0 | 49.933s |
| Skia | 159 | 0/0 | 1.706s |
| Compatibility | 10 | 0/0 | 0.451s |

All three processes exit zero. The original TRX counters agree with the logs; `trx.sha256` identifies the local complete TRX files. These 534 regression cases are counted once in the increment's total.

Execution used Linux/.NET10 and a 768-MiB managed GC heap cap. For each actor:

```bash
DOTNET_GCHeapHardLimit=0x30000000 dotnet /absolute/copied-runtime/ACTOR.dll \
  --results-directory /absolute/new-results --report-trx --report-trx-filename full.trx
```

Actor filenames are `RPF.Sdk.Tests.dll`, `RPF.Wpf.Skia.Tests.dll` and `RPF.Wpf.Compatibility.Tests.dll`. Compiler CLI bytes remain those of the preceding increment; SDK tests exercise their actual source-generator/compiler paths.

Before and after execution, SHA256 checks pass for all 130 SDK, 128 Skia and 124 compatibility runtime files, the three actor DLLs, 103 test inputs, eighteen immutable products and four changed product sources. A final prepublication recheck also passes. Manifests retain original repository-root artifact paths as provenance; binaries are not included here. These local Linux results do not establish native Windows/macOS behavior or complete WPF parity.
