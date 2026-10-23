# Rust to Native AOT C# assessment

Assessment date: 23 October 2026. Scope: the first-party sources under `native/`, excluding generated Cargo output and historical validation snapshots.

The WPF API remains a compatibility boundary: this migration changes no WPF declarations or managed geometry signatures. Future engine/backend replacements must preserve the core WPF surface and observable behavior; additive APIs do not justify removing or changing existing contracts.

## Replacement selected

`native/rpf-native` is a complete, dependency-free replacement candidate. Its three exports report ABI version 1, advertise rectangle containment only, and perform half-open rectangle containment. The production implementation now uses C# compiled as a Native AOT shared library. The managed `RPF.Native` facade and native library filenames stay compatible.

The C ABI uses `uint32_t` for the two metadata results, six `double` arguments and `int32_t` for containment, with C calling convention. Geometry returns `-1` for any nonfinite input, negative extent or nonfinite computed right/bottom bound; otherwise it includes left/top and excludes right/bottom. Empty rectangles contain no points. Negative zero is a valid zero extent.

Native AOT exports use `UnmanagedCallersOnly` with explicit entry points. The resulting library carries its own runtime and needs no installed .NET runtime. Native AOT shared libraries must remain loaded for process lifetime; unloading them is unsupported. See [Microsoft's native library documentation](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/libraries).

There is a deployment size tradeoff: the local Windows x64 Release build produced a 1,039,360-byte Native AOT binary versus a 9,728-byte Rust reference binary. This change removes Rust from geometry production builds, but does not claim a size or throughput improvement. Other target/toolchain combinations can produce different sizes.

## Remaining candidates and dependencies

| Component | Candidate C# work | What a complete replacement requires |
| --- | --- | --- |
| `rpf-window` | Wheel normalization, bounded event queues, clipboard packet validation and transaction bookkeeping | Replace or bind the Rust-only `minifb`, `winit`, `softbuffer`, clipboard and Wayland integration; preserve Windows/macOS/Linux callbacks, thread ownership, popup capture and clipboard ownership. Pure helpers are currently called inside Rust, so translating them alone would leave duplicate implementations or add a new cross-language call boundary. |
| `rpf-media` | Session registry, playback clock/state, packet validation and FFmpeg calls | An AOT-safe FFmpeg C binding matching the pinned ABI, plus audio-device integration replacing `cpal`; exercise decode, seek, synchronization, device failure and resource teardown with actual media. FFmpeg itself remains a native dependency. |
| `rpf-viewport-native` | Matrix math, handle registries, frame/resource bookkeeping | A replacement for the Rust `wgpu` API and its resource/device model on Vulkan, Metal and D3D12. Match shader conventions, matrix narrowing, device-loss statuses, frame leases and rendering output. Copying CPU math alone does not replace the renderer. |
| `rpf-servo` | The first-party dynamic C API adapter, symbol resolution, event queues and request validation | This is a viable later whole-adapter migration because the engine already exposes C functions. Preserve optional exports, per-thread ownership, callback lifetimes, engine pinning, navigation/dialog/popup and text-input behavior, and validate against the actual pinned engine on each OS. The separate Servo engine extension sources patch Rust internals and still require Rust. |

These components are technically portable in varying degrees; retention does not mean C# cannot implement them. They are retained because replacing the surrounding engine/platform integration is necessary to validate an operational replacement. This change migrates the complete standalone geometry component rather than shipping disconnected copies of its peers' helpers.

## Validation contract

Validation must load the actual Native AOT shared library through `RPF.Native`, verify every advertised export, and exercise finite boundaries, all six nonfinite argument positions, both overflow axes, negative and zero extents, signed zero, subnormal values and floating-point rounding. A deterministic differential corpus compares the C# library with the original Rust implementation, which is retained as a test oracle rather than a production build input.

Publishing and execution on Windows x64 do not establish Linux, macOS or ARM64 execution. The repository native build command stages the same platform-specific filenames for packaging; each release RID still needs its own native host/toolchain and test run.

## Local results

- Windows x64 Native AOT publish succeeded with warnings treated as errors.
- The production native build/staging command also succeeded with `RUSTFLAGS=-D warnings`, including the separate window test-support library. Two conflicting Win32 module-handle declarations were corrected to use the same `HINSTANCE` type.
- The final staged DLL passed all 15 geometry TUnit tests without skips, including 40,000 finite point cases and 20,000 raw IEEE-754 argument sets compared with the unchanged original Rust implementation. ABI version and capability exports also matched.
- The same geometry suite also passed on .NET 8, 9, 10 and 11: 60 tests in total, including 240,000 differential comparisons across the four managed runtimes on Windows x64. The merged facade coverage was 100%, confirmed through the TUnit MCP server.
- The instrumented C# export source reached 12/12 covered lines and 22/22 covered branches, verified with the TUnit MCP coverage tools. This measures the linked managed source counterpart; the separately published Native AOT DLL was exercised by the behavioral tests rather than the managed coverage profiler.
- The focused artifact-provenance suite passed 47 tests; its Unix symbolic-link test skipped on Windows. The original SDK project also passed its provenance class before the additional missing-geometry-source test was added.
- The only WPF source edit is the user-approved .NET 8 alias correction from `System.Object` to `object` in `XamlTypeMapper.SchemaContext.cs`. Both resolve to the same CLR type; no WPF API signatures or managed geometry facade changed.
- The alias correction addresses the existing SST1121 analyzer error encountered by the broader checks. The full Release solution build then passed with zero warnings and zero errors across its configured target frameworks.
- After that successful build, the existing Windows scale-query suite passed 8/8 tests and the XAML type-mapper suite passed 36/36 tests across .NET 8, 9, 10 and 11, without skips. TUnit MCP tools inspected their coverage reports; these targeted checks do not claim full WPF implementation coverage.

Reproduction instructions for the Rust oracle and geometry tests are in [the fixture README](../tests/fixtures/native-geometry-rust/README.md). Run the focused provenance suite with `dotnet run --project validation/NativeAotGeometry/FocusedTests/NativeAssetProvenance.Tests.csproj -c Release`. Local reports are under `artifacts/test-results/native-final/` and `artifacts/test-results/provenance-focused/`.

The full build log is `artifacts/native-aot-solution-build-bounded.log`. Scale-query and mapper reports are under `artifacts/test-results/native-system-scale/` and `artifacts/test-results/xaml-type-mapper/` respectively; their execution logs are `artifacts/native-system-scale-tests.log` and `artifacts/xaml-type-mapper-tests.log`.
