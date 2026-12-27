# TextLine control formatting

Windows x64 Release, BenchmarkDotNet in process, six warmups and 16 measurement
iterations per case. Baseline 624446ee and the changed formatter used the same
`FormatterControlBenchmarks.FormatLine` inputs, host and runtime settings.
Each operation formats and disposes one line. Values are mean ± BenchmarkDotNet
error in microseconds. Fedora verification shared the machine during these runs,
so differences include possible background load. Overlapping intervals are
inconclusive.

| Input | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
| --- | ---: | ---: | ---: | ---: |
| SoftHyphen | 2.390 ± 0.0513 | 2.757 ± 0.0630 | 2.225 ± 0.0381 | 2.610 ± 0.0761 |
| SoftHyphenSpaces | 2.341 ± 0.0903 | 3.206 ± 0.0800 | 2.162 ± 0.0202 | 3.170 ± 0.0995 |
| WordJoiner | 2.340 ± 0.0630 | 2.634 ± 0.0495 | 2.095 ± 0.0365 | 2.530 ± 0.0417 |
| Zwj | 1.214 ± 0.0649 | 1.425 ± 0.0792 | 1.303 ± 0.0543 | 1.317 ± 0.0155 |

The largest added cost occurs where the line now contains two additional runs.
Shaping the spaces separately would lose the kerning adjustment between a
space and the next letter. WPF 11 Arial at 10 DIPs gives the space before A
an advance of 2.23 DIPs instead of 2.78. The formatter shapes the pair together
and slices the result at a cluster boundary. This preserves the adjustment
and keeps the segments available for drawing and indexed glyph enumeration.

Separate EventPipe sample-profiler and GCVerbose runs used
`--formatter-control-profile` with 500,000 mixed repetitions per run.
The table reports self / inclusive sample counts and approximate decimal MB
of sampled allocations at the indicated RPF sites. Setup and benchmark-only
sites are excluded. JIT inlining can move samples between callers.

| Site | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
| --- | ---: | ---: | ---: | ---: |
| LinePreparer.AddShaped CPU | 2 / 2367 | 2 / 2202 | 3 / 1627 | 0 / 2326 |
| LineSegment at LinePreparer.AddShaped | 812 MB | 931 MB | 808 MB | 933 MB |
| Int32 arrays at ShapedRunData.Slice | no sample | 116 MB | no sample | 111 MB |

The segments own per-run source ranges and the sliced arrays hold relative
cluster starts and widths. Retaining the original single run fails the native
run-boundary checks. Pair lookup uses the face's existing font buffer and the
formatter rounds glyph advances in place. The traces measure line construction,
not steady-state frame rendering. No zero-allocation claim is made.
