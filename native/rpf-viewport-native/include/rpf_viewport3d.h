/* Copyright (c) 2019-2026 Chris Pulman and contributors. MIT licensed. */
#ifndef RPF_VIEWPORT3D_H
#define RPF_VIEWPORT3D_H
#include <stdint.h>
#ifdef __cplusplus
extern "C" {
#endif

/* Internal ABI, independent of public WPF object layout. Native 64-bit targets only.
   Records use natural 8-byte alignment, no packing. Every reserved field is zero.
   Addresses name caller-owned readable memory for the synchronous call only.
   Input records begin with {1,sizeof(record)}; array strides equal sizeof(record).
   All operations on a created context require its creating OS thread. */
#define RPF3D_ABI_VERSION UINT32_C(1)
#define RPF3D_BACKEND_VULKAN UINT32_C(1)
#define RPF3D_BACKEND_METAL UINT32_C(2)
#define RPF3D_BACKEND_DX12 UINT32_C(4)
#define RPF3D_INSTANCE_VISIBLE UINT32_C(1)
#define RPF3D_FRONT_RASTER_WINDING UINT32_C(0)
#define RPF3D_FRONT_PRESERVE_LOCAL_WINDING UINT32_C(1)
#define RPF3D_NORMALS_PROVIDED UINT32_C(0)
#define RPF3D_NORMALS_FLAT UINT32_C(1)
#define RPF3D_MATERIAL_DIFFUSE UINT32_C(0)
#define RPF3D_MATERIAL_SPECULAR UINT32_C(1)
#define RPF3D_MATERIAL_EMISSIVE UINT32_C(2)
#define RPF3D_LIGHT_AMBIENT UINT32_C(0)
#define RPF3D_LIGHT_DIRECTIONAL UINT32_C(1)
#define RPF3D_LIGHT_POINT UINT32_C(2)
#define RPF3D_LIGHT_SPOT UINT32_C(3)
#define RPF3D_DEVICE_OTHER UINT32_C(0)
#define RPF3D_DEVICE_INTEGRATED UINT32_C(1)
#define RPF3D_DEVICE_DISCRETE UINT32_C(2)
#define RPF3D_DEVICE_VIRTUAL UINT32_C(3)
#define RPF3D_DEVICE_CPU UINT32_C(4)
#define RPF3D_CAP_DEPTH UINT64_C(1)
#define RPF3D_CAP_INDEXED UINT64_C(2)
#define RPF3D_CAP_FRONT_BACK UINT64_C(4)
#define RPF3D_CAP_LIGHTING UINT64_C(8)
#define RPF3D_CAP_OPAQUE_TEXTURE UINT64_C(16)
#define RPF3D_CAP_OPAQUE_MATERIAL_LAYERS UINT64_C(32)
#define RPF3D_CAP_BGRA_IMAGE_LEASE UINT64_C(64)
#define RPF3D_CAP_PERSISTENT_RESOURCES UINT64_C(128)
#define RPF3D_CAP_SAME_DEVICE_TEXTURE_LEASE UINT64_C(256)
#define RPF3D_CAP_HARDWARE_ADAPTER UINT64_C(512)
/* No capabilities claim external GPU interop, transparency, MSAA, ID picking,
   native-window composition, WPF pixel equivalence, or zero-copy presentation. */

typedef int32_t Rpf3dStatus;
enum {
    RPF3D_OK = 0, RPF3D_PENDING = 1,
    RPF3D_INVALID_ARGUMENT = -1, RPF3D_ABI_MISMATCH = -2,
    RPF3D_WRONG_THREAD = -3, RPF3D_STALE_HANDLE = -4,
    RPF3D_STALE_REVISION = -5, RPF3D_BUDGET_EXCEEDED = -6,
    RPF3D_UNSUPPORTED = -7, RPF3D_ADAPTER_UNAVAILABLE = -8,
    RPF3D_DEVICE_LOST = -9, RPF3D_GPU_FAILURE = -10,
    RPF3D_BUSY = -11, RPF3D_RESOURCE_IN_USE = -12,
    RPF3D_MISSING_RESOURCE = -13, RPF3D_INTERNAL_ERROR = -14
};

typedef struct { uint32_t abi_version, struct_size; } Rpf3dHeader;
typedef struct {
    Rpf3dHeader header;
    uint32_t backend_mask, force_fallback_adapter;
    uint64_t max_resident_bytes;
    uint32_t max_meshes, max_materials, max_textures, max_instances;
    uint32_t max_lights, max_viewports, max_vertices_per_mesh, max_indices_per_mesh;
    uint32_t max_texture_dimension, max_viewport_dimension;
    uint32_t readback_slots_per_viewport, max_wait_ms;
    uint32_t reserved[2];
} Rpf3dContextDesc;
typedef struct {
    Rpf3dHeader header;
    uint32_t backend, device_kind;
    uint64_t capability_flags, device_generation;
    uint32_t adapter_vendor, adapter_device, max_texture_dimension, max_buffer_bytes_low;
    uint64_t resident_bytes, submitted_frames, mesh_upload_bytes, texture_upload_bytes;
    uint64_t rendered_frames, draw_calls;
    uint32_t device_state, reserved;
    uint8_t adapter_name_utf8[128];
} Rpf3dCapabilities;
typedef struct { float position[3], normal[3], uv[2]; } Rpf3dVertex;
typedef struct {
    Rpf3dHeader header;
    uint64_t handle, revision, vertices_address, indices_address;
    uint32_t vertex_count, index_count, vertex_stride, normal_mode;
} Rpf3dMeshDesc;
typedef struct {
    Rpf3dHeader header;
    uint64_t handle, revision, rgba_address;
    uint32_t width, height, row_stride, reserved;
} Rpf3dTextureDesc;
/* Colors are linear RGB. Alpha must be exactly 1 in v1 material layers.
   One layer supports an optional opaque sRGB RGBA8 texture. Opaque nontextured
   groups contain at most one layer of each kind, ordered diffuse/specular/emissive.
   Other combinations return UNSUPPORTED before replacing a good resource. */
typedef struct {
    uint32_t kind, reserved;
    uint64_t texture_handle;
    float color_linear_rgba[4], ambient_linear_rgba[4];
    float specular_power;
    uint32_t reserved_tail[3];
} Rpf3dMaterialLayer;
typedef struct {
    Rpf3dHeader header;
    uint64_t handle, revision, layers_address;
    uint32_t layer_count, layer_stride;
} Rpf3dMaterialDesc;
typedef struct {
    Rpf3dHeader header;
    uint64_t handle, revision;
    uint32_t pixel_width, pixel_height;
    float clear_linear_rgba[4];
    uint32_t reserved[2];
} Rpf3dViewportDesc;
/* Matrices are row-major f64 WPF row-vector values, depth 0..1 and RH -Z.
   World/view matrices must be finite invertible affine transforms in v1.
   Projection is supplied explicitly; the backend does not reinterpret FOV. */
typedef struct {
    Rpf3dHeader header;
    uint64_t viewport_handle, revision;
    double view_row_major[16], projection_row_major[16];
} Rpf3dCameraDesc;
typedef struct {
    uint64_t object_id, revision, mesh_handle, front_material_handle, back_material_handle;
    uint32_t flags, front_face_policy;
    double world_row_major[16];
} Rpf3dInstance;
typedef struct { uint64_t object_id, revision; } Rpf3dRemoval;
typedef struct {
    Rpf3dHeader header;
    uint64_t viewport_handle, revision, upserts_address, removals_address;
    uint32_t upsert_count, upsert_stride, removal_count, removal_stride;
} Rpf3dSceneDelta;
/* Directions are world-space rays from the light toward the scene. Range 0
   means unbounded; all other fields are finite. Cone angles are full degrees. */
typedef struct {
    uint32_t kind, reserved;
    float color_linear_rgb[3], range;
    float position[3], constant_attenuation;
    float direction[3], linear_attenuation;
    float quadratic_attenuation, inner_cone_degrees, outer_cone_degrees;
    uint32_t reserved_tail;
} Rpf3dLight;
typedef struct {
    Rpf3dHeader header;
    uint64_t viewport_handle, revision, lights_address;
    uint32_t light_count, light_stride;
} Rpf3dLightsDesc;
/* Image bytes are packed BGRA8 premultiplied sRGB, top row first. Their address
   remains valid until frame_release; no pointer is returned while PENDING. */
typedef struct {
    Rpf3dHeader header;
    uint64_t frame_handle, viewport_handle, scene_revision, camera_revision, light_revision;
    uint64_t bytes_address, byte_count;
    uint32_t pixel_width, pixel_height, row_stride, reserved;
} Rpf3dImageLease;
/* A real retained color-texture token, resolvable by a same-device Rust host.
   This is NOT an exported Vulkan/Metal/DX12 pointer or a Skia interop claim.
   Same-device consumers submit their queue work before releasing the frame. */
typedef struct {
    Rpf3dHeader header;
    uint64_t frame_handle, viewport_handle, device_generation, submission_serial;
    uint32_t pixel_width, pixel_height, backend, format;
} Rpf3dTextureLease;

Rpf3dStatus rpf3d_default_context_desc(Rpf3dContextDesc* output);
Rpf3dStatus rpf3d_context_create(const Rpf3dContextDesc* desc, uint64_t* output_context);
Rpf3dStatus rpf3d_context_capabilities(uint64_t context, Rpf3dCapabilities* output);
Rpf3dStatus rpf3d_context_last_error(uint64_t context, uint64_t utf8_address, uint32_t capacity, uint32_t* output_required);
Rpf3dStatus rpf3d_context_reset(uint64_t context);
/* Logical destruction invalidates scene/resource APIs immediately. Outstanding
   frame images remain valid. Acquired CPU-only vectors move without copying into
   an independent lease registry; they retain no GPU device or targets. Previously
   requested texture leases and pending frames retain GPU retirement state.
   frame_acquire_image/frame_release/poll route to the retirement registries on
   the original owner thread. A CPU-only image cannot upgrade to a texture after
   destruction (UNSUPPORTED). Poll returns
   PENDING while that registry still owns leases or unfinished GPU retirement.
   Final release plus completed retirement removes it. Repeated destroy is stale. */
Rpf3dStatus rpf3d_context_destroy(uint64_t context);
Rpf3dStatus rpf3d_mesh_upload(uint64_t context, const Rpf3dMeshDesc* desc, uint64_t* output_handle);
Rpf3dStatus rpf3d_texture_upload(uint64_t context, const Rpf3dTextureDesc* desc, uint64_t* output_handle);
Rpf3dStatus rpf3d_material_upload(uint64_t context, const Rpf3dMaterialDesc* desc, uint64_t* output_handle);
Rpf3dStatus rpf3d_resource_release(uint64_t context, uint64_t resource_handle);
Rpf3dStatus rpf3d_viewport_set(uint64_t context, const Rpf3dViewportDesc* desc, uint64_t* output_handle);
Rpf3dStatus rpf3d_viewport_release(uint64_t context, uint64_t viewport_handle);
Rpf3dStatus rpf3d_camera_set(uint64_t context, const Rpf3dCameraDesc* desc);
Rpf3dStatus rpf3d_lights_set(uint64_t context, const Rpf3dLightsDesc* desc);
Rpf3dStatus rpf3d_scene_delta(uint64_t context, const Rpf3dSceneDelta* desc);
Rpf3dStatus rpf3d_scene_clear(uint64_t context, uint64_t viewport_handle, uint64_t revision);
Rpf3dStatus rpf3d_render(uint64_t context, uint64_t viewport_handle, uint64_t* output_frame);
Rpf3dStatus rpf3d_frame_acquire_image(uint64_t context, uint64_t frame_handle, uint32_t wait_ms, Rpf3dImageLease* output);
Rpf3dStatus rpf3d_frame_acquire_texture(uint64_t context, uint64_t frame_handle, Rpf3dTextureLease* output);
Rpf3dStatus rpf3d_frame_release(uint64_t context, uint64_t frame_handle);
Rpf3dStatus rpf3d_poll(uint64_t context);

#ifdef __cplusplus
}
#endif
#endif
