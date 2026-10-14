# Source review of the native performance follow-up

The review read only independently authored native/adapter stage source and public
FFmpeg/CPAL contracts. No author builds or executions were performed. The original
native stage was not edited. Root's production-round2 gate passed strict Clippy,
five unit tests and the real lifecycle/color/alpha/drop/lease/cancellation harness.
The initial BT.709 red assertion failed because output-only fixture metadata made
FFmpeg transform raw input samples; root proved this with raw decoded bytes and
the repaired input/output metadata now round-trips exactly.

MaybeUninit RGBA storage is valid under the public swscale full-frame conversion
contract: dimensions are positive/capped before allocation, width*4 and height
fit on the declared 64-bit ABI, destination stride equals exact active RGBA row
bytes, and conversion must return the requested height. No Rust byte slice or
Vec<u8> is exposed until conversion succeeds. On error the MaybeUninit allocation
is dropped safely. Both layouts have byte alignment and identical element size,
so Vec::from_raw_parts preserves allocator layout. Capacity may exceed length;
only initialized length is exposed. A final review repair uses try_reserve_exact
so RGBA allocation rejection becomes failure rather than allocator abort. Other
allocator/native failures retain the previously documented limits; this is not
an arbitrary-pointer memory-safety guarantee or a global OOM recovery policy.

The retained late-frame pointer is separately allocated and initially empty.
av_frame_move_ref transfers ownership out of the reusable decode frame. Replacing
it unrefs the old candidate; fresh-frame delivery, seek and Drop also release it.
On decoder EOF it moves back into the ordinary frame and is converted once before
the decoder can report full End. One decoder-owned reference is additional to
the RGBA budget and must be included in decoder-surface memory measurements.
Intermediate candidates count as dropped only when replaced; preview/final
frames are presented and are not dropped. At most one late preview is converted
per100ms wall time while lag persists. Preview flags preserve bit1 SDR and add
bit2; pixels/stride/alpha remain the ordinary RGBA contract and never future.

Arc-owned Pixels and a separate monotonic lease registry keep memory alive through
Close, new Open and native session release. Byte accounting belongs to the Pixels
allocation and decrements only on the final Arc drop. Acquiring another lease of
the same current frame does not charge bytes twice. Explicit budgets cap queues,
individual dimensions, retained RGBA, PCM, sessions and leases. A held lease can
apply decoder backpressure; it is never freed to make space while a renderer uses
it. FFmpeg reference surfaces/conversion scratch remain separately documented.

Cancel is a nonblocking epoch signal, not ownership release. Release invalidates
the registry immediately, interrupts I/O, clears publication and wakes the worker,
including event-backpressure waits. The worker owns decoder/device teardown.
FFmpeg interruption is installed before open/probe; cancellation/read deadlines
apply where FFmpeg checks its callback. Ordinary codec calls, OS file stat/open/
read, and backend stream destruction are not hard-preemptible. The regular-file
check has a path-replacement race and does not turn arbitrary filesystem calls
into bounded I/O. No strict universal shutdown deadline is claimed. Root's real
regular-file cancel+release tests provide measured evidence for that workload,
not blocked-filesystem/network or physical-device shutdown evidence. Standalone
cancel does not promise worker retirement; managed Cancel is followed by actor
Cleanup/native Release. The200ms audio callback-quiescence wait is worker-only;
device destruction still needs actual host validation.

Final review repairs also reject a zero device sample rate before division, guard
the declared little-endian64-bit ABI at compilation, check swscale color setup,
and fall back to codec metadata for unspecified frame color/range/transfer. HDR
transfer fallback prevents an unspecified frame from bypassing the explicit HDR
rejection policy. Profiling writes ignore stderr I/O errors instead of panicking
from a destructor and preventing normal resource cleanup.

The independently authored single managed actor matches create/control/poll/state/
acquire thread affinity. Same-sequence acquisitions are explicitly released;
managed Retain shares one native lease, and SafeHandle release may run across
threads or after session release. The matching flag mask accepts exactly SDR with
optional preview. Empty/Busy acquisition keeps the previous valid frame, which
matches native budget/lease backpressure. One adapter concern was reported to its
owner: PollTurn checks failed FlushOrdered before DrainCommands, so a full managed
lifecycle handoff may delay accepted transport commands. Cancellation cleanup
runs first and does not share that delay. No C# edits were made by this review.

Root gate prerequisites remain the established extracted sysroot/pkg-config
activation, LIBCLANG_PATH=/usr/lib/x86_64-linux-gnu and
BINDGEN_EXTRA_CLANG_ARGS='-isystem /usr/lib/gcc/x86_64-linux-gnu/14/include'.
In a fresh isolated copy of this final stage run `cargo clippy --all-targets --
-D warnings`, `cargo test`, and `cargo build --release`; generate fixtures with
`bash fixtures/generate.sh /absolute/fixtures`; run `python3 tests/native_harness.py
/absolute/librpf_media.so /absolute/fixtures`. Generate performance inputs with
`bash fixtures/generate-perf.sh /absolute/perf-fixtures`, then run production
`native_perf.py /absolute/librpf_media.so /absolute/perf-fixtures --codec both --decode-threads 1`
and the same command with `--decode-threads 4`, with RPF_MEDIA_PROFILE=1. No test-delay variable
may be set in performance runs. Gate persistent lag separately with `cargo clippy
--all-targets --features test-instrumentation -- -D warnings`, `cargo build
--release --features test-instrumentation`, and the lifecycle harness adding
`--check-late-preview`. That harness scopes its80ms test delay itself. Physical
audio remains unavailable locally; `--require-audio` is a separate device gate.

Root's pre-final-repair gates also passed the instrumented continuity harness:
17 persistent-lag previews with17 unique pixel checksums, bounded observed preview
gaps and final-frame retention. The instrumented test library is separate from
the production library and supplies no production performance evidence. Strict
Clippy and five unit tests passed in both gate configurations at that snapshot.
Root must freeze/recheck the final source repairs above before integration.
