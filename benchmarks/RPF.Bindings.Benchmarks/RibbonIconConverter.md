# Ribbon small icon reverse conversion

On 21 December 2026 the Windows x64 Release comparison called the public
`ConvertBack` with a null value and an ImageSource target, catching the
exception at the caller. There is no size-dependent path. Both builds used
BenchmarkDotNet in process, six warmups and fifteen measurement iterations.
The baseline threw NotSupportedException and the candidate threw the
NotImplementedException required by WPF. The timings below are means with
BenchmarkDotNet's 99.9% confidence interval half-width, in microseconds.

| Runtime | Baseline | Candidate | Repeat baseline | Repeat candidate |
| --- | ---: | ---: | ---: | ---: |
| .NET 10 | 1.370 ± 0.0798 | 2.035 ± 0.3598 | 1.405 ± 0.0839 | 1.367 ± 0.0920 |
| .NET 11 | 1.500 ± 0.0352 | 1.587 ± 0.2691 | 1.302 ± 0.0886 | 1.409 ± 0.0536 |

The repeat ran after profiling with collectors off. The repeat intervals
overlap on both runtimes. The first .NET 10 difference did not reproduce.
Timing is inconclusive. The change is retained for exception compatibility.

Separate EventPipe GcVerbose and sampled thread traces covered short
in-process runs with 65,536 invocations per iteration. TraceEvent attributed
allocation ticks only when the stack contained ConvertBack. The two sampled
types were the exception and SByte[] from throwing it. Counts include
warmup calls and are sampled bytes per trace, not per-operation estimates.

| Runtime and build | Exception bytes | SByte[] bytes | ConvertBack self / inclusive samples |
| --- | ---: | ---: | ---: |
| .NET 10 baseline | 39,624,616 | 57,415,920 | 0 / 7,561 |
| .NET 10 candidate | 39,298,200 | 57,750,264 | 0 / 9,358 |
| .NET 11 baseline | 39,192,640 | 57,856,408 | 2,380 / 5,341 |
| .NET 11 candidate | 39,935,888 | 57,165,648 | 5,039 / 11,489 |

These are sampled thread stacks, including runtime throw handling. They
do not isolate CPU time. Returning a sentinel would violate the exception
contract. Sharing a mutable exception would expose stack state across calls.
This failure path is outside rendering and frame processing.
