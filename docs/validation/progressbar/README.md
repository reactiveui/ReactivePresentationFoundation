# ProgressBar validation record

**Guarded ProgressBar feature overlay on base commit `f56d8fde0d0da3fabbb4abe34611aa9792bc39f8`: scoped results.** The strict managed matrix completed all requested builds and tests with source closure verified: Presentation passed 954/954 on .NET 8, 9, 10 and 11; SDK passed 244/244 on .NET 10 and 11. That is 4,304 selected cases, with zero failures and skips. The separate strict Skia suite passed 149/149. These suites validate the recorded Linux source/runtime combinations; they do not establish full WPF or cross-platform parity.

The locally built feature-overlay package set `0.1.0-preview.0.131` passed all 17 scoped package contracts. This is a local validation package, not an official release payload. Its generated .NET 10 SDK consumer built and ran the ProgressFeedbackCard sample with the package's Linux native libraries. The actual generated entry point received two held XTest button clicks, each about 200 ms: feedback changed from indeterminate/value 0 to determinate/value 75, then back to indeterminate/value 75. The separate determinate bar stayed at 75. Source guards matched before and after; Loaded/Unloaded and Closed each fired once, native host close completed, observer timer stopped, dispatcher shutdown finished, and application window count returned to zero. This is Linux/Xvfb virtual input, not physical-input testing or WPF parity.

Separate direct-project native-host probes pass 14 no-input phase observations for each orientation. They load the base f56 `librpf_window.so` through an explicit `LD_LIBRARY_PATH`, rather than the SDK package copy, and record owner-thread progress callbacks, load/unload and host close. Source and runtime snapshots match before and after. These probes deliver zero native button clicks; the initial attempt without the library path is preserved as a loader-configuration negative only, not a product failure.

Three controlled phase-ready images, each 560×340 at scale 1, pass the six continuous/determinate bar checks using actual packaged Skia. The continuous foreground measures 59.50893 px against 59.5 px expected; determinate bars measure 178.5 px against 178.5 px expected. Pixel tolerances are three RGB levels and two device pixels of width. This does not establish WPF pixel parity, FPS, animation speed or a fixed continuous-segment position. Older rapid-transition captures remain uncertified and are not visual passes.

The fresh source-derived metadata audit is guarded before and after with identical hashes. It reports 185 public `FrameworkElement`-derived types: 51 Partial, 134 Missing and zero Implemented. The ProgressBar row is Partial with five missing names: `OnApplyTemplate`, `OnCreateAutomationPeer`, `OnMaximumChanged`, `OnMinimumChanged` and `OnValueChanged`. These are audit counts, not the committed compatibility JSON totals, which remain 48 Partial and 137 Missing; a separate staged inventory correction changes only the ProgressBar row. Member-name gaps are lower bounds, not signature or behavior proofs.

Three alternating fresh-process pairs each retain 100,000 actual controls. With matched version 131 dependencies, baseline allocations are 2,512.00128–2,512.0632 bytes/control and current allocations are 2,528.00128–2,528.0632 bytes/control, about 16 bytes/control higher on Linux x64/.NET 10. Elapsed-time observations do not support a general speed ranking. No forced GC is used; each run records Gen0=1 and Gen1/Gen2=0. The separate no-input native profile is not used to claim whole-window allocation, idle-work or FPS gains.

The aggregate Rust `rpf-window` run passes 7/8 tests. Its single failure is second-owner creation returning 0 after an event loop was created on a separate Rust test thread. A separately run popup-focus/placement test also fails: it expected outside motion `(330.0, 10.0)` and observed retained inside motion `(10.0, 10.0)`. The activated-popup key/text/modifier test passes separately. These native-window outcomes are distinct from the ProgressBar-specific generated-sample interaction and do not establish broad native compatibility.

Current-source hashes and receipt digests are listed in the [raw evidence map](raw-mapping.json). Producer artifacts are identified by path and SHA-256; historical pre-rebase copies remain separately labeled and preserved.

## Historical evidence: pre-rebase source at 1e8

All results in the following sections belong to the earlier source gate `a752d2f8c53631dd37bbbbd78ac15024931da18407aed2804c7f41521d614156` and fixture `7d3287a166b7420546a27484857ee8c0de1afee0baa8be78e959fa50db803a7c`. They remain historical evidence only and are not included in the current f56 counts. The original matrix receipt remains marked Running/incomplete; its separate resume is recorded independently. The raw SHA map preserves original producer paths and hashes.

## Pre-rebase focused and managed results

The earlier selected source passed 24/24 focused ProgressBar cases on Linux .NET 10: the prior 15 cases, seven public lifecycle-handler regressions and two legitimate derived-getter unload regressions. These do not validate `f56d8fde`.

