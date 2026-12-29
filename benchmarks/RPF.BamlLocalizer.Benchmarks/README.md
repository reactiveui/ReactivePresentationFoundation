# RPF.BamlLocalizer.Benchmarks

This measures `BamlLocalizer.UpdateBaml`, which rewrites compiled XAML (BAML) with translated values. Cases use documents of 10 and 200 buttons with several kinds of changed value.

The read benchmark measures construction of `BamlLocalizer` from a new read-only stream. It compares built-in property identifiers with a shared assembly, type and property table. The document bytes are prepared before measurement.

## Run it

```sh
dotnet run --project benchmarks/RPF.BamlLocalizer.Benchmarks -c Release -f net11.0 -- --filter "*" --inProcess
```

The project targets `net10.0` and `net11.0`.

## What to look for

A regression is more time or more allocated memory per update, most of all in `UpdateUnchanged`, which only copies records.

## Constructor comparison on Windows x64

BenchmarkDotNet ran in process in Release with concurrent workstation GC, six warmups and 16 measured iterations. Times are means in microseconds with half-widths of the 99.9% confidence interval. The baseline is 2a87532f with the same workload. Profilers were off during timing.

| Buttons | Property owner | .NET 10.0.15 baseline | .NET 10.0.15 changed | .NET 11.0.0 baseline | .NET 11.0.0 changed |
|---:|---|---:|---:|---:|---:|
| 10 | Built-in | 22.155 ± 0.2123 | 20.426 ± 0.1260 | 19.514 ± 0.4958 | 18.478 ± 0.2843 |
| 10 | Explicit | 8.781 ± 0.1706 | 8.128 ± 0.0568 | 7.909 ± 0.0849 | 7.506 ± 0.0603 |
| 200 | Built-in | 420.729 ± 7.4804 | 413.820 ± 9.9305 | 375.166 ± 2.9177 | 367.895 ± 3.5061 |
| 200 | Explicit | 138.969 ± 1.5967 | 133.241 ± 1.2102 | 125.476 ± 1.2020 | 123.464 ± 0.8030 |

The .NET 10 built-in 200-button intervals overlap, so that comparison is inconclusive. The built-in cases do not exercise assembly records. Their changing times indicate run-to-run variation, so the lower means alone cannot establish a speedup from assembly resolution.

Separate EventPipe sampled thread traces of 25,000 explicit-owner reads with 200 buttons recorded 0 self and 2,232 inclusive samples in `LoadBaml` on .NET 10 before the change and 0 and 2,194 after. On .NET 11 the counts were 1 and 2,168 before and 0 and 2,022 after. The changed `AddAssembly` had one inclusive sample per runtime, too few to estimate its cost.

GCVerbose attributed about 1,354 → 1,383 MB on .NET 10 and 1,417 → 1,410 MB on .NET 11 to string arrays in `BamlRecordParser.ReadRecord`. These are sampled estimates across all reads, excluding harness sites. Repeating with 250,000 ten-button reads exposed the assembly list backing array at `LoadBamlImp` and `AddAssembly`. The old string arrays accounted for about 12.9 and 9.3 MB respectively across the two runtimes. The new name and assembly pair arrays accounted for 13.0 and 13.1 MB. Inlining and sampling limit comparison. The initial four slots hold four additional references, 32 bytes on x64. Keeping the original name preserves the stream identity when it differs from RPF's assembly version. Keeping the resolved assembly avoids loading it again during lazy namespace discovery.
