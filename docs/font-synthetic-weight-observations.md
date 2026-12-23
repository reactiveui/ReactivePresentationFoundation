# Native WPF synthetic weight threshold observations

Windows x64, WindowsDesktop net11.0, 2026-12-23. These are native observations only; no RPF behavior or parity claim changes.

A scratch oracle used the existing ControlledTrueTypeFont.CreateSystemFace fixture and Fonts.GetFontFamilies followed by FontFamily.GetTypefaces. Each family contained one physical face. Upright faces had legacy face name Regular; italic faces had legacy face name Italic. Family names deliberately avoided style words.

Synthetic bold weight 700 was emitted for physical weights 350 and 550, but not 349 or 551. Additional observations at 300, 324, 325, 326, 574, 575, 576 and 599 emitted no synthetic bold. Thus the observed inclusive interval is 350 through 550; interior weights 399, 400, 450, 500 and 549 were also observed in the initial exploratory run, whose family names inadvertently contained the word Italic and therefore are not used as upright-style evidence.

For a qualifying upright single face, enumeration was physical Normal, synthetic Oblique at the same weight, synthetic Normal at weight 700, synthetic Oblique at weight 700. A qualifying italic single face emitted physical Italic then weight 700 Italic. Outside the interval an upright face emitted physical Normal then same-weight Oblique; an italic face emitted only physical Italic.

Raw scratch source and logs: %TEMP%/rpf-face170-threshold/Program.cs and result2.log. The first exploratory log result.log should not be used for style inference because both family names contained the token Italic.

Existing validation catalog ExplicitFontCollectionOrderWpf11 was read first; it covers enumeration order, but does not establish weight thresholds. No production changes, tests, benchmarks or allocation claims accompany this observation.

## Multi-face and verification evidence

The additional native multi-face observations are in `%TEMP%/rpf-face170-threshold/multi.log`. Physical Regular 400, Italic 400 and Bold 700 enumerate those three faces first, then 400 Oblique, 700 Oblique, 700 Italic. Italic does not suppress Oblique. Physical 350 and 550 normals preserve duplicate synthesized 700 normals and 700 obliques. Physical 600 normal suppresses bold synthesis of a 400 normal; 600 italic does not suppress synthesis of a 400 normal.

Windows x64 net11.0 and Fedora 45 x64 net11.0: 166 tests passed, zero failed or skipped for the Font*, SystemFont* and Typeface* fixtures. MTP inspection of the Windows Cobertura report found 100% line and branch coverage for CanSimulateBold and both CreateTypefaces overloads. Linux execution used the Windows-built managed test output. macOS was not verified.

Paired Release BenchmarkDotNet 0.15.8 measurements on Windows 11 x64, Intel Core Ultra 9 185H, workstation GC, in-process emit, 6 warmups and 18 requested iterations, real Fonts.GetTypefaces directory entry point over the five-file controlled fixture. Baseline is the parent-provided ff370bcb package; changed replaces PresentationCore.dll with this worktree build. Same benchmark assembly in both packages. Profiler off during all timing.

| Runtime | Baseline mean ± 99.9% CI half-width | Changed mean ± 99.9% CI half-width |
| --- | --- | --- |
| net10.0 | 147.0 ± 1.08 us | 149.2 ± 3.63 us |
| net11.0 | 153.6 ± 6.88 us | 152.6 ± 7.42 us |

Both runtime intervals overlap: timing is inconclusive. Raw logs and CSV reports are outside the repository at `%TEMP%/rpf-face170-perf`. The initial batch had no allocation or CPU traces. The follow-up audit below supplies scoped traces; no zero-allocation or performance improvement claim is made. This feature enumerates more objects to satisfy native behavior.

## Follow-up allocation and CPU audit

Windows x64, 2026-12-23, unchanged saved baseline and changed packages on both runtimes. EventPipe GcVerbose and dotnet-sampled-thread-time were collected separately from timing, using the same five-font directory and actual ExplicitFontCatalogBenchmarks.EnumerateTypefaces benchmark, one warmup and three measured iterations. Traces include BDN calibration and harness activity; the reader filters stacks containing Fonts.GetTypefaces, excluding unrelated setup/harness allocations. Sampling totals are not per-operation sizes, and independent adaptive BDN runs execute different operation counts, so totals cannot establish allocation regressions.

| Runtime/package | CPU inclusive samples at Fonts.GetTypefaces | CPU self samples | Scoped sampled allocation bytes | Typeface sampled bytes | Typeface[] sampled bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| net10 baseline | 1520 | 0 | 275637120 | 9374400 | 8737872 |
| net10 changed | 1439 | 1 | 314740064 | 31659088 | 23024296 |
| net11 baseline | 1393 | 1 | 129415112 | 4791864 | 5007040 |
| net11 changed | 1368 | 0 | 295143416 | 31011208 | 24719448 |

