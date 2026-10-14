"""Check native UHD converted-video budget acceptance and lease-safe progress.
Run from the repository root with a real video-only 3840x2160 fixture:
python3 native/rpf-media/tests/budget_protocol_probe.py LIBRARY FIXTURE \
    --mode custom --expect error
Modes: custom/error checks asynchronous rejection before first preroll;
custom/stall reproduces old Playing without progress after releasing client leases;
default/progress preserves an independent old lease through replacements and Ended.
Recorded old and revised-runtime protocol results are preserved separately.
This is a bounded protocol regression check, not a performance benchmark.
"""
import argparse
import ctypes as C
import json
import pathlib
import re
import sys
import time

FRAME_BYTES = 3840 * 2160 * 4
CUSTOM_BYTES = 32 * 1024 * 1024
TICKS_PER_SECOND = 10_000_000


def run(args):
    sys.path.insert(0, str(args.harness_directory.resolve()))
    from native_harness import Native, Create, U64, packet
    default_source = args.default_source.read_text()
    match = re.search(r"DefaultVideoBytes\s*=\s*([\d_]+)\s*;", default_source)
    assert match, "Default budget constant was not found in audited C# source"
    default_bytes = int(match.group(1).replace("_", ""))
    budget = CUSTOM_BYTES if args.mode == "custom" else default_bytes
    assert FRAME_BYTES <= CUSTOM_BYTES < FRAME_BYTES * 2
    if args.mode == "default":
        assert default_bytes >= FRAME_BYTES * 3, "Default must support controller/actor overlap plus replacement"
    native = Native(args.library.resolve())
    handle = U64()
    request = packet(Create, video_bytes=budget, video_frames=3, audio_milliseconds=250, decode_threads=2)
    assert native.call("create", C.byref(request), C.byref(handle)) == 0
    held = None
    current = None
    peak = 0
    try:
        native.open(handle.value, args.fixture.resolve(), desired=4)
        if args.expect == "error":
            deadline = time.monotonic() + args.timeout
            while time.monotonic() < deadline:
                event = native.event(handle.value)
                if event and event.kind == 3:
                    message = bytes(event.message[:event.message_length]).decode()
                    assert "at least two converted frames" in message, message
                    assert native.frame(handle.value) is None, "Rejected source published pixels"
                    return {"outcome": "bounded_async_error", "video_bytes": budget, "message": message}
                if event and event.kind == 1:
                    raise AssertionError("One-frame budget was accepted instead of failing before preroll")
                time.sleep(0.002)
            raise AssertionError("Insufficient budget produced neither bounded failure nor opening")
        native.wait(handle.value, lambda event: event.kind == 1, seconds=args.timeout)
        held = native.wait_frame(handle.value, seconds=args.timeout)
        assert (held.width, held.height, held.byte_length) == (3840, 2160, FRAME_BYTES)
        state = native.state(handle.value)
        assert state.flags & 1 and not state.flags & 2, "Use the real video-only 4K fixture"
        marker = C.string_at(held.pixels, 16)
        first_sequence = held.sequence
        last_sequence = first_sequence
        current = native.frame(handle.value)
        assert current and current.sequence == first_sequence
        if args.expect == "stall":
            # Prove intrinsic shared.current retention rather than a client-leak stall.
            assert native.call("release_frame", handle.value, current.lease) == 0
            assert native.call("release_frame", handle.value, held.lease) == 0
            current = None
            held = None
        assert native.command(handle.value, 1, 1) == 0
        deadline = time.monotonic() + (args.stall_seconds if args.expect == "stall" else state.duration / TICKS_PER_SECOND + args.timeout)
        ended = False
        changes = 0
        while time.monotonic() < deadline:
            event = native.event(handle.value)
            if event and event.kind == 3:
                raise AssertionError(bytes(event.message[:event.message_length]).decode())
            observed = native.state(handle.value)
            peak = max(peak, observed.retained_video_bytes)
            assert observed.retained_video_bytes <= budget
            next_frame = native.frame(handle.value)
            if next_frame:
                if next_frame.sequence != last_sequence:
                    changes += 1
                    last_sequence = next_frame.sequence
                    if current is not None:
                        assert native.call("release_frame", handle.value, current.lease) == 0
                    current = next_frame
                else:
                    assert native.call("release_frame", handle.value, next_frame.lease) == 0
            if held is not None:
                assert C.string_at(held.pixels, 16) == marker, "Independent original pixels were invalidated"
            if event and event.kind == 2:
                ended = True
                break
            time.sleep(0.002)
        if args.expect == "stall":
            assert not ended and changes == 0, "Custom one-frame budget no longer exhibits the old stall"
            assert native.state(handle.value).actual_state == 3, "The old stall must remain accepted Playing"
        else:
            assert ended and changes > 0, "Default traversal must deliver replacements and genuine Ended"
        return {"outcome": "old_one_frame_stall" if args.expect == "stall" else "default_progress",
                "video_bytes": budget, "frame_bytes": FRAME_BYTES, "replacement_changes": changes,
                "retained_video_peak_observed": peak, "ended": ended,
                "independent_old_lease_held": args.expect == "progress",
                "limits": "Protocol check only; no throughput claim and byte peak is sampled."}
    finally:
        if current is not None:
            assert native.call("release_frame", handle.value, current.lease) == 0
        if held is not None:
            assert native.call("release_frame", handle.value, held.lease) == 0
        assert native.call("release", handle.value) == 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("library", type=pathlib.Path)
    parser.add_argument("fixture", type=pathlib.Path)
    parser.add_argument("--harness-directory", type=pathlib.Path, default=pathlib.Path("native/rpf-media/tests"))
    parser.add_argument("--default-source", type=pathlib.Path, default=pathlib.Path("src/RPF.PresentationCore/Media/MediaResourceBudget.cs"))
    parser.add_argument("--mode", choices=("default", "custom"), required=True)
    parser.add_argument("--expect", choices=("progress", "error", "stall"), required=True)
    parser.add_argument("--timeout", type=float, default=15)
    parser.add_argument("--stall-seconds", type=float, default=2)
    options = parser.parse_args()
    assert options.timeout > 0 and options.stall_seconds > 0
    assert (options.mode == "default") == (options.expect == "progress")
    print(json.dumps(run(options), indent=2))
