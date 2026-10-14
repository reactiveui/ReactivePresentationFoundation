# Portable SDK media and Viewport3D integration — Partial

A portable executable using the RPF SDK can register the independently authored Rust media and viewport providers automatically. This setup preserves existing Rust window/input/clipboard, Skia text/image rendering and Baml component loading. The managed adapters are included by default for portable Exe/WinExe projects; set `RPFEnableMedia=false` or `RPFEnableViewport3D=false` to exclude one. Native WindowsWpf projects and portable libraries receive no automatic provider dependencies or registration.

Registration creates lazy managed providers only. It does not load FFmpeg, open an audio device, create a GPU context or start a native actor. A missing engine or unavailable device fails when that feature is used. Already installed custom providers remain untouched and remain caller-owned. Replacing a registered default does not transfer its admitted sessions or disposal responsibility to the replacement; the bootstrap retires its own defaults at application shutdown.

The generated application wrapper owns the actual constructor, markup initialization and Run lifecycle. It admits a genuine `PresentationRuntime.BeginApplicationConstruction()` token before bootstrap initialization and calls that token's real constructor factory. The independently authored Application base constructor publishes the genuine instance, so constructor-shown windows join its actual ownership even when the derived constructor later throws. Token admission rejects existing caller-owned applications before providers, host configuration or dispatcher cleanup are touched. The wrapper retrieves only its admitted token's owned instance, preserves the first constructor/application exception and attempts every mandatory application, provider and dispatcher cleanup. Windows created in derived field initializers before base publication remain protected by their genuine dispatcher host lifetime; dispatcher shutdown releases them even when the token has no published Application. These requirements depend on the separately composed construction/dispatcher foundation, not reflection or a fabricated partial Application.

Reentrant or concurrent generated Run calls are rejected before they can retire another invocation's providers. Media cancellation/release runs asynchronously away from owner callbacks. Viewport callbacks detach on their source owner before actual context/frame ownership retirement is awaited. The published `TryGetValue` viewport acquisition fast path is preserved. A final ten-second wait bounds the caller; timeout is a real cleanup failure (the earlier application failure still takes precedence when present) and does not establish that all native work has stopped. Independently held frames remain valid and must be released by their consumers; viewport leases can keep retirement pending. No backend can promise a universal termination bound for blocked FFmpeg/filesystem/device/driver work. Completion means the managed actor loop and its owned native resources have retired; it is not a synchronous operating-system thread join. Neither timeout nor a still-held viewport lease is reported as completed leak-free shutdown.

## Actual native input

Managed provider packages do not imply bundled engine binaries. The existing BuildTools source/binary provenance remains exclusively for window and geometry; its manifest does not certify media or viewport modules. Optional engine binaries are supplied through an explicit external root containing direct RID subdirectories:

```
reviewed-native/
  linux-x64/librpf_media.so
  linux-x64/librpf_viewport_native.so
  linux-arm64/...
  win-x64/rpf_media.dll
  win-x64/rpf_viewport_native.dll
  osx-arm64/librpf_media.dylib
  osx-arm64/librpf_viewport_native.dylib
```

Only include modules actually built and reviewed for those targets. Supported directory names are win/linux/osx with x64 or arm64. This layout is an input convention, not evidence that any Windows/macOS or ARM build has run. No engine binary is supplied by the source proposal. For an application selecting an actually prepared Linux RID:

```xml
<PropertyGroup>
  <RuntimeIdentifier>linux-x64</RuntimeIdentifier>
  <RPFOptionalNativeAssetsRoot>/absolute/reviewed-native</RPFOptionalNativeAssetsRoot>
  <RPFOptionalNativeNoticesRoot>/absolute/configuration-notices</RPFOptionalNativeNoticesRoot>
</PropertyGroup>
```

SDK validation rejects an absent/unsupported RID, missing enabled engine, missing declared dependency or absent/empty notices input. It copies selected modules beside their owning assemblies for the first-party resolver and preserves actual notices under `licenses/optional-native`. Additional dynamically linked modules are explicit `RPFOptionalNativeDependency` items; the SDK does not guess FFmpeg versions or pull system libraries into an application. A notices path is an input requirement, not a legal or authenticity certification. Publisher validation must record hashes, source revision, toolchain, target/linkage configuration and every distributed dependency.

The same explicit root/notices properties opt into native assets when directly packing the Media.Rust or Viewport.Rust adapter; otherwise they remain managed-only packages. Repository Build's child MSBuild processes can receive these properties as explicit environment properties. The ordinary window/geometry snapshot continues unchanged and must not be relabeled as an optional-engine provenance manifest. Package/project lists include both managed adapters without claiming a six-RID engine bundle. Do not publish copied test binaries or placeholders as production native payloads.

## Licenses and scope

RPF-authored engine/adapter/shader source is MIT-licensed. FFmpeg licensing depends on its actual LGPL/GPL configuration and linked codecs; a library's filename is not enough to classify it. CPAL and platform audio dependencies retain their own licenses. Viewport dependencies include the configured wgpu/bytemuck/pollster graph and platform loaders/drivers. Use the existing [media guide](native-media.md), [viewport guide](native-viewport.md) and native dependency inventories, then prepare configuration-specific license texts, notices and provenance for the exact distributed bytes. A source inventory alone does not certify a separately built binary or permit omission of required notices.

The current forward MediaClock transport binding remains part of the actual runtime: genuine clock control selects transport/seek while provider acknowledgement supplies actual position. This integration does not add synchronized audio slip, unsupported shaders/material modes, GPU zero-copy Skia composition or all WPF behavior. Existing Linux engine correctness and managed fixture evidence remain attributed to their actual revisions. This final SDK composition is source-only; generated constructor/active-provider shutdown, dashboard rendering and native asset publication require new gates. Windows/macOS/device-audio/hardware and additional RID execution remain separate evidence requirements. A missing unused optional native module does not fail bootstrap startup; actual feature use can fail, and an explicitly selected external payload must satisfy its declared build-time inputs.
