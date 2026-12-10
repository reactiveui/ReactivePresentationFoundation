# Security review — 10 December 2026

This follow-up inspected local `main` at `9ec8bcf67` and a candidate fix. The
Daybreak plugin was unavailable, so this is a source review with isolated
reproductions, not a Daybreak scan. The inputs and sentinels were synthetic.

## Confirmed: native dashboard copy escapes its workspaces

`tools/RPF.BuildTools/DashboardNativeSources.cs` reads linked `Include` values
from `samples/OperationsDashboard/OperationsDashboard.App/OperationsDashboard.App.csproj.before`
and copies those files into a native WPF baseline workspace. A parent path in an
include could select a file outside the repository and map it outside the
workspace. A linked source file or directory could read outside the repository;
a linked destination file or directory could redirect an overwrite outside the
workspace. A scratch reproduction against the parent code replaced an external
sentinel and copied an external secret marker. The boundary matters when a
build consumes a repository or generated project whose contents are not trusted.

The fix normalizes paths, limits linked inputs to the repository's `samples`
and `validation` directories, rejects symbolic links in source and destination
components, and confines every destination to the baseline workspace. Copying
deletes an existing output and creates its replacement without overwrite so a
leaf link inserted between validation and copy cannot redirect a write. The
existing validation sibling remains supported. Six TUnit cases cover parent
traversal, source file and directory links, destination file and directory
links, and the allowed validation sibling. Four of the first five tests failed
before the fix and all six pass with it. The real native dashboard linked-source
test also passes.

Path checks and the copy are separate filesystem operations. A hostile process
that can replace a parent directory during a copy may still race the checks.
The build's workspace should remain isolated from concurrently writable actors;
closing that race fully would require handle-relative filesystem operations.

## Other investigated areas

A source review of the Windows Shell, GTK, and Cocoa dialog paths found no
confirmed issue in the reviewed paths. It did not exercise native dialogs or
establish parity. `XmlDataProvider.Source` expands an internal DTD in both RPF
and a genuine WPF 11 probe: a 372-character input expanded to about one million
characters. A nested input targeting ten million characters was stopped by the
default .NET entity limit in both; an external file entity was not fetched.
Changing that WPF-visible behavior needs a compatibility decision, so this
review did not change it. The repository-wide NuGet vulnerability listing was
inconclusive because 59 projects lacked restore assets; no clean dependency
claim follows from that attempt.

## Verification

The six new tests passed with zero failures and skips on Windows 11 with .NET
10.0.14 and 11.0.0, and Fedora 45 under WSL with .NET 10.0.13 and
11.0.0-rc.3.26522.148. Fedora ran the Windows-built `net10.0` test binary.
The existing `NativeDashboardBaselineIncludesLinkedSources` case passed on
Windows and Fedora .NET 10. A targeted Windows Cobertura report, inspected
through Mtpunittestmcp, covered 96/99 lines and 49/60 branches of
`DashboardNativeSources`. macOS was not available. These tests change no WPF
public API inventory totals.

BenchmarkDotNet 0.15.8 measured the real `DashboardNativeSources.Copy` entry
point on Windows 11, Release, concurrent workstation GC, five warmups and 15
measured iterations. Each case includes one validation asset and fixed native
inputs. The parent DLL and candidate ran on the same machine in this session;
the table shows mean ± 99.9% confidence interval half-width in milliseconds.
Profiler collection was separate from these timed comparisons.

| Runtime | Linked sources | Parent repeat | Candidate |
| --- | ---: | ---: | ---: |
| .NET 10 | 1 | 3.740 ± 0.101 | 8.181 ± 0.281 |
| .NET 10 | 26 | 16.017 ± 1.327 | 31.725 ± 1.593 |
| .NET 11 | 1 | 4.741 ± 0.275 | 8.555 ± 0.344 |
| .NET 11 | 26 | 16.775 ± 0.476 | 32.371 ± 0.905 |

The intervals do not overlap: the validation adds about 4–5 ms to a small copy
and 16 ms to the larger one. An earlier candidate that staged temporary files
was slower still (11.97 and 45.28 ms on .NET 10) and was replaced. This helper
runs while preparing a build baseline, outside rendering or frame processing.

Separate EventPipe `GcVerbose` traces sampled 138.6 MB in the parent run and
272.9 MB in the candidate run. The candidate attributed 157.9 MB of sampled
`System.String` allocations to `EnsureNoReparsePoints`; parent samples were
mainly strings in linked-pattern and native-project copying. These are sampled
totals for whole benchmark runs with different pilot counts, not per-copy
allocation rates. Setup and harness events also appear, so the totals cannot
prove an exact allocation delta. Separate dotTrace Sampling snapshots were
captured for both versions, but their call trees were not inspected; no CPU
bottleneck or sampled self/inclusive time is claimed. Raw traces, profiles,
benchmark reports, and one-off tools are under the user scratch directory
outside this repository.
