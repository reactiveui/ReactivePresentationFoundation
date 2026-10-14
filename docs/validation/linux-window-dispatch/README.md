# Linux native-window dispatch validation

This record covers a four-file Linux Rust dispatch overlay rooted at base commit `f56d8fde0d0da3fabbb4abe34611aa9792bc39f8`. It is a Linux native change; its results do not imply that the base commit already contained this worker implementation. The current main README guard is recorded in the proposal manifest.

## Source and test evidence

The independently reviewed overlay changes only these Rust files:

| File | Base state | Candidate SHA-256 |
| --- | --- | --- |
| `native/rpf-window/src/events.rs` | `9fab75d1350a1c057a7b5e5fb43721be165a547169f0cf96f9e268dee442ddc4` | `50e083aadd11efa6eece61c52f6104119270706410ca02b8d140eb5ed282be02` |
| `native/rpf-window/src/lib.rs` | `23c2d076f8c16f961fb153ce4599123b9b89b4f91289272d051c8dcc63171a89` | `89a1c8694f8e168d74bbd3cc519e15ce47ad5eb7a4066fe4bc74882e36367470` |
| `native/rpf-window/src/unix_window.rs` | `a11361b10836393fe20d9ecbda5ddcccde2e947be93f4532b7f42a9f35f3b997` | `314deaae9bf0e99c9703dbd1d03e0fdb40f26df2b81d081acbfc3349d30a0a3f` |
| `native/rpf-window/src/unix_window_linux.rs` | absent | `b7c5744ab64a56cf530edfad76f53fc7922c8c8c1d61eb05d00d648d957d3b534` |

The independent source review reports `ScopedSourceReviewPassedNoActionableDefects`, verifies the remaining 11 `rpf-window` files are unchanged, and confirms public C ABI signatures are unchanged. It reviews source only; execution evidence is separate.

The root's independent Linux/X11 Rust suite passes **13 functional tests**, fails none and ignores one explicitly marked local benchmark. Its [stdout receipt](raw/root-independent-rust-tests.stdout.log) has exit code 0. The candidate production library is `42ed8035f1ca1f010214070de0da3dfd33dc9f7d0620fa76a28efc6d910d5713`; test support is `ab65b28593edaa7a9ca8d3f39e71988abb1331b51ec42d8a0b7819348a58319e`.

The candidate's locked offline Release Clippy run passes with `-D warnings`. Its production smoke test passes three create/poll/present/ABI-check/geometry/close/invalidation/reopen cycles. Six rapid X11 captures record real mouse down/up and key down/text/up ordering. The suite also preserves checks for sequential and concurrent owner threads, foreign-handle rejection, event overflow/recovery, dropped replies and close cleanup. The test summary is 13 functional passed, zero failed, one ignored; do not count the ignored timing case as a functional test.

## Baseline failures kept distinct

The original f56 native library (`3b0d1c62ca426d65041f287c14af955e26518440f4b2dcaaaa7e5ac0f2085dab`) has two separate recorded failures. In the aggregate opt-in X11 run, 7 tests passed and the second popup test could not create its owner (`0`) on a separate Rust test thread after another test had created the process event loop. A separately run popup focus/placement case expected outside motion `(330.0, 10.0)` but observed retained inside motion `(10.0, 10.0)`. The activated-popup key/text/modifier test passed separately. The candidate's independent suite now passes the aggregate tests and the original popup assertions; these results do not erase the base-library failures.

## Performance and memory observations

Three fresh, quiescent copy/swap pairs compare only the worker's buffer-copy candidate with the swap candidate at 1920×1080. Presentation means were:

| Pair | Copy candidate | Swap candidate |
| --- | ---: | ---: |
| 1 | 2.813 ms | 2.222 ms |
| 2 | 2.911 ms | 2.176 ms |
| 3 | 3.118 ms | 2.615 ms |

The median of the three trial means falls from 2.911 ms to 2.222 ms (23.7%) in this comparison; the paired reductions are 21.0%, 25.2% and 16.1%. This isolates removal of a full-frame copy from the immediately preceding candidate; it is not a comparison against WPF or a general backend speed result. Against the original f56 thread-affine backend, the worker path measures about 2.22 ms rather than 1.42 ms for presentation, and polling about 122 μs rather than 32.7 μs. These observations show the serialization and ownership checks have a cost compared with the original backend.

Both the intermediate copy-worker candidate and final swap candidate circulate two retained 1080p RGBA buffers, or 16,588,800 native pixel bytes. The original f56 thread-affine backend has one 8,294,400-byte native buffer. The final swap does not increase retained native frame storage compared with the copy-worker candidate, though it retains twice the native pixel bytes of the original backend. Managed arrays, softbuffer storage, command channels and other allocations are excluded. The warmed probe keeps both returned scratch addresses and capacities stable over 16 actual presentations, including an ordinary error; this is not a zero-allocation claim.

## Scope still under validation

Executed runtime evidence is Linux/X11 only. The Windows and macOS conditional source paths remain unchanged but have not been run. Wayland compositor behavior is unverified. There is no WPF parity, physical-input, other-OS runtime, hardware performance, FPS or general allocation claim.