The original pre-rebase final matrix was interrupted after .NET 8, .NET 9 and .NET 10 Presentation runs passed 908/908 each; its receipt remains Running/incomplete. A separate resume with matching source maps excluding configuration JSON passed .NET 11 Presentation 908/908 and SDK .NET 10/.NET 11 233/233 each. Combined historical evidence is 3,632 Presentation and 466 SDK cases, 4,098 total. A separate strict .NET 10 Skia build reported zero warnings/errors in 47.13 seconds and its built test DLL passed 148/148 in 1.940 seconds with zero skips. Thus 4,246 selected cases passed on that previous source. Do not relabel the original interrupted matrix receipt as complete.

Earlier pre-hook evidence was 899 Presentation cases across .NET 8–11 and 233 SDK cases across .NET 10–11; it belongs to an earlier source still.

## Preserved negative controls

The intermediate hook source was a negative comparison: 22/24 passed and two getter cases failed. The older lazy implementation passed 15/22 and failed seven. Those results explain the historical selection; they are not current-source outcomes. The prior XAML compiler also emitted RPF1001 for indeterminate progress animation. That failure is preserved alongside the successful pre-rebase compiler execution.

## Pre-rebase generated SDK sample and native input

The actual packaged `0.1.0-preview.0.128` SDK compiled the reusable [ProgressFeedbackCard sample](../../../samples/ProgressFeedbackCard/README.md), generated the UserControl and application C# files and ran its generated entry point. Four compiler cases covered Boolean literals, binding replacement, style/template values and TemplateBinding Boolean behavior. These results are pre-rebase only.

The controlled pre-rebase report status was `ActualPackagedGeneratedSampleAndNativeInputPassed`. Two XTest gestures held approximately 200 ms each and delivered actual button callbacks on owner thread 1. They changed feedback from `IsIndeterminate=true, Value=0` to `false, Value=75`, then back to `true, Value=75`; the separate determinate track remained at 75. Generated startup, window close, view unload, native host close, zero application windows, dispatcher finish and stopped observer timer were recorded. Eighty-two source/runtime guards matched before and after that run. XTest was Linux/Xvfb virtual input, not physical input or WPF parity.

The pre-rebase controlled three-phase captures were each paired with their phase-ready observations and all six track checks passed. Pixel validation against actual packaged Skia 4.153 checked three 560×340 images at scale 1. The continuous foreground measured 59.50893 px against 59.5 px expected; each determinate track measured 178.5 px against 178.5 px expected. RGB tolerance was three levels, width tolerance two device pixels and foreground outside both actual tracks was zero. This does not establish WPF pixel parity, FPS, animation speed or a fixed continuous-segment position. The separate older rapid-transition captures are phase-uncertified; in particular an old vertical before-image was black. It is not a visual pass.

The first pixel-validator project build failed with MSB4092; the preserved project repair then built with zero warnings/errors in 10.62 seconds. The first generated SDK consumer build failed after 8.61 seconds with a no-space error and remains preserved. A resumed Linux consumer build passed with zero warnings/errors in 5.87 seconds, and the strict observer build passed in 2.63 seconds. The consumer used the actual Linux `.so`; none of these pre-rebase results are current-source validation.

## Pre-rebase metadata and compatibility inventory

The prior final metadata audit exited zero and its before/after input hashes were byte-identical. It removed the newly implemented names `IsIndeterminateProperty`, `get_IsIndeterminate` and `set_IsIndeterminate` from the ProgressBar row. The row remained Partial with five missing names: `OnApplyTemplate`, `OnCreateAutomationPeer`, `OnMaximumChanged`, `OnMinimumChanged` and `OnValueChanged`. Aggregate counts remained 185 types: 48 Partial, 137 Missing and zero Implemented. This inventory’s guard remains unchanged, but the audit does not validate current binaries.

## Pre-rebase package and performance observations

The earlier package execution was interrupted with two steps outstanding; a separate resume completed RPF.Viewport.Rust and RPF.Sdk. Inspection of actual local version `0.1.0-preview.0.128` passed 17 scoped package contracts and recorded 182 ZIP-entry hashes with unchanged package source. This was a scoped local inspection, not publication, signing, full multi-framework or six-RID distribution certification.

Three alternating fresh-process pairs each retained 100,000 actual controls. Historical old allocation observations were 2,512.00128, 2,512.00128 and 2,512.0632 bytes/control; final pre-rebase observations were 2,528.00128, 2,528.0632 and 2,528.0632. The pre-rebase candidate used about 16 extra bytes/control versus old and about 960 fewer than the initial 3,488-byte candidate. It recorded one Gen0 and zero Gen1/Gen2 collections without forced GC. Timing observations are preserved but show no general speed ranking or WPF/FPS result.

Separate native no-input profiles recorded 14 phase assertions each. Baseline hidden-route invalidations were 4 per run, final pre-rebase runs 0; render counts were 0 in both. Host pump counts were 24/23/25 baseline and 27/25/24 final. Pump count affects whole-host allocation, so these measurements establish no whole-window allocation, idle-work or FPS win.

