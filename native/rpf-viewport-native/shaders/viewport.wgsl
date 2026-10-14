// Independently authored. Opaque linear lighting, explicit sRGB/premultiplied output.
struct Camera { view_projection: mat4x4<f32>, eye: vec4<f32>, info: vec4<u32> }
struct World { transform: mat4x4<f32>, normal_transform: mat4x4<f32>, info: vec4<u32> }
struct Material { diffuse: vec4<f32>, ambient: vec4<f32>, specular: vec4<f32>, emissive: vec4<f32>, info: vec4<f32> }
struct Light { color_kind: vec4<f32>, position_range: vec4<f32>, direction_inner: vec4<f32>, attenuation_outer: vec4<f32> }
@group(0) @binding(0) var<uniform> camera: Camera;
@group(0) @binding(1) var<storage, read> lights: array<Light>;
@group(1) @binding(0) var<uniform> world: World;
@group(2) @binding(0) var<uniform> front: Material;
@group(2) @binding(1) var front_texture: texture_2d<f32>;
@group(2) @binding(2) var front_sampler: sampler;
@group(3) @binding(0) var<uniform> back: Material;
@group(3) @binding(1) var back_texture: texture_2d<f32>;
@group(3) @binding(2) var back_sampler: sampler;

struct VertexIn { @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) uv: vec2<f32> }
struct VertexOut { @builtin(position) clip: vec4<f32>, @location(0) position: vec3<f32>, @location(1) normal: vec3<f32>, @location(2) uv: vec2<f32> }
@vertex fn vs_main(vertex: VertexIn) -> VertexOut {
    var output: VertexOut;
    let position = world.transform * vec4<f32>(vertex.position, 1.0);
    output.clip = camera.view_projection * position;
    output.position = position.xyz;
    output.normal = (world.normal_transform * vec4<f32>(vertex.normal, 0.0)).xyz;
    output.uv = vertex.uv;
    return output;
}
fn unit(v: vec3<f32>) -> vec3<f32> {
    let scale = max(max(abs(v.x), abs(v.y)), abs(v.z));
    if scale == 0.0 { return vec3<f32>(0.0); }
    let q = v / scale;
    return q * inverseSqrt(dot(q, q));
}
fn encode_srgb(rgb: vec3<f32>) -> vec3<f32> {
    let v = clamp(rgb, vec3<f32>(0.0), vec3<f32>(1.0));
    return select(1.055 * pow(v, vec3<f32>(1.0 / 2.4)) - 0.055, 12.92 * v, v <= vec3<f32>(0.0031308));
}
@fragment fn fs_main(vertex: VertexOut, @builtin(front_facing) raster_front: bool) -> @location(0) vec4<f32> {
    // Sample before divergent facing decisions, so texture derivatives are uniform.
    let front_texel = textureSample(front_texture, front_sampler, vertex.uv);
    let back_texel = textureSample(back_texture, back_sampler, vertex.uv);
    let derivative_normal = unit(cross(dpdy(vertex.position), dpdx(vertex.position)));
    let mirrored = (world.info.x ^ camera.info.x) != 0u;
    let effective_front = raster_front != (world.info.z != 0u && mirrored);
    var material = back;
    var texel = back_texel;
    if effective_front { material = front; texel = front_texel; }
    let mask = u32(material.info.y);
    if mask == 0u { discard; }
    var n = unit(vertex.normal);
    if world.info.y != 0u {
        n = select(-derivative_normal, derivative_normal, raster_front);
    }
    if !effective_front { n = -n; }
    let view_direction = unit(camera.eye.xyz - vertex.position);
    var diffuse = material.diffuse.rgb;
    var ambient = material.ambient.rgb;
    var specular = material.specular.rgb;
    var emissive = material.emissive.rgb;
    let textured_kind = u32(material.info.z);
    if textured_kind == 1u { diffuse *= texel.rgb; ambient *= texel.rgb; }
    if textured_kind == 2u { specular *= texel.rgb; }
    if textured_kind == 3u { emissive *= texel.rgb; }
    var rgb = emissive;
    for (var i = 0u; i < camera.info.y; i += 1u) {
        let light = lights[i];
        let kind = u32(light.color_kind.w);
        if kind == 0u { rgb += ambient * light.color_kind.rgb; continue; }
        var toward_light = -light.direction_inner.xyz;
        var intensity = 1.0;
        if kind >= 2u {
            let displacement = light.position_range.xyz - vertex.position;
            let distance = length(displacement);
            if light.position_range.w > 0.0 && distance > light.position_range.w { continue; }
            toward_light = unit(displacement);
            let a = light.attenuation_outer;
            intensity = 1.0 / max(a.x + a.y * distance + a.z * distance * distance, 0.00000001);
            if kind == 3u {
                let cone = dot(-toward_light, light.direction_inner.xyz);
                let outer = a.w;
                let inner = light.direction_inner.w;
                if cone < outer { continue; }
                if inner > outer { intensity *= clamp((cone - outer) / (inner - outer), 0.0, 1.0); }
            }
        }
        let normal_light = max(dot(n, toward_light), 0.0);
        var response = diffuse * normal_light;
        if normal_light > 0.0 && (mask & 2u) != 0u {
            let normal_half = max(dot(n, unit(toward_light + view_direction)), 0.0);
            if normal_half > 0.0 { response += specular * pow(normal_half, material.info.x); }
        }
        rgb += response * light.color_kind.rgb * intensity;
    }
    return vec4<f32>(encode_srgb(rgb), 1.0);
}
