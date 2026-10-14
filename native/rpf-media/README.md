# RPF native media

`rpf-media` is the optional native desktop media engine. Its current status is **Partial**: local-file decode and bounded frame/transport behavior have Linux correctness evidence; automatic SDK registration, native RID distribution, synchronized MediaClock playback and Windows/macOS execution remain pending.

Read [Native desktop media](../../docs/native-media.md) for build prerequisites, commands, supported behavior and validation scope. The engine links FFmpeg and uses CPAL's actual default audio output device. It fails when required audio output is unavailable.

- [C ABI and thread ownership](include/rpf_media.h)
- [Dependency/license inventory](DEPENDENCIES.md)
- [Exact source/evidence provenance](publication-manifest.json)
- [Safety source review](SAFETY-REVIEW.md)
- [Performance source review](PERFORMANCE-REVIEW.md)

The two source review documents preserve the review at the time they were authored. Their pending-gate language and earlier test counts are historical; the media guide and publication manifest identify the final replay-epoch correctness evidence. The twelve pre-replay-epoch performance scenarios and eighteen traversal rows at source `4d89a08416772560ccb0f3b5945d32236eb12c90` retain their exact earlier source/binary attribution; neither certifies performance of the minimum-budget revision.

Fixtures are synthesized by `fixtures/generate.sh`; performance inputs use `fixtures/generate-perf.sh`. Generated media and native binaries are not included in this source publication. The native harness uses real FFmpeg inputs; `--require-audio` is a separate device gate. `tests/native_perf.py` measures native decode/acquisition and does not measure a managed renderer or physical display.

The [custom video-budget progress check](../../docs/native-media.md#custom-video-budget-progress-check) requires room for the current converted RGBA frame and its replacement before accepting video. On the previous runtime, a 32 MiB UHD custom limit was observed opening successfully but remaining Playing without replacements after all client leases were released. The unchanged managed default is 100,000,000 bytes and progressed to Ended while an independent old frame remained leased. Strict Clippy, six Rust unit tests with the required real-video fixture, the production build, the new custom/default budget protocol checks and the full production native harness passed on Linux; the minimum does not promise progress when additional independently retained allocations exhaust the configured cap.

`tests/budget_protocol_probe.py` runs the real UHD regression with the existing native ABI bindings. `--mode custom --expect error` checks the asynchronous rejection before first preroll; `--mode default --expect progress` checks replacements, bounded retained-video counters, an unchanged original pixel marker and Ended. `--mode custom --expect stall` reproduces the old runtime's accepted Playing stall over two seconds. [Old/new runtime results and exact evidence hashes](tests/budget-results/metadata.json) preserve both revisions. The revised default run reached Ended with 89 replacements and a sampled retained-video peak of 99,532,800 bytes while preserving the original pixel marker. Device audio remained unavailable in the native harness. This is a protocol acceptance check, with no throughput or WPF comparison claim.
