# Independent native Viewport3D stage

This standalone Rust cdylib/rlib is staged outside the repository build graph.
It contains an actual persistent offscreen wgpu renderer, an independently
authored WGSL shader, and a versioned internal C ABI. No rendering program,
build, test, installation, or dependency resolver was run by the author.
The parent integration gate must verify the pinned wgpu API signatures, WGSL
validation, adapter availability and native execution before production use.

The author read only the supplied independently written concept/API analysis
and public math/API contracts. No viewport-lib, rsmedia, or Microsoft WPF
implementation source, shaders, fixtures, assets, or dependencies were read
or copied. `provenance.json` identifies the allowed analysis and stage base.
wgpu/bytemuck/pollster are standard dependencies, independent of those guides.

## Integration boundary

`include/rpf_viewport3d.h` is the exact v1 C record/function contract.
`src/abi.rs` mirrors it with `repr(C)` and fixed-width integer fields. Only
64-bit native targets are accepted. Input records use version 1 and exact
record sizes, natural alignment, zero reserved fields, and exact array strides.
The caller owns readable input memory throughout a synchronous call. Address
arithmetic and alignment can be validated; arbitrary foreign pointer provenance
cannot. Outputs are written only on success. `Pending` never returns image bytes.

All calls for a context, including release/poll/reset, require its creating
OS thread. Managed callers must dispatch retirement back to that thread. Do
not free an acquired image until the corresponding native frame is released.
Context destruction logically invalidates scene/resource operations immediately
and moves outstanding frames to separate retirement registries. Acquired CPU-only
images move their vectors and budget charges without changing addresses, retaining
no GPU device, target or resource cache. Pending work and previously requested GPU
texture leases retain only their necessary renderer retirement state. Image and
texture acquire/release, same-device resolution, and poll continue to resolve that
registry on the original owner thread. Existing pixels survive logical context
destruction until final release. Retirement poll returns `Pending` while acquired
frames or GPU retirement remain, then success when the registry is removed;
subsequent calls are stale. A retired CPU-only image cannot acquire a new GPU
texture. Reset still returns `Busy` with outstanding leases.
A caller must keep the native module loaded while a
context or an adapter-startup worker exists. Do not recursively call the ABI
from the same-device composition callback.

Shared per-context meshes/materials/textures use opaque tagged handles whose
device generations are globally unique and never wrap. Their low identity
counter is never reused, so an old handle cannot become a newer resource.
Each resource has an independently increasing nonzero revision. `handle=0`
creates; otherwise upload replaces that same resource only after a complete
candidate passes validation and scoped GPU validation/allocation checks.
Texture updates also transactionally refresh dependent material bindings.
Mesh normal-mode updates refresh only dependent instance uniforms. Rejected
transfers leave old resources and instance records in place.

Viewports have independent resize, scene, camera and light revisions. Scene
deltas validate every record, dependency and duplicate identity before the first
GPU mutation; they prepare all instance candidates before publication. Removed
object revisions retain bounded tombstones until scene clear or replacement.
`scene_clear` establishes a new scene revision and resets its object identities.
Camera-only changes reuse GPU meshes, materials and instance buffers. Static
draw preparation allocates small temporary ID/reference arrays; it never copies
mesh vertices or texture pixels. There is no automatic application/render loop.

## Rendering slice and explicit limits

- Native Vulkan, Metal or DX12, one opaque triangle pipeline, indexed u32 meshes,
  actual persistent Depth32Float attachments, depth clear 1 / compare Less,
  depth writes, supplied 0..1 clipping and perspective interpolation.
- Double row-major WPF row-vector camera/world matrices narrow at the validated
  GPU boundary. RH -Z projection is supplied explicitly, including horizontal-FOV
  and infinite-perspective-far matrices from the managed camera foundation.
  WPF rows become GPU columns for the transposed matrix; no double transpose.
  World/view transforms must be finite, invertible and affine. Singular and
  projective object/view transforms are unsupported. Scalars, matrix entries
  and inverse entries are bounded in magnitude by 1e6 in v1 for finite shader
  arithmetic; managed public setters can still retain broader WPF values.
- Supplied inverse-transpose normals or explicit flat normals; independent front
  and back material gates, with missing material discarding that face. Raw raster
  winding is supported. The optional preserve-local policy compensates affine
  world/view reflections; exotic MatrixCamera projection reflections continue
  to affect raster winding and are not claimed as a WPF oracle match.
