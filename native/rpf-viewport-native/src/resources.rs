use crate::{
    abi::*,
    gpu::*,
    lifetime::{Budget, Charge},
    math,
};
use bytemuck::Zeroable;
use std::sync::Arc;
use wgpu::util::DeviceExt;

pub const SCALAR_LIMIT: f64 = 1_000_000.;
pub fn finite(values: &[f32]) -> Result<(), Status> {
    if values
        .iter()
        .all(|v| v.is_finite() && (*v as f64).abs() <= SCALAR_LIMIT)
    {
        Ok(())
    } else {
        Err(INVALID_ARGUMENT)
    }
}
pub fn color(values: &[f32; 4], opaque: bool) -> Result<(), Status> {
    if !values
        .iter()
        .all(|v| v.is_finite() && (0. ..=1.).contains(v))
    {
        return Err(INVALID_ARGUMENT);
    }
    if opaque && values[3] != 1. {
        return Err(UNSUPPORTED);
    }
    Ok(())
}
pub fn matrix(values: &[f64; 16]) -> Result<(), Status> {
    if !values
        .iter()
        .all(|v| v.is_finite() && v.abs() <= SCALAR_LIMIT)
    {
        return Err(INVALID_ARGUMENT);
    }
    math::gpu_columns(values)?;
    Ok(())
}
pub fn newer(revision: u64, old: u64) -> Result<(), Status> {
    if revision == 0 || revision <= old {
        Err(STALE_REVISION)
    } else {
        Ok(())
    }
}
pub fn validate_context(d: &ContextDesc) -> Result<(), Status> {
    validate_header::<ContextDesc>(d.header)?;
    if d.backend_mask == 0
        || d.backend_mask & !7 != 0
        || d.force_fallback_adapter > 1
        || d.reserved != [0; 2]
        || d.max_resident_bytes < 4096
        || d.max_resident_bytes > 16 * 1024 * 1024 * 1024
        || d.max_meshes == 0
        || d.max_meshes > 65536
        || d.max_materials == 0
        || d.max_materials > 65536
        || d.max_textures == 0
        || d.max_textures > 65536
        || d.max_instances == 0
        || d.max_instances > 65536
        || d.max_lights == 0
        || d.max_lights > 256
        || d.max_viewports == 0
        || d.max_viewports > 32
        || d.max_vertices_per_mesh == 0
        || d.max_vertices_per_mesh > 16_000_000
        || d.max_indices_per_mesh == 0
        || d.max_indices_per_mesh > 48_000_000
        || d.max_texture_dimension == 0
        || d.max_texture_dimension > 16384
        || d.max_viewport_dimension == 0
        || d.max_viewport_dimension > 16384
        || d.readback_slots_per_viewport == 0
        || d.readback_slots_per_viewport > 4
        || d.max_wait_ms > 1000
    {
        return Err(INVALID_ARGUMENT);
    }
    Ok(())
}
pub struct Mesh {
    pub revision: u64,
    pub vertex: wgpu::Buffer,
    pub index: wgpu::Buffer,
    pub index_count: u32,
    pub normal_mode: u32,
    pub _charge: Charge,
}
pub unsafe fn mesh(
    gpu: &Gpu,
    budget: &Arc<Budget>,
    config: &ContextDesc,
    d: &MeshDesc,
) -> Result<Arc<Mesh>, Status> {
    validate_header::<MeshDesc>(d.header)?;
    if d.vertex_count == 0
        || d.vertex_count > config.max_vertices_per_mesh
        || d.index_count == 0
        || d.index_count > config.max_indices_per_mesh
        || !d.index_count.is_multiple_of(3)
        || d.normal_mode > 1
    {
        return Err(INVALID_ARGUMENT);
    }
    let vertices = array::<Vertex>(d.vertices_address, d.vertex_count, d.vertex_stride)?;
    let indices = array::<u32>(d.indices_address, d.index_count, 4)?;
    for v in vertices {
        finite(&v.position)?;
        finite(&v.normal)?;
        finite(&v.uv)?;
        if d.normal_mode == 0 && v.normal.iter().all(|v| *v == 0.) {
            return Err(INVALID_ARGUMENT);
        }
    }
    if indices.iter().any(|i| *i >= d.vertex_count) {
        return Err(INVALID_ARGUMENT);
    }
    let bytes = vertices.len() as u64 * 32 + indices.len() as u64 * 4;
    if vertices.len() as u64 * 32 > gpu.device.limits().max_buffer_size
        || indices.len() as u64 * 4 > gpu.device.limits().max_buffer_size
    {
        return Err(BUDGET_EXCEEDED);
    }
    let charge = budget.reserve(bytes)?;
    gpu.checked(|| {
        let vertex = gpu
            .device
            .create_buffer_init(&wgpu::util::BufferInitDescriptor {
                label: Some("retained mesh vertices"),
                contents: bytemuck::cast_slice(vertices),
                usage: wgpu::BufferUsages::VERTEX,
            });
        let index = gpu
            .device
            .create_buffer_init(&wgpu::util::BufferInitDescriptor {
                label: Some("retained mesh indices"),
                contents: bytemuck::cast_slice(indices),
                usage: wgpu::BufferUsages::INDEX,
            });
        gpu.check()?;
        Ok(Arc::new(Mesh {
            revision: d.revision,
            vertex,
            index,
            index_count: d.index_count,
            normal_mode: d.normal_mode,
            _charge: charge,
        }))
    })
}
pub struct Texture {
    pub revision: u64,
    pub view: wgpu::TextureView,
    pub _texture: wgpu::Texture,
    pub _charge: Charge,
}
pub unsafe fn texture(
    gpu: &Gpu,
    budget: &Arc<Budget>,
    config: &ContextDesc,
    d: &TextureDesc,
) -> Result<Arc<Texture>, Status> {
    validate_header::<TextureDesc>(d.header)?;
    if d.reserved != 0
        || d.width == 0
        || d.height == 0
        || d.width > config.max_texture_dimension
        || d.height > config.max_texture_dimension
        || d.row_stride < d.width * 4
    {
        return Err(INVALID_ARGUMENT);
    }
    let bytes = (d.row_stride as u64)
        .checked_mul(d.height as u64)
        .ok_or(INVALID_ARGUMENT)?;
    if bytes > config.max_resident_bytes || bytes > u32::MAX as u64 {
        return Err(BUDGET_EXCEEDED);
    }
    let rgba = array::<u8>(d.rgba_address, bytes as u32, 1)?;
    for row in rgba.chunks_exact(d.row_stride as usize) {
        if row[..d.width as usize * 4]
            .as_chunks::<4>()
            .0
            .iter()
            .any(|p| p[3] != 255)
        {
            return Err(UNSUPPORTED);
        }
    }
    let charge = budget.reserve(d.width as u64 * d.height as u64 * 4)?;
    gpu.checked(|| {
        let texture = color_texture(
            &gpu.device,
            d.width,
            d.height,
            wgpu::TextureFormat::Rgba8UnormSrgb,
            wgpu::TextureUsages::TEXTURE_BINDING | wgpu::TextureUsages::COPY_DST,
        );
        gpu.queue.write_texture(
            texture.as_image_copy(),
            rgba,
            wgpu::TexelCopyBufferLayout {
                offset: 0,
                bytes_per_row: Some(d.row_stride),
                rows_per_image: Some(d.height),
            },
            extent(d.width, d.height),
        );
        let view = texture.create_view(&Default::default());
        gpu.check()?;
        Ok(Arc::new(Texture {
            revision: d.revision,
            view,
            _texture: texture,
            _charge: charge,
        }))
    })
}
pub struct Material {
    pub revision: u64,
    pub layers: Vec<MaterialLayer>,
    pub texture: Option<(u64, Arc<Texture>)>,
    pub bind: wgpu::BindGroup,
    pub _uniform: wgpu::Buffer,
    pub _charge: Charge,
}
pub fn material_values(layers: &[MaterialLayer]) -> Result<MaterialUniform, Status> {
    if layers.is_empty() || layers.len() > 3 {
        return Err(UNSUPPORTED);
    }
    let mut result = MaterialUniform::zeroed();
    let mut previous = None;
    for layer in layers {
        if layer.kind > 2 || layer.reserved != 0 || layer.reserved_tail != [0; 3] {
            return Err(INVALID_ARGUMENT);
        }
        color(&layer.color_linear_rgba, true)?;
        color(&layer.ambient_linear_rgba, true)?;
        if !layer.specular_power.is_finite() || !(0. ..=1024.).contains(&layer.specular_power) {
            return Err(INVALID_ARGUMENT);
        }
        if previous.is_some_and(|p| p >= layer.kind)
            || (layers.len() > 1 && layer.texture_handle != 0)
        {
            return Err(UNSUPPORTED);
        }
        previous = Some(layer.kind);
        result.info[1] += (1u32 << layer.kind) as f32;
        if layer.texture_handle != 0 {
            result.info[2] = (layer.kind + 1) as f32;
        }
        match layer.kind {
            0 => {
                result.diffuse = layer.color_linear_rgba;
                result.ambient = layer.ambient_linear_rgba;
            }
            1 => {
                result.specular = layer.color_linear_rgba;
                result.info[0] = layer.specular_power;
            }
            _ => result.emissive = layer.color_linear_rgba,
        }
    }
    Ok(result)
}
pub fn material(
    gpu: &Gpu,
    budget: &Arc<Budget>,
    revision: u64,
    layers: &[MaterialLayer],
    texture: Option<(u64, Arc<Texture>)>,
) -> Result<Arc<Material>, Status> {
    let values = material_values(layers)?;
    let charge = budget.reserve(80 + layers.len() as u64 * 64)?;
    gpu.checked(|| {
        let uniform = gpu.uniform("retained material", &values);
        let view = texture.as_ref().map_or(&gpu.white, |(_, t)| &t.view);
        let bind = gpu.material_bind(&uniform, view);
        gpu.check()?;
        Ok(Arc::new(Material {
            revision,
            layers: layers.to_vec(),
            texture,
            bind,
            _uniform: uniform,
            _charge: charge,
        }))
    })
}
pub struct DrawInstance {
    pub record: Instance,
    pub world_bind: wgpu::BindGroup,
    pub _world: wgpu::Buffer,
    pub _charge: Charge,
}
pub fn instance(
    gpu: &Gpu,
    budget: &Arc<Budget>,
    record: Instance,
    normal_mode: u32,
) -> Result<Arc<DrawInstance>, Status> {
    if record.object_id == 0
        || record.revision == 0
        || record.flags & !1 != 0
        || record.front_face_policy > 1
    {
        return Err(INVALID_ARGUMENT);
    }
    matrix(&record.world_row_major)?;
    let inverse = math::affine_inverse(&record.world_row_major)?;
    matrix(&inverse)?;
    let uniform = WorldUniform {
        matrix: math::gpu_columns(&record.world_row_major)?,
        normal: math::gpu_columns(&math::transpose(&inverse))?,
        info: [
            u32::from(math::determinant3(&record.world_row_major) < 0.),
            normal_mode,
            record.front_face_policy,
            0,
        ],
    };
    let charge = budget.reserve(144 + std::mem::size_of::<Instance>() as u64)?;
    gpu.checked(|| {
        let world = gpu.uniform("retained instance transform", &uniform);
        let bind = gpu.device.create_bind_group(&wgpu::BindGroupDescriptor {
            label: Some("retained instance"),
            layout: &gpu.world_layout,
            entries: &[wgpu::BindGroupEntry {
                binding: 0,
                resource: world.as_entire_binding(),
            }],
        });
        gpu.check()?;
        Ok(Arc::new(DrawInstance {
            record,
            world_bind: bind,
            _world: world,
            _charge: charge,
        }))
    })
}
pub fn light_values(light: &Light) -> Result<LightUniform, Status> {
    if light.kind > 3 || light.reserved != 0 || light.reserved_tail != 0 {
        return Err(INVALID_ARGUMENT);
    }
    finite(&light.color_linear_rgb)?;
    finite(&light.position)?;
    finite(&light.direction)?;
    finite(&[
        light.range,
        light.constant_attenuation,
        light.linear_attenuation,
        light.quadratic_attenuation,
        light.inner_cone_degrees,
        light.outer_cone_degrees,
    ])?;
    if light.color_linear_rgb.iter().any(|v| *v < 0.)
        || light.range < 0.
        || light.constant_attenuation < 0.
        || light.linear_attenuation < 0.
        || light.quadratic_attenuation < 0.
    {
        return Err(INVALID_ARGUMENT);
    }
    let mut direction = light.direction;
    if light.kind == 1 || light.kind == 3 {
        let norm = direction
            .iter()
            .map(|v| (*v as f64).powi(2))
            .sum::<f64>()
            .sqrt();
        if norm == 0. {
            return Err(INVALID_ARGUMENT);
        }
        for v in &mut direction {
            *v = (*v as f64 / norm) as f32;
        }
    }
    if light.kind >= 2
        && light.constant_attenuation == 0.
        && light.linear_attenuation == 0.
        && light.quadratic_attenuation == 0.
    {
        return Err(INVALID_ARGUMENT);
    }
    if light.kind == 3 && !(0. ..=light.outer_cone_degrees).contains(&light.inner_cone_degrees) {
        return Err(INVALID_ARGUMENT);
    }
    if light.kind == 3 && !(0. ..=180.).contains(&light.outer_cone_degrees) {
        return Err(INVALID_ARGUMENT);
    }
    Ok(LightUniform {
        color_kind: [
            light.color_linear_rgb[0],
            light.color_linear_rgb[1],
            light.color_linear_rgb[2],
            light.kind as f32,
        ],
        position_range: [
            light.position[0],
            light.position[1],
            light.position[2],
            light.range,
        ],
        direction_inner: [
            direction[0],
            direction[1],
            direction[2],
            (light.inner_cone_degrees.to_radians() * 0.5).cos(),
        ],
        attenuation_outer: [
            light.constant_attenuation,
            light.linear_attenuation,
            light.quadratic_attenuation,
            (light.outer_cone_degrees.to_radians() * 0.5).cos(),
        ],
    })
}

#[cfg(test)]
mod tests {
    use super::*;
    fn layer(kind: u32) -> MaterialLayer {
        MaterialLayer {
            kind,
            reserved: 0,
            texture_handle: 0,
            color_linear_rgba: [1.; 4],
            ambient_linear_rgba: [1.; 4],
            specular_power: 16.,
            reserved_tail: [0; 3],
        }
    }
    #[test]
    fn ordered_layers_are_preserved_and_unsupported_combinations_reject() {
        let value = material_values(&[layer(0), layer(1), layer(2)]).unwrap();
        assert_eq!(value.info[1], 7.);
        assert!(matches!(
            material_values(&[layer(2), layer(0)]),
            Err(UNSUPPORTED)
        ));
        assert!(matches!(
            material_values(&[layer(0), layer(0)]),
            Err(UNSUPPORTED)
        ));
        let mut texture = layer(0);
        texture.texture_handle = 1;
        assert!(matches!(
            material_values(&[texture, layer(1)]),
            Err(UNSUPPORTED)
        ));
        let mut transparent = layer(2);
        transparent.color_linear_rgba[3] = 0.5;
        assert!(matches!(material_values(&[transparent]), Err(UNSUPPORTED)));
    }
}
