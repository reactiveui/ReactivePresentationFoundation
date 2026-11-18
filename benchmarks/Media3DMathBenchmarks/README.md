# Retained Media3D mathematics workloads

This independent console benchmark measures public managed math operations. It owns
32 retained transform/quaternion inputs, 64 source positions and a reusable
64-position scratch array. It has no UI loop, native resources or background work.
Strict Release compilation passed with zero warnings and errors, and the numerical
preflight passed on Linux with .NET 10.0.12 on 14 October 2026. All 25 reported
batches measured zero managed bytes. The [raw measurements](results/linux-net10-2026-10-14.csv)
and [runtime/module record](results/linux-net10-2026-10-14.json) retain every repeat,
actual batch sizes, warmup durations, source and module hashes, CPU quota and scope.

Run from the repository:

```sh
dotnet run --project benchmarks/Media3DMathBenchmarks/Media3DMathBenchmarks.csproj -c Release
```

Each of five workloads first warms for at least 200 milliseconds and eight
complete batches. Warmup begins with 4096 iterations, increases batches every
eight calls, and caps each batch at 1,048,576 iterations. The maximum is 256
warmup batches; failing to reach the minimum duration aborts rather than
publishing insufficiently warmed measurements.

After warmup, at most eight calibration rounds adapt the batch size toward
20 milliseconds, accepting a 15–25 millisecond preparation interval. Each
adjustment is bounded between half and four times the current batch size, and
iterations stay between one and 1,048,576. Reaching a calibration bound keeps
the last measured size; the target is a goal, not a promised runtime. All five
reported repeats for one workload then use exactly that selected batch size.
Preparation metadata reports the actual warmup duration and batch size.

Independent analytical verification and delegate construction happen before
preparation. Each calibrated or reported timed operation has an untimed same-size
checksum baseline; checksum verification and output formatting happen after its
interval. Managed bytes are the current thread's allocation-counter difference
around the reported operation call. There are no per-operation stopwatch objects,
formatting calls, sleeps or newly constructed input arrays inside the workloads.

The process retains the normal tiered JIT/PGO runtime configuration. It does not
pin threads or processors, change process priority, disable tiering, or force
collections. Under an idle host the bounded preparation and measurement work
should take a few seconds. Scheduling, host load and later runtime promotion can
still affect timings; inspect all five repeats rather than interpreting a single
number as a throughput guarantee.

| Workload | Work per measured iteration |
| --- | --- |
| Scalar transforms | One retained affine point transform and one vector transform |
| Array copy and transform | Copy 64 retained positions into owned scratch storage, transform in place, sum results |
| Centered composition | Compose centered scale, quaternion rotation and translation; transform a retained position |
| Quaternion Slerp | Interpolate varied unit endpoints with 17 bounded coefficients, including both endpoints |
| General projective inverse | Invert a retained general matrix and transform a homogeneous point |

The array measurement includes source copying and checksum traversal. It does
not isolate the batch transform call. Scalar and inverse measurements likewise
include checksum arithmetic. This is a bounded retained workload, not a frame-rate
estimate or evidence about Viewport3D rendering.

The numerical preflight checks centered composition, array transforms, unit
quaternion interpolation and all four rows of an independently derived inverse.
The projective fixture is the block-triangular matrix

```text
2 1 0 0
0 3 0 0
0 0 4 1
5 6 7 2
```

Its explicit inverse rows are `(1/2,-1/6,0,0)`, `(0,1/3,0,0)`,
`(5/2,7/6,2,-1)` and `(-10,-14/3,-7,4)`. The fixture is derived by elementary
inversion of its two diagonal two-by-two blocks, independently of RPF's general
pivoted inverse implementation. Timed inputs compose that invertible fixture
with varied positive scales, centered unit rotations and translations. No timed
iteration reads files, parses strings or reconstructs input arrays.

## Local measurement record

The process used the normal runtime configuration without concurrent builds,
CPU affinity or forced collections. These are elapsed retained workloads including
checksum work, not isolated operator latency or a comparison against Microsoft WPF.
The scalar workload reached its iteration cap before the 20 ms target; the other
workloads calibrated near the target. Every numerical preflight and repeat checksum
check passed.

| Workload | Iterations per batch | Observed ns per iteration | Managed bytes per batch |
| --- | ---: | ---: | ---: |
| scalar-points-and-vectors | 1048576 | 9.56–11.53 | 0 |
| array-copy-and-transform | 40686 | 481.10–510.89 | 0 |
| centered-composition | 120154 | 155.96–165.57 | 0 |
| quaternion-slerp | 152652 | 125.00–130.07 | 0 |
| general-projective-inverse | 88288 | 219.07–228.41 | 0 |

Only current-thread managed allocation inside each operation interval is counted.
Native allocations, other threads, UI dispatch, rendering and codec work are outside
this mathematics benchmark. Windows/macOS and WPF reference measurements remain pending.
