# GTK recent-launch command measurements

The benchmark links the production command builder and measures an ordinary
escaped command, a 20,000-percent argument, and eight such arguments. The last
case exceeds the former 512 KiB script cutoff. Inputs are prepared outside the
measured operation; this measures command construction, not GTK activation.

On Windows 11, an Intel Core Ultra 9 185H, SDK 11.0.100 and BenchmarkDotNet
0.15.8 used an in-process toolchain, three warmups and ten measurements. Mean
and 99.9% confidence-interval half-widths, in microseconds:

| Runtime | Input | Before | After |
| --- | --- | ---: | ---: |
| .NET 10.0.15 | ordinary | 1.129 ± 0.022 | 1.025 ± 0.027 |
| .NET 10.0.15 | chunked | 712.926 ± 23.150 | 689.326 ± 38.538 |
| .NET 10.0.15 | oversized | 3969.646 ± 176.290 | 4139.505 ± 133.750 |
| .NET 11.0.0 | ordinary | 1.006 ± 0.038 | 0.998 ± 0.029 |
| .NET 11.0.0 | chunked | 694.047 ± 32.546 | 662.761 ± 13.744 |
| .NET 11.0.0 | oversized | 3714.157 ± 91.861 | 4377.861 ± 237.761 |

Overlapping intervals are inconclusive. The oversized comparison changes the
work done: the former result used the corrupting fallback, while the new result
constructs the encoded chunked command. These runs do not measure launching it.

Separate .NET 11 EventPipe sampled-thread traces of 1,000 oversized operations
showed `CreateChunked` at 65.13% inclusive and 0.58% exclusive after the change;
the prior implementation did not call it for this input. These percentages are
sampled thread time, not exact CPU time. GC-verbose allocation ticks attributed
samples to `System.String`, `System.Char[]` and `System.Text.StringBuilder`
within `CreateChunked`, in addition to allocations in the pre-existing script
and literal builders. Samples do not establish exact bytes per operation; many
allocations lacked an RPF frame. Before the change, the sampled allocation ticks
attributed 376 MB of `System.String` to `ForBookmarkItem` and 376 MB to `Create`;
the fallback also sampled 260 MB of `System.Char[]` in `AppendLiteral`. The final
run attributed 1,603 MB of `System.String` and 973 MB of `System.Char[]` to
`CreateChunked`; these totals are sampled bytes over the entire trace, not exact
per-operation allocation counts. Stack attribution can differ between runs.
The intermediate implementation allocated a string for each chunk; the final
version instead writes from spans. Both timed versions are retained in the raw
artifacts. The completed command and builder buffers remain allocated, and very
large inputs remain allocation-heavy. Writing into a pre-sized buffer may reduce
copies; this has not been evaluated.

Raw timing artifacts and traces for this run are under `C:/Temp/rpf-recent-*`.
Linux launch argument and environment limits remain independent of these
construction measurements.
