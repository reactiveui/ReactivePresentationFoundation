# Shader disassembly benchmark

This workload calls the real internal shader disassembler through a cached direct-call thunk created outside the measurement. It formats a decoded shader containing 1 or 8 repeated move instructions and one output instruction. Dynamic code is used only by the benchmark harness.

On Windows 11, Intel Core Ultra 9 185H, BenchmarkDotNet 0.15.8 in-process, Release, with 6 warmups and 20 iterations of 250 ms, the mean and BenchmarkDotNet error bounds in nanoseconds were:

| Repeated instructions | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
|---:|---:|---:|---:|---:|
| 1 | 267.4 ± 7.76 | 198.3 ± 5.08 | 260.1 ± 7.72 | 201.6 ± 7.54 |
| 8 | 974.6 ± 39.05 | 703.1 ± 17.13 | 888.2 ± 18.55 | 692.8 ± 18.08 |

The baseline used the previous PresentationCore assembly and its dependencies; the changed build also includes the subsequent analyzer and package updates. The intervals do not overlap in these cases, but the dependency difference and this limited workload prevent attributing the change solely to the formatting edit.

In separate 250,000-operation GcVerbose traces, baseline .NET 10/.NET 11 sampled weights at `ShaderDisassembler.GetRegisterName` included 149/145 MB `System.Object[]`, 123/109 MB boxed `System.Int32`, and 71/78 MB `ConcreteFormattableString`; those are sampled weights, not exact allocation totals. The changed traces still sampled 145/142 MB of `System.String` at that call site and 61/60 MB of `System.Char[]` at `WriteInstruction`. The strings and writer buffer are required by this formatting path; eliminating them would require a different output contract or further measured work. The trace includes setup. The .NET 11 changed trace also sampled boxed integers at the register-name site, so no zero-allocation claim is made.

Sampled-thread-time `WriteInstruction` self/inclusive proportions were 17.78%/66.35% and 19.58%/65.81% on .NET 10 baseline/changed, and 19.33%/66.58% and 26.63%/67.82% on .NET 11. Samples include runtime and harness overhead and are not isolated timings. Raw traces and the allocation inspection tool are under `C:\Temp`.