- Ambient, directional, point and spot lights; world-space light rays; point/spot
  nonnegative attenuation and optional range, full cone angles, Lambert diffuse,
  Blinn half-vector specular, and emissive contributions. Colors are supplied
  linear; output encodes sRGB then premultiplies, including fractional clear alpha.
- A single opaque material layer may use one opaque RGBA8 sRGB image texture,
  clamped/linear sampled. Texture alpha must be 255. An opaque nontextured group
  supports at most one diffuse/specular/emissive layer in that order, retaining
  the actual layer records and adding their supported contributions. Reordered,
  repeated, textured multilayer, translucent or unknown combinations return
  `Unsupported`; no general WPF material-group compositing equivalence is claimed.
- No MSAA, translucent geometry/sorting, ImageBrush tiling/transforms, arbitrary
  visual/gradient brushes, imported external textures, skinning, GPU ID picking,
  native-window compositor or exported platform texture handle. CPU double BVH
  picking is implemented by the separate managed viewport foundation.

## Frames, accounting and future composition

Each viewport has a bounded persistent slot ring. Every slot owns its color
texture, GPU readback buffer and packed CPU BGRA image; a lease pins that slot
so a subsequent render cannot overwrite it. Shared depth is safe under the
single queue's ordered submissions. Resize/detach retains old target sets only
while their frames exist. Frames retain submitted resource generations until
GPU completion, not managed UI objects or caller input arrays. Canceled frames
invalidate their handle immediately and retire asynchronously; unique callback
signals prevent a delayed mapping callback from completing a reused slot.

The resident budget covers payloads for vertices, indices, textures, material
layers, uniforms, depth/color targets, padded GPU staging, packed CPU images,
retired resources and temporary identity validation. Bounded configuration
limits control host maps, draw-reference arrays and tombstones. Driver/pipeline
internal allocations and host allocator overhead are not measurable through
this payload counter and are not claimed as an exact process/GPU-memory total.

Image leases are top-first, packed BGRA8 **premultiplied sRGB**. They are distinct
from straight RGBA video frames. Map completion is polled nonblocking; each
acquire waits no longer than the configured deadline (0..1000 ms) and otherwise
returns `Pending`. Device errors return failure; already acquired CPU bytes
remain valid until release. Scoped candidate validation settles with a 100 ms
host deadline. Adapter/device initialization uses one bounded worker and a
10 second host receive deadline. A hung native driver cannot be forcibly killed
in-process; the worker owns copied configuration and destroys abandoned results
when it eventually completes. This is not a hard real-time driver guarantee.

`TextureLease.format=1` denotes Bgra8Unorm whose RGB is already sRGB encoded.
`with_gpu_frame` resolves the retained device/queue/view for an actual same-device
Rust consumer. Consumer queue work must be submitted before frame release.
It provides the architecture seam for future GPU composition; it does not export
Vulkan/Metal/DX12 pointers or imply Skia interoperability. The current CPU desktop
framebuffer requires readback and a row copy. There is no zero-copy, WPF speed,
adapter performance, or pixel-oracle equivalence claim.

## Parent-owned acceptance gates

The ordinary CPU tests check ABI sizes/addresses, matrix translation and
nonuniform inversion, handle generations, retired allocation ownership, and
unsupported layer combinations. Eight ignored integration tests require a real
fallback Vulkan adapter; they assert known pixel/depth values, reflection and
asymmetric transforms, supported lighting, opaque textures, specular layer math,
near/far clipping, camera-only upload counters, wrong-thread rejection,
generation reset, canceled mapping retirement, independent resized/multi-viewport
leases and budget/invalid-transfer rollback. An additional ignored unit test
uses the actual `Device::destroy` path to check lost-device/reset behavior.

Run ignored GPU fixtures explicitly after capability probing; they fail rather
than silently succeed when no adapter exists. A CPU/llvmpipe result is useful
execution evidence but not hardware-performance evidence. Vulkan/Metal/DX12
platform packaging, loader diagnostics, Cargo.lock generation, normal CPU gates,
software-adapter execution and hardware-adapter gates remain parent-owned. A
ninth integration fixture explicitly destroys the live context while holding an
independent image, verifies readable/reacquirable pixels, rejects off-thread final
release, and verifies final release retires the old registry entry.
