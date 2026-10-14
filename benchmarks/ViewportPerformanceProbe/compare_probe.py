"""Root-only fresh-process baseline/candidate runner; no benchmark has been executed here.
Provide separately built probe DLL bundles that bind the same source to actual compatible
baseline/candidate managed/native binaries. Each workload/repetition gets a fresh process.
"""
import argparse
import hashlib
import json
import os
import pathlib
import platform
import statistics
import subprocess
import sys
import time

WORKLOADS = ("Idle", "IdlePoll", "NoopSnapshot", "Camera", "Transform", "GeometryBuffers", "Lease")
CHANGING = {"Camera", "Transform", "GeometryBuffers"}


def require(condition, message):
    if not condition:
        raise ValueError(message)


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        while chunk := stream.read(1024 * 1024):
            digest.update(chunk)
    return digest.hexdigest()


def bundle_provenance(probe):
    require(probe.is_file(), f"Missing actual probe: {probe}")
    directory = probe.parent
    native_name = "rpf_viewport_native.dll" if sys.platform == "win32" else (
        "librpf_viewport_native.dylib" if sys.platform == "darwin" else "librpf_viewport_native.so")
    require((directory / native_name).is_file(), "The actual native library must be beside the adapter assembly")
    paths = sorted(directory.glob("*.dll")) + [directory / native_name]
    return {str(path.resolve()): sha256(path) for path in paths}


def execute(args, label, probe, workload, repetition):
    iterations = args.frame_iterations if workload in CHANGING else args.fast_iterations
    command = [str(args.dotnet), str(probe.resolve()), workload, str(iterations), str(args.idle_milliseconds), label]
    started = time.time()
    completed = subprocess.run(command, capture_output=True, text=True, timeout=args.process_timeout, check=False)
    if completed.returncode:
        raise RuntimeError(f"{label}/{workload}/{repetition} failed ({completed.returncode}): {completed.stderr}\n{completed.stdout}")
    lines = [line for line in completed.stdout.splitlines() if line.startswith("{")]
    require(len(lines) == 1, f"Expected one actual result, got: {completed.stdout}")
    record = json.loads(lines[0])
    require(record["label"] == label and record["workload"] == workload, "Probe workload/label did not match the request")
    require(record["schema"] == "rpf-viewport-provider-microprobe-v1", "Unexpected actual probe schema")
    require(record["iterations"] == iterations and record["image_dimension"] == 64, "Probe parameters did not match the request")
    expected_completions = iterations if workload in CHANGING else 0
    require(record["measurements"]["completed_images"] == expected_completions, "Unexpected actual completion count")
    require(record["measurements"]["provider_actor_threads_before"] == 1
            and record["measurements"]["provider_actor_threads_after"] == 1, "Actual provider actor was not continuously active")
    adapter = probe.parent / "RPF.Viewport.Rust.dll"
    native_name = "rpf_viewport_native.dll" if sys.platform == "win32" else (
        "librpf_viewport_native.dylib" if sys.platform == "darwin" else "librpf_viewport_native.so")
    require(record["adapter_sha256"].lower() == sha256(adapter), "Loaded adapter provenance changed")
    require(record["native_sha256"].lower() == sha256(probe.parent / native_name), "Native binary provenance changed")
    record["repetition"] = repetition
    record["launch_utc_unix_seconds"] = started
    record["launch_to_exit_seconds_excluded_from_interval"] = time.time() - started
    record["native_stderr"] = completed.stderr[-4096:]
    return record


def summarize(records):
    rows = []
    for workload in WORKLOADS:
        sides = {}
        for label in ("baseline", "candidate"):
            runs = [record for record in records if record["label"] == label and record["workload"] == workload]
            require(bool(runs), f"No observations for {label}/{workload}")
            sides[label] = {
                "wall_milliseconds_median": statistics.median(r["measurements"]["wall_milliseconds"] for r in runs),
                "process_cpu_milliseconds_median": statistics.median(r["measurements"]["process_cpu_milliseconds"] for r in runs),
                "owner_managed_allocated_bytes_median": statistics.median(r["measurements"]["owner_managed_allocated_bytes"] for r in runs),
                "working_set_after_median": statistics.median(r["measurements"]["working_set_after"] for r in runs),
                "completed_images": [r["measurements"]["completed_images"] for r in runs],
                "software_device": [r["software_device"] for r in runs],
                "backend": [r["backend"] for r in runs],
            }
        compatible = all(record["backend"] == records[0]["backend"] and record["device_kind"] == records[0]["device_kind"] for record in records)
        rows.append({"workload": workload, **sides, "same_reported_backend_and_device_kind": compatible,
                     "limits": "No WPF baseline, displayed-image FPS, GPU-time or statistical-significance claim."})
    return rows


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--baseline-probe", type=pathlib.Path, required=True)
    parser.add_argument("--candidate-probe", type=pathlib.Path, required=True)
    parser.add_argument("--dotnet", type=pathlib.Path, required=True)
    parser.add_argument("--output", type=pathlib.Path, required=True)
    parser.add_argument("--repetitions", type=int, default=1)
    parser.add_argument("--frame-iterations", type=int, default=32)
    parser.add_argument("--fast-iterations", type=int, default=4096)
    parser.add_argument("--idle-milliseconds", type=int, default=250)
    parser.add_argument("--process-timeout", type=float, default=40)
    args = parser.parse_args()
    require(1 <= args.repetitions <= 10, "Repetitions must be in 1..10")
    require(1 <= args.frame_iterations <= 128 and 1 <= args.fast_iterations <= 100_000, "Iteration bounds exceeded")
    require(1 <= args.idle_milliseconds <= 2000 and 0 < args.process_timeout <= 180, "Observation/process timeout bounds exceeded")
    provenance = {"baseline": bundle_provenance(args.baseline_probe), "candidate": bundle_provenance(args.candidate_probe)}
    records = []
    for repetition in range(args.repetitions):
        order = (("baseline", args.baseline_probe), ("candidate", args.candidate_probe))
        if repetition % 2:
            order = tuple(reversed(order))
        for workload in WORKLOADS:
            for label, probe in order:
                records.append(execute(args, label, probe, workload, repetition))
    result = {
        "definition": "One public-scene real-provider workload per fresh process; warm native context; offscreen readbacks only.",
        "host": {"platform": platform.platform(), "python": sys.version, "logical_cpu_count": os.cpu_count()},
        "environment": {name: os.environ.get(name) for name in ("VK_ICD_FILENAMES", "VK_DRIVER_FILES", "WGPU_BACKEND", "DOTNET_GCServer")},
        "parameters": {name: str(value) if isinstance(value, pathlib.Path) else value for name, value in vars(args).items()},
        "binary_provenance_sha256": provenance, "raw": records, "summary": summarize(records),
        "limits": "Results include instrumentation and waits. Repeat on an otherwise idle fixed host; no invented results or reference-WPF comparison.",
    }
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"output": str(args.output.resolve()), "fresh_processes": len(records)}, indent=2))


if __name__ == "__main__":
    main()