CPU self time at this entry point is negligible (0–1 sampled milliseconds at the default approximately 1 ms sampling interval); inclusive samples include filesystem parsing and collection construction. These entry-point counts do not identify a particular internal CPU bottleneck. Largest sampled allocation categories are strings, character arrays, URIs and font objects. Call chain for returned typeface objects and arrays is Fonts.GetTypefaces -> SystemFontCatalog collection creation -> CreateTypefaces. Required physical/synthetic Typeface instances escape to the caller and preserve WPF enumeration order and duplicate semantics. Pooling returned arrays or sharing mutable result collections would require an ownership contract absent from this public API.

An avoidable intermediate remains: physical CreateTypefaces builds a pre-sized List<Typeface> and then ToArray. An exact-count allocation could remove the list/backing-array copy but was not implemented or measured in this evidence-only audit. No allocation-completeness claim is made. Changed net11 traces sampled 4261696 bytes of List<Typeface>; the Typeface[] category includes both intermediate and returned arrays. Further optimization needs separate correctness, allocation and paired timing verification.

Raw .nettrace files, derived .etlx files, trace-summary.txt, analysis source and profiling BDN logs remain outside the repository under %TEMP%/rpf-face170-perf and %TEMP%/rpf-face170-reader. Existing native physical/synthetic threshold and multi-face observations above establish only their stated fixture coverage; they do not prove every installed-font configuration or macOS behavior.

After profiling finished, all four saved packages were rerun with profilers off, six warmups and eighteen iterations, same runtime/workload/GC settings. net10 baseline 250.8 ± 72.53 us, changed 356.9 ± 64.64 us; net11 baseline 296.7 ± 50.35 us, changed 317.8 ± 31.36 us (99.9% confidence half-widths). Both paired intervals overlap. Large run-to-run variation limits interpretation: no win or regression is established. Final logs and reports are final-{baseline10,changed10,baseline11,changed11} under the same scratch root. This follow-up modifies documentation only; executable code and the previously reported 166-pass Windows/Fedora verification are unchanged; macOS remains unverified.

## Exact-count allocation follow-up

The subsequent production change replaces the physical-family List<Typeface> and ToArray with a counted, exactly sized array. Four population passes retain physical, oblique, bold and bold-oblique order, including duplicate synthetic faces. The count uses the same native bold-eligibility predicate. It adds a counting pass (including eligibility scans) instead of pooling or caching caller-owned results. This resolves the intermediate-list issue identified above; other catalog construction allocations remain outside this change.

Release builds of both net10.0 and net11.0 passed with zero warnings/errors. Windows x64 and Fedora 45 x64 net11.0 each passed 166 filtered font/typeface tests with no failures or skips. An explicit Windows run of the four new italic weight-boundary cases passed all four. MTP coverage inspection reports CountTypefaces at 100% lines (11/11) and branches. macOS was not verified.

The optimization baseline is the saved pre-optimization changed10/changed11 package (1ed7e246), not the older ff370bcb package. Separate EventPipe CPU and GcVerbose captures use the same controlled directory and real entry point. Narrowing attribution to SystemFontCatalog.CreateTypefaces gives:

| Runtime/package | CPU inclusive/self samples | Scoped sampled bytes | Typeface bytes | Typeface[] bytes | List<Typeface> bytes |
| --- | ---: | ---: | ---: | ---: | ---: |
| net10 prior | 15/1 | 10761584 | 8417568 | 2024216 | 319800 |
| net10 exact count | 0/0 | 37404288 | 31331768 | 6072520 | none sampled |
| net11 prior | 15/2 | 11818120 | 6389456 | 4150488 | 1278176 |
| net11 exact count | 0/0 | 39116888 | 34002904 | 5113984 | none sampled |

These are independent adaptive BDN traces with different operation counts, so their aggregate bytes cannot be compared as rates. The changed call site samples only returned Typeface objects and arrays; source inspection confirms removal of the intermediate list/backing array. This is not a zero-allocation workload. The small CPU sample counts cannot quantify this method's timing or an internal bottleneck.

After all profiles completed, paired profiler-off BDN runs used six warmups and eighteen iterations. net10 prior 186.8 ± 21.46 us versus exact count 164.4 ± 15.58 us overlaps and is inconclusive. net11 prior 163.9 ± 9.93 us versus exact count 148.6 ± 2.46 us has nonoverlapping 99.9% confidence intervals in this session. Concurrent machine activity and observed variability limit generalization; no cross-runtime speedup claim is made. The change is retained for removal of the avoidable intermediate allocation and passing behavior tests, with no measured slowdown established.

Raw optimization traces and profiler-off timing logs are prefixed opt- under %TEMP%/rpf-face170-perf; opt-typeface-summary.txt records the narrowed stack attribution. Test/build/coverage evidence is exact-*.log and exact-coverage.xml in the same scratch root. The benchmark source and workload are unchanged because they already cover the actual public entry point and controlled multi-face fixture.
