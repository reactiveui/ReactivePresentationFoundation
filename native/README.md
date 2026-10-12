# RPF Rust native components

All native code authored here is Rust. `rpf-native` is a dependency-free geometry ABI foundation; `rpf-window` provides the current minifb window/pixel host. SkiaSharp and HarfBuzz remain external native dependencies.

```text
dotnet run tools/Build.cs -- native --rid win-x64 --toolchain stable-x86_64-pc-windows-gnu
```

Rust's Windows MSVC target requires Visual Studio linker libraries and the Windows SDK. The GNU toolchain includes its linker and works on this machine without administrator installation. RustRover alone does not install MSVC dependencies. On other hosts, install the normal platform toolchain. GitHub Actions builds six native asset sets and verifies runtime behavior on Windows, Linux and macOS.

Each native build writes `artifacts/native/{rid}/native-manifest.json` after both production libraries are copied. The manifest binds the RID and SHA256 digests of `rpf_native` and `rpf_window` to a source fingerprint covering both crates' `src` trees, `Cargo.toml`, `Cargo.lock`, and any `build.rs`. Paths use forward slashes, files are sorted ordinally, and UTF-8 text line endings are normalized to LF so Windows and Unix checkouts agree.

Packaging validates the complete manifest and both binary digests before using an artifact set. `--require-all-native` rejects any missing, stale, mixed or modified RID. `--allow-partial-native` reports skipped invalid RIDs and packages only a separate validated snapshot, preserving existing native artifacts. Rebuild stale RIDs from the current source; copying a manifest onto an older binary is not a replacement for rebuilding it. These digests detect inconsistent artifacts; they do not establish a trusted external build origin or replace code signing.

## Geometry ABI version 1

| Export | Return | Contract |
| --- | --- | --- |
| `rpf_abi_version()` | `uint32_t` | 1 |
| `rpf_capabilities()` | `uint32_t` | Bit 0: rectangle hit testing |
| `rpf_rect_contains(x, y, width, height, px, py)` | `int32_t` | Six doubles; -1 invalid, 0 outside, 1 inside |

Rectangles include left/top edges and exclude right/bottom edges. Zero-size rectangles are empty. Negative extents, non-finite values and overflowed bounds are invalid. This ABI allocates no resources and exposes no handles.

## Preliminary window ABI

The `rpf_window_*` exports create, poll, present, close, set topmost and drain ordered pointer packets. Windows are owned by their creating thread and referenced through opaque `uint64_t` handles. UTF-8 titles and pixel buffers are borrowed for the call, never retained. Pixel presentation uses 0x00RRGGBB values. Polling reports client dimensions, pointer position/buttons and open state. Windows pointer packets preserve press/release ordering across frame boundaries.

The C# adapter owns the portable WPF presentation source, layout/dispatcher pump and bounded Skia CPU bitmap. Rust owns the native window. Invalid handles, null buffers and invalid dimensions are covered by TUnit calls through the real DLL. Release panic behavior aborts rather than unwinds through C. The window ABI needs versioning before stabilization; keyboard/IME, DPI, complete multi-window/modal behavior and non-Windows event parity remain further work.
