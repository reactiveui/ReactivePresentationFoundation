# Six current Rust tests: assertions and remaining gates

These names/assertions are read from the exact frozen Rust source, not inferred from historical log labels. This is a source audit; the verifier project has not been compiled or executed in this stage.

| Fully qualified test | Meaningful assertions |
| --- | --- |
| `tests::layout` | Capabilities/Create/Open/Command/State/Event/Frame sizes exactly 40/32/72/64/112/560/96 bytes. This checks sizes, not every field offset or C/Rust equivalence. |
| `tests::widened_timestamp` | 30,000 units at rational 1001/30,000 produce exactly 10,010,000,000 ticks; a genuinely overflowing widened timestamp returns `None`. |
| `tests::malformed_size_rejected` | An initialized create packet with byte size zero returns `INVALID`; it does not create a valid native session. |
| `tests::repeated_and_foreign_lease_release` | A real owned registry lease containing pixels rejects foreign owner 124 as `STALE` while accounting remains four bytes; owner 123 releases successfully, accounting becomes zero, and repeated release returns `STALE`. It does not decode or create a live session. |
| `audio::tests::bounded_ring_wrap_mix_and_pause` | A real bounded 48 kHz stereo ring accepts a full buffer, rejects overflow, mixes one channel to zero and the other to 0.25, handles wrap refill without free capacity, outputs silence while paused without advancing consumption, and clears to zero queued/full capacity. This does not open an audio device. |
| `engine::replay_epoch_tests::play_adopts_epoch_after_seek_completed_before_shared_state_publication` | Requires `RPF_MEDIA_VIDEO_FIXTURE`; real FFmpeg decoder must open finite video with no audio. A real seek finishes while public state remains ENDED; PLAY advances epoch 1→2, accepts serial two and publishes PLAYING. Within at most 128 actual decoder calls a nonempty positive-size video frame must decode. Interrupted/early End/audio fail immediately. This tests the real replay race rather than an acknowledgement alone. |

Default and instrumentation test runs have the same six names; selecting the feature does not add a seventh preview test. Actual per-test names and the full six-test summary are required by the verifier, so filtered, ignored or substitute tests cannot satisfy it.

The current six tests do not cover the following native ABI negative/boundary paths:

- Null/misaligned create/output or packet pointers, wrong ABI version, nonzero reserved/padding, create-budget/audio-horizon/decode-thread edges, the 64-session Busy limit, or a cross-language field-offset/tail check. ABI calls only permit accessible initialized memory; a negative pointer test must not dereference an invented inaccessible address.
- Open's zero/oversize source length, invalid UTF-8, embedded NUL/relative source rejection, invalid rate/volume/balance/flags/desired state, or stale/zero generation.
- Command's zero/repeated serial, unknown kind, nonzero reserved/padding, invalid boolean, NaN/infinite/out-of-range rate/mix, or unsupported operations while opening/nonseekable. Some transport negatives below are covered by the managed correctness CLI, but these entire matrices are not.
- Session/lease lifetime across real decode/source replacement/session release, actual owner-thread rejection, actual queue limits/asynchronous failure, incomplete/oversize media, physical audio, UHD budget deadlock/backpressure, or persistent late previews under a genuinely instrumented decoder.

The independently authored actual `tools/NativeMediaProbe` correctness command supplies complementary checks: exact public packet sizes/selected pointer/tail offsets; known RGBA/alpha/BT.709 samples; negative seek and wrong-owner-thread rejection; packed/nonzero pixels; paused clock; bracketing seek timestamps; Busy overlapping seeks; generation replacement/stale commands; retained old bytes after replacement/session release; foreign/double frame release; genuine playback/Ended/replay; high-rate dropped/final frames; bounded corrupt diagnostics and queues; and 100 real startup cancel/release races. No device substitution is allowed. With `--require-audio`, actual stream absence is a failure; an optional unavailable-device observation establishes no physical audio success. Neither actual stream Ended nor ring samples prove audibility, loopback or A/V synchronization.

The separate native budget gate must exercise a real 3840×2160 converted image: insufficient 32 MiB budget returns the actual asynchronous two-frame diagnostic before Opened/pixels; the actual configured default must retain an independent old marker while replacing another frame and reaching Ended without exceeding retained-byte bounds. The current managed default source is an explicit separately fingerprinted input, not a guessed constant. The production library must have no delay/profile hook selected.

The persistent-preview gate must use a separately built current instrumentation library and a fresh process whose native libc sees the real 80 ms startup hook. It must observe at least three genuine late previews, at least two changing pixel checksums, advancing PTS, bounded gaps, dropped frames, and the final frame/Ended. The real CLI retains all these assertions; the verifier additionally checks its actual JSON counts and startup diagnostic. A feature-build/unit pass alone is insufficient.

Environment-specific clock/raster, Linux native worker retirement, genuine desktop audio availability, Windows/macOS execution and explicit Rust 1.85 compilation each retain their separate actual receipts. The currently observed newer Rust compiler does not prove the declared minimum. No concrete source defect was established by this test-coverage review, so no production patch is bundled.
