# Cached viewport session allocation — 2026-10-14

Cached `RustViewportProvider.AcquireFrame` now checks its existing session with `TryGetValue` before evaluating the original `GetValue(source, CreateSession)` callback. On the measured Linux .NET 10.0.12 software-Vulkan host, every one of three 4096-call repeats dropped from 393216 to 131072 owner managed bytes: **96 → 32 bytes per cached call, saving 64 bytes**. The remaining 32 bytes belong to the independent frame lease wrapper.

The [guarded receipt](receipt.json) separates production validation, authored source hashes, complete binary-bundle isolation and the exact raw comparison. [All 42 compared children](cached-session-comparison.json) exited successfully and verified real final actor retirement. The [identical-input control](identical-binary-control.json) separately ran 42 fresh processes with the same bundle on both sides; it confirms a control, not an optimization result. Both reports are preserved byte-for-byte.

| Unchanged workload | Baseline owner allocation | Candidate owner allocation | Scope |
| --- | ---: | ---: | --- |
| Cached frame acquisition (`IdlePoll`) | 393216 bytes | 131072 bytes | 4096 calls; every one of three repeats |
| Independent lease retain/dispose (`Lease`) | 131072 bytes | 131072 bytes | 4096 operations; 32 bytes each |
| Cached source preparation (`NoopSnapshot`) | 0 bytes | 0 bytes | 4096 operations |
| Idle observation (`Idle`) | 0 bytes | 0 bytes | 250 ms observation, not 4096 operations |

Unchanged workloads retained the same real image/allocation identities and produced zero native submission/upload deltas. Camera, shared-mesh transform and geometry-buffer workloads completed 32 distinct native images per run, checked their known pixel and verified real submission/upload/revision invariants. Completion polling frequency varies, so their allocation totals do not establish a fixed saving per changed frame. Timings, process CPU and RSS remain in the raw reports without a speed, statistical ranking or throughput claim.

## Source and binary isolation

The production provider changes only the cached lookup. Missing sessions still use the original table factory/synchronization; UI preparation, lazy actor creation, null-area retirement, disposal checks, failure handling and independent leases remain unchanged. The isolated compilation used the same 41 authored C# inputs, with only `RustViewportProvider.cs` differing. Full authored-source guards are in the receipt.

The complete measured bundles contain 25 files. Exactly one file differs, `RPF.Viewport.Rust.dll`; the other 24 files remain byte-identical, including the original measurement probe, native library, runtime dependencies, apphost, runtime descriptors, symbols and documentation. Generated version, MVID and path metadata may also differ inside the rebuilt adapter; authored-source isolation does not imply every differing emitted byte is the optimized instruction.

| Role | SHA256 |
| --- | --- |
| Provider source before | `8fe5c7562d1bbca18d19a9e86fedb0df98aa61f7bea042dfb853720010301b15` |
| Provider source after | `6408709b156b42a5d5b5719cbbf858e384ace9887fb338e436b4e00bbd481a5d` |
| Measured adapter before | `10e782244300ce072a89d5c247e2043678b1ef93df9d4b04649be4dd55c04c68` |
| Measured adapter after | `1659cd876f4332c1cc758f0a0ae4212023585ea335d71b623b38a6ba1e1e177d` |
| Unchanged measured child probe | `fab579d5f62b12c30029e7428d9ef1121775e59eded8244064328141dae972b5` |
| C# comparison host | `db123325f12dda5cfd76896314da7263ea536450091951c542babdbf2a2e6be4` |
| Unchanged native library | `563ff5d43a61c857219727a5509e308f6306df91927e7fb52cb2f0bacbe8a02d` |

The C# comparison host launches and validates the measured children; it is a different executable from the unchanged child probe. Its compiled/source/build guards are recorded separately. The retained native binary belongs to the earlier wgpu 27/pollster 0.4 Release source, not the newer wgpu 30/pollster 1 compatibility source. The native backend reports Vulkan (one), CPU/software device kind four. The executor recorded no active compiler or concurrent measurement during the run. The earlier seven functional smoke observations under concurrent build load retain their original scope and are not relabeled by this result.

## Correctness and reproduction

The exact candidate passed strict Release compilation and all 20 adapter tests on each runtime, with zero warnings, errors, failures or skips:

| Runtime | Build footer | Test footer |
| --- | --- | --- |
| .NET 8 | [strict](build-net8.0-footer.txt) | [20 passed](tests-net8.0-footer.txt) |
| .NET 9 | [strict](build-net9.0-footer.txt) | [20 passed](tests-net9.0-footer.txt) |
| .NET 10 | [strict](build-net10.0-footer.txt) | [20 passed](tests-net10.0-footer.txt) |
| .NET 11 | [strict](build-net11.0-footer.txt) | [20 passed](tests-net11.0-footer.txt) |

The [isolated .NET 10 build footer](build-isolated-net10.0-footer.txt) records the measured adapter's strict build separately. Full original log hashes and source/binary guard values are preserved in the JSON receipt. The tests verify source ownership, real dispatcher identities, coalescing, retained allocations, failures and retirement; no lifetime race repair is included in this allocation change.

Use the [benchmark build/comparison commands](../../../benchmarks/ViewportPerformanceProbe/README.md) with two compatible complete RPF bundles and the same measured probe/native files. Reproduce with three repeats, 4096 unchanged operations, 32 completed changed frames and a 250 ms idle observation on a fixed otherwise idle host. Keep all bundle files except the adapter DLL identical and record actual output hashes. Exact historical binary hashes identify this measurement rather than promise reproducibility from a differently versioned compiler/source tree.

This receipt claims the observed warmed cached-acquisition owner allocation reduction on this Linux .NET 10 configuration. It does not establish a wall-time/process-CPU improvement, displayed FPS, GPU/hardware performance, Windows/macOS execution, WPF parity or zero-allocation leases. Repeated frame-poll counts and endpoint RSS values must not be treated as fixed per-frame costs or interval memory peaks. Automatic SDK registration, native RID packaging and other provider features are outside this change.