The current-main strict .NET 10 managed build completed with zero warnings and zero errors. Its test run passed 143 tests and skipped two Win32-only tests (145 total). `SinglePumpPreservesQuickClickAndTextOrder` passed under DISPLAY 103 with isolated X11 capture enabled. Before/after source-closure and runtime hashes matched, and the built production library's 22 exported names and types matched the original f56 library. See the [build](raw/current-main-managed-net10-build.stdout.log), [tests](raw/current-main-managed-net10-tests.stdout.log), [source/runtime hash receipts](raw/current-main-managed-source.before.sha256), and [original exports](raw/production-exports.original.txt) / [optimized exports](raw/production-exports.optimized.txt).

The current-main local package contract run completed all 18 steps successfully: compiler publish plus 17 package contracts at version `0.1.0-preview.0.132`. It verified the actual package inventory and archive hashes, unchanged package-source closure, and the Linux x64 native manifest. Optional media and viewport engines were absent and WebBrowser was disabled. The [receipt](raw/current-main-package-contract-receipt.json), [package-run summary](raw/current-main-package-root-validation.stdout.log), [actual version](raw/current-main-actual-package-version.json), [canonical source fingerprint](raw/current-main-canonical-source-fingerprint.txt), [native asset hashes](raw/current-main-native-assets.sha256), and [Linux x64 native manifest](raw/current-main-linux-x64-native-manifest.json) preserve the scope. The package-contract result alone does not establish SDK consumer restore/build behavior, publication/signing, all six RIDs or a full multi-framework distribution; the separate SDK consumer result follows.

The strict .NET 10 SDK consumer build passed with zero warnings or errors. It used the actual local packages and package-produced Linux native library, with no native library override. The generated application passed its packaged sample and native-input checks: two X11 button clicks each caused one routed action; all three phases completed; Loaded, Unloaded and Closed each occurred once on owner thread 1; the native host closed, dispatcher shutdown finished, the observer stopped and no application windows remained. The application sources and dependencies were guarded across the run (278 files). The final [SDK receipt](raw/sdk-consumer-final-receipt.json) and [source-copy map](raw/sdk-consumer-fixture-source-copy-map.json) preserve execution details; 17 copied C#, XAML, project and build-property files are byte-equal to their execution inputs. This run does not establish constructor-time `Application.Current` parity.

The controlled pixel check passed all six tracks across the three phase captures. Continuous foreground width was 59.5089 pixels against 59.5 expected; determinate width was 178.5 pixels. Color tolerance was 3 channel levels, width tolerance 2 device pixels, with zero foreground pixels outside the track. The separate validator checked 287 source/input files before and after. The root independently inspected all three original captures and reran the validator successfully against the same guarded input. The [initial continuous](raw/sdk-consumer-phase-initial-continuous.png), [determinate](raw/sdk-consumer-phase-determinate.png), and [resumed continuous](raw/sdk-consumer-phase-resumed-continuous.png) PNGs, [native phase report](raw/sdk-consumer-native-input-report.json), [pixel report](raw/sdk-consumer-pixel-report.json), [validator input](raw/sdk-consumer-pixel-input.json), [root rerun report](raw/root-independent-sdk-pixel-report.json), and [final independent review](raw/root-final-independent-review.json) preserve the evidence.

These checks establish the actual Linux sample behavior and the listed pixels. They do not establish animation motion, FPS, WPF visual parity, theme coverage, physical input or other-platform rendering. Broader OS, multi-framework and distribution gates remain unverified. Initial MinVer and package-metadata failures are preserved: see the [initial build failure](raw/initial-minver-managed-build.stdout.log), [initial package run](raw/initial-package-metadata-run.stdout.log), and [full initial failure receipt](raw/initial-package-failure-receipt.json). See the [implementation guide](../../linux-window-dispatch.md) for worker, queue, buffer-ownership and platform details.

## Published raw evidence

The [frozen source overlay manifest](raw/source-overlay-manifest.json), [independent source review](raw/independent-source-review.json), [candidate review](raw/native-candidate-review.json), and [swap benchmark review](raw/swap-benchmark-review.json) identify the reviewed source and measurement scope. The [native candidate build](raw/native-candidate-build.stdout.log), [strict Clippy run](raw/native-candidate-clippy.stdout.log), [Rust tests](raw/native-candidate-tests.stdout.log), [runtime smoke](raw/native-candidate-smoke.stdout.log), and [X11 input capture](raw/native-candidate-x11-capture.stdout.log) preserve candidate execution receipts. The [paired benchmark run](raw/swap-benchmark-paired-run.stdout.log) and [benchmark source](raw/swap-benchmark-source.rs) preserve the local copy-versus-swap comparison. The [f56 baseline tests](raw/f56-baseline-tests.stdout.log) remain separate from candidate results.

[`raw-mapping.json`](raw-mapping.json) maps each published path to its original source file and SHA-256. Initial MinVer/package metadata failures remain in the evidence set as failures, not successful checks.
