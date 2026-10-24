# Rust to Native AOT C# assessment

Historical assessment date: 23 October 2026. Scope: the first-party sources then under `native/`, excluding generated Cargo output and historical validation snapshots.

The source layout and build recipes below describe that earlier revision. Current packages use managed provider implementations; the retired `native/` projects are not current build inputs. The Servo bridge now lives directly in `src/RPF.Browser.Servo` and needs neither a separate adapter library nor the former C cleanup shim. Its genuine-engine and Native AOT probes passed on Fedora Linux x64 for .NET 10 and 11; the external Servo engine remains a native dependency. Follow the [current provider guide](../src/RPF.Browser.Servo/README.md) and [current validation receipt](../validation/current/linux.md). The remaining assessment preserves historical observations and hashes rather than current build instructions.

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
| `rpf-servo` | The first-party dynamic C API adapter, symbol resolution, event queues and request validation | The whole first-party adapter has now been ported because the engine already exposes C functions. Preserve optional exports, per-thread ownership, callback lifetimes, engine pinning, navigation/dialog/popup and text-input behavior, and validate against the actual pinned engine on each OS. The separate Servo engine extension sources patch Rust internals and still require Rust. |

These components are technically portable in varying degrees; retention does not mean C# cannot implement them. They are retained because replacing the surrounding engine/platform integration is necessary to validate an operational replacement. The geometry component and first-party Servo adapter have complete replacement implementations; the remaining Rust backends still require platform or engine integration work.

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

## Servo adapter replacement

The geometry changes were committed as `f2d4f4b3` after rebasing onto the four upstream commits pulled before this next section. The Servo adapter C# implementation and build/provenance integration form the next separate update. All 42 original native export names are present exactly once. The seven original adapter Rust modules and pinned Cargo inputs are preserved unchanged under `tests/fixtures/servo-adapter-rust`; engine-extension Rust files remain part of the external engine build.

The Native AOT adapter publishes successfully on Windows x64 with warnings treated as errors. The user approved one documented SST1472 exception on the existing 11-parameter navigation ABI export, whose signature must remain unchanged. No other analyzer suppression was added.

The deterministic C engine fixture and preserved Rust oracle produce identical ABI transcripts, including lifecycle, optional exports, argument/error ordering, script completion, frame bytes and bounded event overflow/recovery. The 25 focused provenance tests also pass. These tests exercise an actual published C# native library, but synthetic fixture pixels do not validate browser rendering.

An additional native owner-thread exit test exposed a fail-fast during the first cleanup implementation: an OS storage destructor attempted managed re-entry after Native AOT thread state had been destroyed. The corrected lifecycle path uses a small statically linked C helper: OS destructors release native resources and guard engine callbacks without entering managed code. Managed registration cleanup occurs safely at later API boundaries, while thread state remains collectible. The cleanup test now passes, including callbacks attempted during view and runtime destruction. Genuine Servo engine execution and macOS/ARM64 execution have not been established for the new adapter. Linux x64 publication and one ABI/path-interop smoke test pass, but the full differential/lifecycle fixture remains Windows-only.

The need to avoid managed execution during OS thread detach is consistent with the [runtime maintainers' guidance](https://github.com/dotnet/runtime/issues/117538). Native TLS declarations must also retain each platform's actual key type; see [Apple's pthread types](https://github.com/apple-oss-distributions/libpthread/blob/main/include/sys/_pthread/_pthread_types.h).

Final Windows x64 results for this section:

- Native AOT publication and strict C shim compilation succeeded without warnings.
- All 32 focused TUnit tests passed against the final staged library, SHA256 `C8D88FEB49869C2553D59ADD80674541CFC45987581C2B5F436664A5E3D2FBEB` (1,185,280 bytes).
- All 136 existing managed Servo consumer tests passed across .NET 8–11 after staging that same native library into their output directories.
- The TUnit MCP server confirmed provenance coverage of 105/111 lines and 59/64 branches, plus complete notification-queue coverage. Managed coverage does not measure Native AOT machine code.
- The original Rust sources and Cargo inputs were verified unchanged against the production originals before moving them to the oracle fixture. Production no longer contains the Rust adapter crate; external engine-extension Rust sources remain.

Logs: `artifacts/servo-native-aot-publish-final.log`, `artifacts/servo-native-aot-final-tests.log`, `artifacts/servo-managed-consumer-final-tests.log`, and `artifacts/servo-native-aot-solution-build.log`. Differential transcripts are under `artifacts/oracle/servo-*transcript.txt` and `servo-*-thread-exit.txt`.

The full Release solution build passed with zero warnings and errors (8m51s). A subsequent native build-target correction creates the actual C object parent directory when intermediate outputs are isolated; both Windows and Linux Native AOT publications then passed, followed by the Windows suites above. This target-only correction does not change WPF API declarations.

WSL Ubuntu 24.04 Linux x64 also compiled the Unix cleanup shim with `-Wall -Wextra -Werror` and published the actual Native AOT shared library. Its SHA256 is `AA2879A872FCEA290496B0CFB2094C8A11927D8B98B0A7A8E2DDDB1513D4DA43`. The portable TUnit smoke test passed ABI version, packet layout, failed-open output initialization and OS error formatting. Linux validation isolated build outputs and used `MinVerSkip=true` to avoid slow Git metadata scans on the mounted Windows checkout. This is a smoke test, not Linux engine or teardown validation. Logs: `artifacts/servo-linux-aot-publish.log` and `artifacts/servo-linux-smoke-tests.log`.
