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

## Emergency word-joiner breaks

Windows x64 Release, baseline cc540686 and the changed line breaker, with
identical inputs on the same machine. BenchmarkDotNet ran in process without
profilers, six warmups and 16 measurement iterations. Each operation formats
and disposes a line. Values are mean ± error in microseconds.

| Input | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
| --- | ---: | ---: | ---: | ---: |
| EmergencyJoiner | 1.185 ± 0.0158 | 1.224 ± 0.0148 | 1.132 ± 0.0098 | 1.157 ± 0.0091 |
| WordJoiner | 2.466 ± 0.0099 | 2.544 ± 0.0201 | 2.384 ± 0.0127 | 2.393 ± 0.0139 |

The emergency break took 39 ns more on .NET 10 and 25 ns more on .NET 11.
The wide line took 78 ns more on .NET 10. Its .NET 11 intervals overlap,
so the difference there is inconclusive. The breaker tracks hanging space
and reads nominal advances on overflow. Using visible widths alone changes
the dependent source length and can invalidate the wrong range after edits.

Separate EventPipe CPU and GCVerbose captures used 500,000 repetitions of the
mixed control profile with EmergencyJoiner. CPU entries are self / inclusive
samples. The GC entries are sampled decimal MB attributed to the nearest RPF
site, excluding setup and the harness.

| Site | .NET 10 baseline | .NET 10 changed | .NET 11 baseline | .NET 11 changed |
| --- | ---: | ---: | ---: | ---: |
| LineBreaker.Break CPU | 7 / 14 | 10 / 24 | 13 / 135 | 1 / 141 |
| LineBreaker at PortableTextFormatter.BuildLayout | 283 | 283 | 297 | 299 |
| LineSegment arrays at LineBreaker.ResolveOverflow | 21.5 | 22.4 | 21.7 | 21.7 |

The existing breaker owns the per-line state and the segment arrays retain
the selected line. The expanded inspection reuses the prepared segments.
Sampling and inlining limit attribution. These values cannot establish a
change in allocated bytes per operation.

Windows WPF 11.0.0 and RPF agreed on line length, dependent length, truncation
and overflow for 20 inputs at each ideal width from 1 through 10,000 with
Arial, Segoe UI and Times New Roman at 10 DIPs. These 600,000 comparisons
include repeated joiners, U+FEFF, spaces and a forced oversized first glyph.
The controlled-font formatter suite passed 427 tests with zero skips on
Windows and Fedora x64 under .NET 11.
