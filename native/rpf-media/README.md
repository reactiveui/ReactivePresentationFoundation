# RPF native media

`rpf-media` is the optional native desktop media engine. Its current status is **Partial**: local-file decode and bounded frame/transport behavior have Linux correctness evidence; automatic SDK registration, native RID distribution, synchronized MediaClock playback and Windows/macOS execution remain pending.

Read [Native desktop media](../../docs/native-media.md) for build prerequisites, commands, supported behavior and validation scope. The engine links FFmpeg and uses CPAL's actual default audio output device. It fails when required audio output is unavailable.

- [C ABI and thread ownership](include/rpf_media.h)
- [Dependency/license inventory](DEPENDENCIES.md)
- [Exact source/evidence provenance](publication-manifest.json)
- [Safety source review](SAFETY-REVIEW.md)
- [Performance source review](PERFORMANCE-REVIEW.md)

The two source review documents preserve the review at the time they were authored. Their pending-gate language and earlier test counts are historical; the media guide and publication manifest identify the final replay-epoch correctness evidence. Earlier performance measurements are not attributed to the repaired source.

Fixtures are synthesized by `fixtures/generate.sh`; performance inputs use `fixtures/generate-perf.sh`. Generated media and native binaries are not included in this source publication. The native harness uses real FFmpeg inputs; `--require-audio` is a separate device gate. `tests/native_perf.py` measures native decode/acquisition and does not measure a managed renderer or physical display.
