# Forward MediaClock validation — Linux 2026-10-14

The final immutable-source matrix completed with exit zero: **22 fresh strict Release builds, 18 test runs and 4,736 passed tests**, with zero warnings/errors/failures/skips. [The full matrix](matrix/matrix.json) preserves each actual command, source snapshot, exit/count/footer and before/after runtime-bundle hashes. All 80 original stdout/stderr logs are included under matrix; no earlier execution was reused. Source and runtime inputs remained unchanged throughout.

| Runtime | Presentation | Media | Wpf.Skia | Viewport | SDK |
| --- | ---: | ---: | ---: | ---: | ---: |
| .NET 8 | [841](matrix/test-net8.0-presentation.stdout.log) | [62](matrix/test-net8.0-media.stdout.log) | [148](matrix/test-net8.0-skia.stdout.log) | [20](matrix/test-net8.0-viewport.stdout.log) | Not targeted |
| .NET 9 | [841](matrix/test-net9.0-presentation.stdout.log) | [62](matrix/test-net9.0-media.stdout.log) | [148](matrix/test-net9.0-skia.stdout.log) | [20](matrix/test-net9.0-viewport.stdout.log) | Not targeted |
| .NET 10 | [841](matrix/test-net10.0-presentation.stdout.log) | [62](matrix/test-net10.0-media.stdout.log) | [148](matrix/test-net10.0-skia.stdout.log) | [20](matrix/test-net10.0-viewport.stdout.log) | [226](matrix/test-net10.0-sdk.stdout.log) |
| .NET 11 | [841](matrix/test-net11.0-presentation.stdout.log) | [62](matrix/test-net11.0-media.stdout.log) | [148](matrix/test-net11.0-skia.stdout.log) | [20](matrix/test-net11.0-viewport.stdout.log) | [226](matrix/test-net11.0-sdk.stdout.log) |

Platform.Rust also built strictly on all four frameworks. SDK builds/tests ran last. Builds retained repository analyzers and warnings-as-errors, single-framework TargetFramework/TargetFrameworks selection, --no-restore, maxcpucount:1, disabled shared compilation/node reuse and normal verbosity. Tests executed their actual built DLL with no additional parallel flags; fixture ordering policies remained intact. The matrix is correctness evidence, not a performance measurement or Windows/macOS run.

