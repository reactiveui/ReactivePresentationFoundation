# Native performance follow-up

This separate stage preserves the original `media-native-stage` source and v1 C
ABI. Root executed the original native lifecycle tests successfully. Original
performance results are descriptive: .NET compilation competed for CPU and the
single FFV1 decoder thread took about 7.65 seconds to traverse a 3-second 4K clip.
Reported 3.1-second video age and zero drops exposed a real flaw: every old frame
was converted to RGBA and eventually presented even when playback was far ahead.
Those results do not establish renderer performance or a general decoder limit.

The follow-up samples the clock after receiving decoded video. Frames ending
more than 100ms behind accepted playback time bypass RGBA conversion/allocation.
Codec decoding remains necessary for inter-frame reference correctness; this
change cannot make a slow codec decode real time. While decoding stays behind,
the newest decoded frame is converted as a late preview at most once per 100ms
wall time so visible motion continues. Between previews, one late AVFrame reference
is retained, replacing the previous candidate, so EOF still converts and presents
the final frame. Fresh video supersedes that reference. Preroll, paused seeks and
rate-zero display never use the late-frame policy. The same explicit RGBA bounds
apply, with one extra decoder-owned frame reference requiring surface accounting.
The drop counter counts superseded candidates, not the final retained frame.
Descriptor color_flags retains base bit1=SDR and adds bit2=LATE_PREVIEW, with no
layout/version change. Root's matching managed adapter accepts this additive bit.
Preview pixels have the same format/color policy and are due, never future. A
presented preview is not counted as dropped. Native profiles and the benchmark
count previews separately, so they do not imply on-time presentation.

Packed RGBA conversion allocates uninitialized MaybeUninit storage, then exposes
initialized bytes only when sws_scale reports every requested row complete. This
avoids clearing a whole 4K buffer before FFmpeg overwrites it. Each row is exactly
width*4, with no uninitialized padding exposed. Failure drops uninitialized storage
without publishing it. The conversion still incurs one owned native buffer and
CPU swscale writes; this is not renderer zero-copy or buffer-pool reuse.

Position and the presented frame are now committed under the same shared lock.
The snapshot continues to represent the worker's latest committed position,
not a synchronous demux operation or necessarily the current wall-time clock
during a long codec call. Separate GetState and AcquireFrame calls cannot form
an atomic pair. The performance harness brackets acquisition with two snapshots
and reports lower/upper video-age bounds and bracket width. It checks that the
snapshot after acquisition is at least the presented playing frame PTS. A
negative subtraction from an older snapshot is no longer reported as video age.

`native_perf.py --decode-threads 1` and `--decode-threads 4` permit a controlled
comparison, using the same fixtures and isolated CPU conditions. Set environment
`RPF_MEDIA_PROFILE=1` for one JSON diagnostic per decoder retirement on stderr:
send/receive/read API wall time, RGBA allocation+conversion time, output bytes,
converted frames and late candidates. Codec execution can occur in send/receive
or FFmpeg workers; API wall times include waiting and must not be summed as CPU
time. The process CPU and wall-time fields remain independent measurements.
Counters include open/preroll/seek work as well as the final traversal. There is
no per-frame logging and diagnostics never include source paths. Profiling
timestamps/counters are native worker work, never audio-callback work.

The independent fixture generator adds exact RGBA/straight-alpha samples encoded
losslessly with FFV1 BGRA and limited-range BT.709 black/white/red/green samples.
Raw YUV input and encoded output both carry the same BT.709 limited-range color
metadata. Output-only tagging caused FFmpeg's fixture pipeline to transform raw
input samples from default color assumptions, invalidating the original expected
red/green samples; root identified that fixture error through decoded raw bytes.
The corrected fixture must round-trip raw Y/U/V bytes exactly before native pixel
assertions are interpreted. Native frame-metadata fallback and swscale return
checking remain separate correctness guards, not a workaround for fixture data.
The harness checks channel order and all four alpha values exactly, and permits
three code values of matrix rounding for YUV RGB conversion. A real 16x-rate
traversal forces late-frame dropping and verifies final-frame delivery without
depending on the host being slow. Root owns actual compile/lint/run/A-B gates;
the author has not executed this stage.

An additional `test-instrumentation` Cargo feature permits a bounded, opt-in
`RPF_MEDIA_TEST_VIDEO_DELAY_MS` delay (max200ms) after actual video decoding.
`native_harness.py --check-late-preview` sets80ms for a real rational-rate clip
and requires at least three increasing preview timestamps, changing pixel
checksums, bounded observed preview gaps, real drop counts and final-frame
delivery. The delay is absent from normal builds and must not be enabled during
performance comparisons. It models persistent decoder lag rather than passing a
fake playback provider. Root gates both normal and instrumented builds separately.

The performance fixture generator now produces H.264/MP4 inputs in the same
three dimensions as FFV1. `--codec ffv1|h264|both` identifies workload explicitly.
x264 is only a fixture encoder, not a playback dependency. H.264 throughput is
reported separately from lossless FFV1; neither is a WPF comparison without a
Windows public-behavior/performance oracle and equivalent host inputs.
