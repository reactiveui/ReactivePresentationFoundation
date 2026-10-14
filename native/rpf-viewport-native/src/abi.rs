//! Fixed-width private ABI. Keep the corresponding C header in sync.
use bytemuck::{Pod, Zeroable};

pub const VERSION: u32 = 1;
pub type Status = i32;
pub const OK: Status = 0;
pub const PENDING: Status = 1;
pub const INVALID_ARGUMENT: Status = -1;
pub const ABI_MISMATCH: Status = -2;
pub const WRONG_THREAD: Status = -3;
pub const STALE_HANDLE: Status = -4;
pub const STALE_REVISION: Status = -5;
pub const BUDGET_EXCEEDED: Status = -6;
pub const UNSUPPORTED: Status = -7;
pub const ADAPTER_UNAVAILABLE: Status = -8;
pub const DEVICE_LOST: Status = -9;
pub const GPU_FAILURE: Status = -10;
pub const BUSY: Status = -11;
pub const RESOURCE_IN_USE: Status = -12;
pub const MISSING_RESOURCE: Status = -13;
pub const INTERNAL_ERROR: Status = -14;

#[repr(C)]
#[derive(Clone, Copy, Debug, Default)]
pub struct Header {
    pub abi_version: u32,
    pub struct_size: u32,
}
impl Header {
    pub fn of<T>() -> Self {
        Self {
            abi_version: VERSION,
            struct_size: std::mem::size_of::<T>() as u32,
        }
    }
}
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct ContextDesc {
    pub header: Header,
    pub backend_mask: u32,
    pub force_fallback_adapter: u32,
    pub max_resident_bytes: u64,
    pub max_meshes: u32,
    pub max_materials: u32,
    pub max_textures: u32,
    pub max_instances: u32,
    pub max_lights: u32,
    pub max_viewports: u32,
    pub max_vertices_per_mesh: u32,
    pub max_indices_per_mesh: u32,
    pub max_texture_dimension: u32,
    pub max_viewport_dimension: u32,
    pub readback_slots_per_viewport: u32,
    pub max_wait_ms: u32,
    pub reserved: [u32; 2],
}
impl Default for ContextDesc {
    fn default() -> Self {
        Self {
            header: Header::of::<Self>(),
            backend_mask: 7,
            force_fallback_adapter: 0,
            max_resident_bytes: 256 * 1024 * 1024,
            max_meshes: 1024,
            max_materials: 1024,
            max_textures: 256,
            max_instances: 4096,
            max_lights: 32,
            max_viewports: 8,
            max_vertices_per_mesh: 1_000_000,
            max_indices_per_mesh: 3_000_000,
            max_texture_dimension: 8192,
            max_viewport_dimension: 4096,
            readback_slots_per_viewport: 3,
            max_wait_ms: 50,
            reserved: [0; 2],
        }
    }
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct Capabilities {
    pub header: Header,
    pub backend: u32,
    pub device_kind: u32,
    pub capability_flags: u64,
    pub device_generation: u64,
    pub adapter_vendor: u32,
    pub adapter_device: u32,
    pub max_texture_dimension: u32,
    pub max_buffer_bytes_low: u32,
    pub resident_bytes: u64,
    pub submitted_frames: u64,
    pub mesh_upload_bytes: u64,
    pub texture_upload_bytes: u64,
    pub rendered_frames: u64,
    pub draw_calls: u64,
    pub device_state: u32,
    pub reserved: u32,
    pub adapter_name_utf8: [u8; 128],
}
#[repr(C)]
#[derive(Clone, Copy, Debug, Pod, Zeroable)]
pub struct Vertex {
    pub position: [f32; 3],
    pub normal: [f32; 3],
    pub uv: [f32; 2],
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct MeshDesc {
    pub header: Header,
    pub handle: u64,
    pub revision: u64,
    pub vertices_address: u64,
    pub indices_address: u64,
    pub vertex_count: u32,
    pub index_count: u32,
    pub vertex_stride: u32,
    pub normal_mode: u32,
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct TextureDesc {
    pub header: Header,
    pub handle: u64,
    pub revision: u64,
    pub rgba_address: u64,
    pub width: u32,
    pub height: u32,
    pub row_stride: u32,
    pub reserved: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct MaterialLayer {
    pub kind: u32,
    pub reserved: u32,
    pub texture_handle: u64,
    pub color_linear_rgba: [f32; 4],
    pub ambient_linear_rgba: [f32; 4],
    pub specular_power: f32,
    pub reserved_tail: [u32; 3],
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct MaterialDesc {
    pub header: Header,
    pub handle: u64,
    pub revision: u64,
    pub layers_address: u64,
    pub layer_count: u32,
    pub layer_stride: u32,
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct ViewportDesc {
    pub header: Header,
    pub handle: u64,
    pub revision: u64,
    pub pixel_width: u32,
    pub pixel_height: u32,
    pub clear_linear_rgba: [f32; 4],
    pub reserved: [u32; 2],
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct CameraDesc {
    pub header: Header,
    pub viewport_handle: u64,
    pub revision: u64,
    pub view_row_major: [f64; 16],
    pub projection_row_major: [f64; 16],
}
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct Instance {
    pub object_id: u64,
    pub revision: u64,
    pub mesh_handle: u64,
    pub front_material_handle: u64,
    pub back_material_handle: u64,
    pub flags: u32,
    pub front_face_policy: u32,
    pub world_row_major: [f64; 16],
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct Removal {
    pub object_id: u64,
    pub revision: u64,
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct SceneDelta {
    pub header: Header,
    pub viewport_handle: u64,
    pub revision: u64,
    pub upserts_address: u64,
    pub removals_address: u64,
    pub upsert_count: u32,
    pub upsert_stride: u32,
    pub removal_count: u32,
    pub removal_stride: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct Light {
    pub kind: u32,
    pub reserved: u32,
    pub color_linear_rgb: [f32; 3],
    pub range: f32,
    pub position: [f32; 3],
    pub constant_attenuation: f32,
    pub direction: [f32; 3],
    pub linear_attenuation: f32,
    pub quadratic_attenuation: f32,
    pub inner_cone_degrees: f32,
    pub outer_cone_degrees: f32,
    pub reserved_tail: u32,
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct LightsDesc {
    pub header: Header,
    pub viewport_handle: u64,
    pub revision: u64,
    pub lights_address: u64,
    pub light_count: u32,
    pub light_stride: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct ImageLease {
    pub header: Header,
    pub frame_handle: u64,
    pub viewport_handle: u64,
    pub scene_revision: u64,
    pub camera_revision: u64,
    pub light_revision: u64,
    pub bytes_address: u64,
    pub byte_count: u64,
    pub pixel_width: u32,
    pub pixel_height: u32,
    pub row_stride: u32,
    pub reserved: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Debug)]
pub struct TextureLease {
    pub header: Header,
    pub frame_handle: u64,
    pub viewport_handle: u64,
    pub device_generation: u64,
    pub submission_serial: u64,
    pub pixel_width: u32,
    pub pixel_height: u32,
    pub backend: u32,
    pub format: u32,
}

pub fn validate_header<T>(header: Header) -> Result<(), Status> {
    if header.abi_version != VERSION || header.struct_size != std::mem::size_of::<T>() as u32 {
        Err(ABI_MISMATCH)
    } else {
        Ok(())
    }
}

/// The caller is responsible for readable memory. Arithmetic, alignment and stride
/// are checked here; no ABI can discover the provenance of arbitrary C pointers.
///
/// # Safety
/// For a nonempty array, `address` must identify initialized readable values of
/// `T` whose storage remains valid for the entire returned reference lifetime.
/// The caller must prevent mutation or deallocation while that reference exists.
pub unsafe fn array<'a, T>(address: u64, count: u32, stride: u32) -> Result<&'a [T], Status> {
    if stride as usize != std::mem::size_of::<T>() {
        return Err(ABI_MISMATCH);
    }
    let bytes = (count as usize)
        .checked_mul(stride as usize)
        .ok_or(INVALID_ARGUMENT)?;
    if bytes > isize::MAX as usize {
        return Err(INVALID_ARGUMENT);
    }
    if count == 0 {
        return Ok(&[]);
    }
    if address == 0
        || address > usize::MAX as u64
        || !(address as usize).is_multiple_of(std::mem::align_of::<T>())
    {
        return Err(INVALID_ARGUMENT);
    }
    (address as usize)
        .checked_add(bytes)
        .ok_or(INVALID_ARGUMENT)?;
    Ok(std::slice::from_raw_parts(
        address as *const T,
        count as usize,
    ))
}

/// Copies one caller-owned record after checking null and alignment.
///
/// # Safety
/// Any nonnull aligned `ptr` must identify an initialized readable `T` value
/// for the duration of this call, with no concurrent mutation of its storage.
pub unsafe fn input<T: Copy>(ptr: *const T) -> Result<T, Status> {
    if ptr.is_null() || !(ptr as usize).is_multiple_of(std::mem::align_of::<T>()) {
        return Err(INVALID_ARGUMENT);
    }
    Ok(ptr.read())
}
pub fn output_valid<T>(ptr: *mut T) -> Result<(), Status> {
    if ptr.is_null() || !(ptr as usize).is_multiple_of(std::mem::align_of::<T>()) {
        Err(INVALID_ARGUMENT)
    } else {
        Ok(())
    }
}
