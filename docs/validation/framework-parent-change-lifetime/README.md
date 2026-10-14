# Parent-change lifetime validation

The repaired FrameworkElement passed **3,536 Presentation tests**: 884/884 on each of Linux .NET 8, 9, 10 and 11, with four strict builds and zero warnings, errors, failures or skips. The [compact final matrix](matrix/compact-matrix.json), [deduplicated guard ledger](matrix/guard-ledger.json) and full test logs preserve the actual commands, counts and identities. The original full matrix remains local and is identified by its exact hash; repeated guards were compacted only after verification. The [feature guide](../../framework-parent-change-lifetime.md) explains the partial callback-error policy.

The final FrameworkElement source is `4283fb8177a5bb00f9ec3d5000bd1ccd669b5e1ddcef2f98c9aa461fa713e3d8`. The cases exercise actual Window.Show, collection membership, DataContextChanged, public IsLoaded and owner-dispatcher work. The foreign-wrapper case checks rejection before an unload can be queued, then completes the real base hook on its owner. The managed fixtures use a retained deterministic IWindowHost boundary; native execution is recorded separately below.

The [native sample](../../../samples/FrameworkParentChangeVisualSample/README.md) passed on a Linux X11 display provided by Xvfb. Its strict .NET 10 build had zero warnings/errors. The actual [window capture](native/window.png) shows 12 readable retained rows; the [desktop capture](native/desktop.png), [ready observations](native/ready.json) and [final report](native/report.json) preserve the real presentation. Detach/reentry event and state observations were captured before cleanup; the final report records genuine Close, dispatcher unload and host retirement. The sample's own screenshot-verification flag remains false: external capture and visual inspection were separate steps. This is Linux display evidence, not Windows/macOS desktop validation.

Hash review matched 16 source inputs, eight loaded managed modules (including their PE MVIDs), and 30 **deployed** native files. Deployed cross-architecture assets are distinct from loaded modules. The existing `librpf_window.so` (`6bf1ad9f...`) and `librpf_native.so` (`e1f5d7bb...`) were reused unchanged; this feature did not perform a new Rust compilation. PresentedFrames counts presentation calls and is not an FPS measurement. Source fingerprints and output identities remain separate evidence of the recorded build/run.

Three fresh .NET 10 processes used the unchanged measurement definition `f79291c20ccb1a1e42f364c3d68b41f7dc9ee790d0518a68788d181a67bc8bb1`. Every interval repeated the previous final initialization allocation result exactly:

| Interval | Allocated bytes in each run |
| --- | ---: |
| Construct 4,096 Visuals | 3,899,392 |
| Construct 4,096 ContentControls | 10,452,992 |
| Add 4,096 children to preaccessed collections | 5,931,232 |
| Construct 4,096 cold Panels | 10,256,384 |
| First Children access on those Panels | 262,144 |
| Remove those 4,096 children | 248 |
| Clear 512 collections of eight siblings | 188,416 |
| Repeat 100,000 cached layout calls | 0 |

The eight intervals sum to 30,990,808 allocated bytes per run. Each process observed 4,096 inserted children with IsInitialized=true, coherent membership/first Children access, and one actual MeasureOverride call across the cached loop. These are initialized-state observations, not Initialized event counts. Cached-layout samples were 7.083183, 15.127445 and 7.119896 ms; the previous final batch recorded 7.877584, 6.948623 and 7.331409 ms. These small separate batches describe timing variability and establish no speed ranking or causal effect. See the three original [allocation reports](allocation/), [runtime composition receipt](allocation/composition-receipt.json) and [exact freeze helper](allocation/FreezeMeasurementRuntime.cs). The reused helper/receipt retain their earlier initialization scope wording; their later timestamp and exact repaired source identity distinguish this lifetime phase. No raw receipt was rewritten or new native build inferred from that wording.

The allocation intervals measure managed current-thread allocation with retained objects. They do not measure GC pause time, total native memory, shallow object size or WPF performance. This evidence covers the recorded Linux environment and partial cleanroom behavior. Historical media, SDK, initialization and native records retain their original scope; they are not fresh retests of this repair.

The retained [preliminary results](preliminary-results.json) and logs show the concrete regressions. With old FrameworkElement `bd4e096b...`, the 883-case run had two failures: direct detach delivered zero Unloaded events instead of one, and reentry delivered one instead of zero. The initial repaired 883-case subset passed. Intermediate `d23ba90d...`, before the owner-entry check, had one failure in 884 cases: the rejected foreign call nevertheless queued one unload. The final four-framework matrix uses `4283fb...` and all three regressions pass.

Failed setup attempts remain [history](history/): initial runner compilation under repository analyzers failed before any suite child executed; the identical standalone runner then stopped on a genuine NETSDK1005 missing-assets error before testing. Default multi-target restore preceded the successful final matrix. The earlier missing explicit measurement source-root property and fixture-helper placement failure are retained too. These failures were not reclassified as passes or repaired by weakening product/test checks. Original complete build logs remain identified by hash and length alongside bounded published footers.

Four separately built fresh-process probes also passed on Linux .NET 8–11, preserving the first context exception when mandatory branch unloading throws a distinct exception and still notifying the leaf. The [probe receipt](first-error/receipt.json) and [runnable example](../../../samples/FrameworkParentChangeFirstErrorProbe/README.md) retain the thirteen actual requirements; these runs do not increase the 884-case suite count. Initial probe analyzer and restore failures remain in first-error/history.

The sample README was updated after the native run. Its exact recorded input is preserved as [observed README bytes](native/source/README.observed.md.txt); the raw native receipt remains unchanged.

After the four-runtime matrix completed, main merged the analyzer-family update from 5.1.3 to 5.1.4. A separate .NET 10 [recheck receipt](latest-analyzers/receipt.json) records another strict 884-case pass, a successful competing-error probe, and a zero-warning/error build of the visual sample using its existing consumer build properties. Production/tests retain their full analyzers. The explicit RoslynAnalyserVersion override resolves all three updated analyzer packages despite the original isolated gate's archived package declaration. Earlier matrix, allocation and native evidence retain their original configuration and byte identities; those runs are not relabeled as 5.1.4 executions. The initially misplaced sample copy's failed production-analyzer attempt is also preserved.