[The receipt](receipt.json) records source/binary/input/output guards and separates these results from earlier failures. The [feature guide](../../media-clock-binding.md), [native C# tool](../../../tools/MediaClockNativeProbe/README.md) and [raster C# tool](../../../tools/MediaClockRasterProbe/README.md) explain supported behavior and portable commands.

## Earlier failures and fixture repair

| Phase | Actual outcome | Preserved evidence |
| --- | --- | --- |
| Former non-null-clock rejection | .NET 10: 57 total, 40 succeeded, 17 failed, zero skips; exit 2 | [Old baseline](history/tests-unsupported-baseline-net10.log) |
| First binding with review regressions | .NET 10: 61 total, 59 succeeded, two failed, zero skips; exit 2 | [First candidate](history/tests-original-candidate-net10.log) |
| Callback/first-activation repair | Strict .NET 10, then 61/61 passed; historical fixture | [Strict build](history/build-final-candidate-strict-round2-net10.log), [test](history/tests-final-candidate-net10.log) |
| First full matrix | .NET 8 Presentation 841 passed; Media build stopped on redundant-as fixture lint | [Failed build](history/matrix1-net8-media-build.log) |
| Second matrix | Strict .NET 8; Media 61 total/60 succeeded/one repeat-boundary failure/zero skips | [Failed test](history/matrix2-net8-media-test.log), [strict build](history/matrix2-net8-media-build.log) |
| Unchanged-binary retry | 61/61 passed; does not erase the preceding failure | [Retry](history/tests-net8-repeat-boundary-investigation-1.log) |
| Deterministic former fixture admission order | Strict .NET 8; 62 total/61 succeeded/one admission failure/zero skips; exit 2 | [Old-order test](history/old-admission-order-net8-test.log), [strict build](history/old-admission-order-net8-build.log) |
| Corrected admission and current fixture | Fresh final matrix, 62/62 per framework | [Full final matrix](matrix/matrix.json) |

The two production regressions concerned Play persisting after a throwing duration callback committed fill and an unnecessary unsupported seek at delayed first activation whose acknowledged position already matched. Repairs retain the first original callback error and exclude stale alignment after reentrant replacement while preserving required explicit/repeat/different-position seeks.

The later repeat failure arose in the independent fixture producer: committed queue count could appear before Last selected the new session, allowing a waiter to see the previous session's delivered commands. The fixture now publishes its real selected request/session before final enqueue. A bounded producer barrier independently proves that order; original repeat assertions remain unchanged. This fixture change is not a claimed production repeat-algorithm repair. Full phase snapshots and exact old/runtime hashes remain separate in the receipt.

The temporary C# matrix harness itself had two compilation failures before any matrix step: an in-repository launch inherited unrelated repository lint, then an exact standalone copy encountered six NativeAOT diagnostics at three generic JsonArray.Add sites. [Original source](harness/original-matrix-runner.cs.txt), [executed source](harness/executed-matrix-runner.cs.txt), [the three-call repair](harness/aot-repair.patch) and both [first](harness/matrix-launch.log)/[second](harness/matrix-standalone-launch.log) logs are preserved. The repair uses JsonNode/primitive JsonValue overloads, retaining warnings-as-errors, NativeAOT analyzers and every gate check. Harness compilation is distinct from repository-analyzed production/test builds.

## Real native and raster evidence

The [native run](native/receipt.json) passed strict .NET 10 compilation and actual video-only FFmpeg controls using the genuine registered adapter, owner dispatcher and drawing leases. It checks accepted duration, URI snapshot, foreign-owner rejection, paused seek/PTS, resume/rate requests with actual native progress, pause stability, repeat rewind, fill endpoint, stopped masking, explicit Close and owner shutdown. Held native bytes remain valid through Close/shutdown/provider retirement. Actual managed native-client actor counts and independently observed Linux decoder-worker counts are both 0 → 1 → 0. Its [build](native/build.log), [stdout](native/run.stdout.log), [stderr](native/run.stderr.log) and [exit](native/run.exit.txt) are frozen.

The [raster run](raster/report.json) passed strict .NET 10 compilation and checked all 4096 decoded RGBA bytes and all 1024 CPU-Skia composited pixels in each 64×16 image. All four visible phases match independent alpha stripes exactly; stopped and closed draw only white. The lease descriptor/full SHA/CRC survives close and completed provider disposal; actual managed actor count is zero. This raster assertion alone does not claim synchronous native decoder retirement. Its [build](raster/build.log), [stdout](raster/run1.stdout.log), [stderr](raster/run1.stderr.log) and [exit](raster/run1.exit.txt) are frozen.

| Actual phase | PNG |
| --- | --- |
| Initial paused | [initial-paused.png](raster/initial-paused.png) |
| Active | [active.png](raster/active.png) |
| Paused | [paused.png](raster/paused.png) |
| HoldEnd filling | [fill.png](raster/fill.png) |
| Stopped, frame masked | [stopped.png](raster/stopped.png) |
| Explicitly closed | [closed.png](raster/closed.png) |

Both probes use PresentationCore SHA168b26fe46f8ce0f1db9abac29bcbb180b0968d1fde8be1273112692e86d83b2 and provider SHAc68909039fe689dfb6ad1da2293d285ce6ac1fddcdc409a54da8621542c85595. Native SHAef1d3f80049c312448f3dab620da12f3dcffb338c4ea91e8affe74187bde1007 belongs to the earlier production build using **ffmpeg-sys-next crate 7.1.0**. Current manifests declare crate7.1.3 and require separate native build/runtime validation. Loaded FFmpeg shared-library releases are separate deployment inputs; crate version is not their release version. No native/managed DLL, fixture or runtime payload is published here; only six actual PNGs are binary publication files.

## Public declarations and remaining limits

The [compact findings](audit/findings.json), [guarded inputs](audit/audit-inputs.json), [review](audit/audit-inputs.json.review.json), [execution](audit/execution.json), [capture](audit/capture.log) and [audit log](audit/audit.log) preserve the current public/protected signature audit. Exact full original report/inventory hashes are recorded; unchanged historic public reports remain published separately. No WPF execution assembly or target member was invoked.

MediaPlayer has no missing declared reference signatures and three additional protected hooks; MediaTimeline/MediaClock have no declared differences. MediaElement still lacks OnCreateAutomationPeer and four inherited framework interfaces. Ancestry/type-shape matches do not create automation/interfaces or establish behavior parity. Inventory remains 48 Partial/137 Missing/0 Complete across 185 types and is not rewritten by this publication.

GetCanSlip remains false; time is logical leaf time, separate from provider acknowledgement and physical audio. Audio-slip synchronization, audible devices/waveforms, reverse/AutoReverse transport, synchronized clock trees and Storyboard media remain unsupported. Visible desktop presentation, hardware, Windows/macOS/mobile execution, automatic SDK provider/RID distribution and full WPF/benchmark parity remain unverified. Public reference metadata/XML/API docs and independently authored code were used without Microsoft implementation bodies or guide code. Frozen absolute paths describe the recorded environment; source publication paths and tool commands are portable repository-relative paths.
