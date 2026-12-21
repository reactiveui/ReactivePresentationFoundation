# Block container caret evidence

The editor keeps its UTF-16 projection unchanged. Caret assignment, horizontal
movement, selection endpoints and structural deletion retain the corresponding
symbol pointers at block object boundaries.

Windows 11 x64, Intel Core Ultra 9 185H; Release; concurrent workstation GC.
BenchmarkDotNet 0.15.8, in-process toolchain, three warmups and ten iterations.
Baseline is origin/main 0d1b97c in a detached worktree with the identical workload.
The operation contains the public caret assignment or editing command, with
setup excluded. Parameters are the number of preceding paragraphs.

.NET 11.0.0 results, mean +/- BenchmarkDotNet 99.9% half width, microseconds:

| Operation | Paragraphs | Baseline | Change |
|---|---:|---:|---:|
| AssignBothPositions | 1 | 7.193 +/- 0.9190 | 4.452 +/- 0.1764 |
| AssignBothPositions | 100 | 8.445 +/- 0.7337 | 4.803 +/- 0.1025 |
| MoveAcrossBoundary | 1 | 14.863 +/- 2.2035 | 10.612 +/- 0.8148 |
| MoveAcrossBoundary | 100 | 16.321 +/- 1.1935 | 12.035 +/- 0.9835 |

.NET 10.0.15 results with the same settings, microseconds:

| Operation | Paragraphs | Baseline | Change |
|---|---:|---:|---:|
| AssignBothPositions | 1 | 8.111 +/- 0.3986 | 4.846 +/- 0.1723 |
| AssignBothPositions | 100 | 8.497 +/- 0.7573 | 5.196 +/- 0.1458 |
| MoveAcrossBoundary | 1 | 16.719 +/- 4.0106 | 11.007 +/- 0.2967 |
| MoveAcrossBoundary | 100 | 16.914 +/- 3.3359 | 11.735 +/- 0.6335 |

The final candidate timings were repeated after the ordinary-text early return and method extraction. Other local builds ran
in this session, so these measurements carry host noise; no general performance
claim is made. The movement workload now visits the additional symbol stop, so
its baseline and changed caret destinations intentionally differ.

Separate EventPipe captures used GcVerbose plus the sample profiler on the real
BenchmarkDotNet workload. Matching `RichTextBox.set_CaretPosition` in the stacks:
baseline 65056 total CPU samples, 1643 inclusive and 0 self; changed 64846 total,
277 inclusive and 0 self. These are sample counts, not CPU milliseconds.
Sampled allocation types beneath the setter include TextPointer, weak references
and their backing arrays, EditorState and RoutedEventArgs. Baseline sampled
TextPointer bytes were 43659536; changed 6174560. Invocation counts and profiling
runs differ, so these totals do not establish an allocation reduction or rate.
The pointer allocations arise through selection normalization and pointer
tracking; history snapshots and routed selection notifications also remain.
Reusing the supplied symbol endpoints avoids reconstructing them from text
offsets. This change makes no zero-allocation claim. Raw traces and logs live
outside the repository under C:/Projects/block-caret-*.

Windows .NET 10 and .NET 11 Release builds: zero warnings/errors; on each runtime 28 existing container
tests and the new caret test pass without skips. Linux and macOS have not
verified this change. No WPF oracle or Native AOT claim is made.

MTP's file coverage inspection of the new helper from the focused caret test
reports missed lines 20, 26, 60 and 66, plus six partial branches. This focused
report excludes the separately passing existing container tests and does not
claim complete branch coverage. Its method lookup could not resolve the partial
RichTextBox class, so the file lookup was used.
