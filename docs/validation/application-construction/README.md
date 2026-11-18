# Application construction validation

On Debian 13 x64, the final portable Application construction repair passed strict Release builds and all 884 Presentation tests on each of .NET 8, 9, 10 and 11: 3,536 passing cases, zero failures or skips. All builds reported zero warnings/errors with StyleSharp, PerformanceSharp and SecuritySharp 5.1.4. The actual Presentation matrix retains source/build controls, output hashes, loaded test identities and raw results; build and test logs retain their original timestamps and paths.

The startup matrix separately records four strict probe builds and 24 fresh processes: six genuine scenarios per runtime, each exit zero with every required observation true. These cover Current inside derived construction, two real 64-byte window-host allocations released despite constructor/cleanup failures, same/foreign owner rejection, foreign factory publication, caller-before-factory rejection and failed-before-base construction followed by a later caller. The token preserves the original factory exception, stores the first later cleanup exception separately and captures ownership only while the synchronous factory is active. SafeHandle native-release counts are separate from deterministic host-disposal counts; fallback finalization cannot conceal skipped required cleanup. No fallback-finalizer execution is claimed.

Two negatives were executed before repair. With the original published Application and the new constructor-observation regression, the strict .NET 10 suite passed 883 of 884 cases: derived construction threw “No application has been activated.” The original construction token then failed the late-adoption case, exit one: it adopted a later caller and closed its real host. The final token passes that case on all four runtimes. Intermediate strict analyzer failures and restore attempts remain under `attempts`; they are distinct from final passing executions.

## Managed allocation observations

The preparation receipt verifies every file in the original 25-file frozen runtime against its original composition receipt, and checks five selected baseline source files against commit `18904e5`. It prepares exclusive old/new runtime bundles without replacing baseline dependencies. The measurement DLL, deps.json and runtimeconfig.json are identical in both bundles. The consumer sample build passed with zero warnings/errors; referenced product projects retained their strict analyzers. An initial artifact-location build inherited product analyzer rules and failed; its diagnostics are retained. The preparation helper's first `dotnet run` reported a build failure without diagnostics; a separate actual strict build passed, then executing its built DLL prepared the bundles successfully. No earlier failed attempt is relabeled successful.

All six actual fresh processes exited zero. The runs used old/new order for each of three repetitions, after build-server shutdown and an empty active-compiler observation. Each retained 1,000,000 references to the actual current application on its owner thread. Warm reads and measured reads allocated zero current-thread managed bytes in every run. Setup allocated 8,000,712 bytes, separately from construction and activation.

| Phase | Original bytes, each run | Repaired bytes, each run |
| --- | ---: | ---: |
| One genuine Application construction | 5,664 | 6,248 |
| Explicit activation | 584 | 0 |
| Construction plus activation | 6,248 | 6,248 |
| 1,000 warm Current reads | 0 | 0 |
| 1,000,000 retained Current reads and checks | 0 | 0 |

The retained-read elapsed observations were 19.162828, 15.623795 and 11.884839 ms for the original bundle, and 12.393598, 13.560034 and 11.273076 ms for the repaired bundle. Preserve the raw old and new repetitions. These are descriptive observations, without a stable speed ranking: the interval includes a helper, loop, array stores and reference checks, with possible tiering, scheduling and GC effects. Single real singleton construction is cold and cannot be repeatedly warmed in one process. Process startup, hashing, reporting and cleanup are outside intervals.

## Scope and reproduction

Follow the [six-case reproduction commands](../../application-construction-lifetime.md) and [reusable C# benchmark](../../../benchmarks/ApplicationCurrentMeasurements/README.md). Final source hashes are Application `d4baef5c…`, construction token `9ac83a05…`, runtime helper `28d0b88f…`, probe `d2cde1b0…` and unchanged constructor-observation fixture `37703ff8…`; complete identities are retained in the matrices. The historical runs used their recorded README and source hashes; the current guide has since been updated for the benchmark's relocation. This documentation update does not alter the historical measured definition or raw results.

After relocation on 2026-11-18, the benchmark built and ran on Fedora 45 with .NET 10. Its fresh receipt recorded stable selected source fingerprints and 1,000,000 matching retained `Application.Current` references. This single run verifies the relocated workflow, not a performance comparison, Windows execution or WPF parity.

The managed injected host uses real unmanaged allocations with genuine Application, Window and Dispatcher lifetime code. It does not exercise a physical desktop/GPU. This section starts no native window in the benchmark and supplies no Windows/macOS execution, native-memory measurements, MSRV proof or full WPF Application parity. Generated SDK/provider ownership and pre-base shown-host integration require their separate upcoming feature checks. Simultaneous initial constructors, direct foreign token access and resource notification failure after publication are not newly covered here. Current is deliberately available before derived members finish initialization; callers must respect that construction boundary.
