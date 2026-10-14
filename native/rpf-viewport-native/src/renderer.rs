use crate::{
    abi::*,
    frames::*,
    gpu::*,
    lifetime::*,
    math,
    resources::{self, *},
};
use bytemuck::Zeroable;
use std::{
    collections::{HashMap, HashSet},
    sync::{
        atomic::{AtomicU8, Ordering},
        Arc,
    },
    thread::ThreadId,
    time::{Duration, Instant},
};

pub struct Viewport {
    pub revision: u64,
    pub clear: [f32; 4],
    pub targets: Option<Arc<Targets>>,
    pub camera_revision: u64,
    pub light_revision: u64,
    pub scene_revision: u64,
    pub camera: CameraUniform,
    pub camera_buffer: wgpu::Buffer,
    pub lights_buffer: wgpu::Buffer,
    pub camera_bind: wgpu::BindGroup,
    pub instances: HashMap<u64, Arc<DrawInstance>>,
    pub tombstones: HashMap<u64, u64>,
    pub _charge: Charge,
}
pub struct Renderer {
    pub owner: ThreadId,
    pub config: ContextDesc,
    pub gpu: Gpu,
    pub budget: Arc<Budget>,
    pub handles: Handles,
    pub meshes: HashMap<u64, Arc<Mesh>>,
    pub textures: HashMap<u64, Arc<Texture>>,
    pub materials: HashMap<u64, Arc<Material>>,
    pub viewports: HashMap<u64, Viewport>,
    pub frames: HashMap<u64, Frame>,
    pub retired: Vec<Frame>,
    pub empty: Arc<Material>,
    pub serial: u64,
    pub mesh_bytes: u64,
    pub texture_bytes: u64,
    pub rendered: u64,
    pub draws: u64,
    pub last_error: String,
}
impl Renderer {
    pub fn create(config: ContextDesc) -> Result<Self, Status> {
        validate_context(&config)?;
        let epoch = next_epoch()?;
        let budget = Budget::new(config.max_resident_bytes);
        let gpu = Gpu::create(config, budget.clone())?;
        let charge = budget.reserve(80)?;
        let uniform = gpu.uniform("absent material", &MaterialUniform::zeroed());
        let bind = gpu.material_bind(&uniform, &gpu.white);
        let empty = Arc::new(Material {
            revision: 0,
            layers: Vec::new(),
            texture: None,
            bind,
            _uniform: uniform,
            _charge: charge,
        });
        Ok(Self {
            owner: std::thread::current().id(),
            config,
            gpu,
            budget,
            handles: Handles::new(epoch),
            meshes: HashMap::new(),
            textures: HashMap::new(),
            materials: HashMap::new(),
            viewports: HashMap::new(),
            frames: HashMap::new(),
            retired: Vec::new(),
            empty,
            serial: 0,
            mesh_bytes: 0,
            texture_bytes: 0,
            rendered: 0,
            draws: 0,
            last_error: String::new(),
        })
    }
    pub fn owner(&self) -> Result<(), Status> {
        if self.owner == std::thread::current().id() {
            Ok(())
        } else {
            Err(WRONG_THREAD)
        }
    }
    pub fn ready(&self) -> Result<(), Status> {
        self.owner()?;
        self.gpu.check()
    }
    fn viewport(&self, h: u64) -> Result<&Viewport, Status> {
        self.viewports.get(&h).ok_or(STALE_HANDLE)
    }
    fn viewport_mut(&mut self, h: u64) -> Result<&mut Viewport, Status> {
        self.viewports.get_mut(&h).ok_or(STALE_HANDLE)
    }
    fn resource_revision(&self, h: u64, kind: u8) -> Result<u64, Status> {
        if !self.handles.accepts(h, kind) {
            return Err(STALE_HANDLE);
        }
        match kind {
            1 => self.meshes.get(&h).map(|r| r.revision),
            2 => self.materials.get(&h).map(|r| r.revision),
            3 => self.textures.get(&h).map(|r| r.revision),
            _ => None,
        }
        .ok_or(STALE_HANDLE)
    }
    fn check_upload(
        &self,
        h: u64,
        revision: u64,
        kind: u8,
        count: usize,
        max: u32,
    ) -> Result<(), Status> {
        newer(
            revision,
            if h == 0 {
                0
            } else {
                self.resource_revision(h, kind)?
            },
        )?;
        if h == 0 && count >= max as usize {
            return Err(BUDGET_EXCEEDED);
        }
        Ok(())
    }
    pub unsafe fn mesh_upload(&mut self, d: MeshDesc) -> Result<u64, Status> {
        self.ready()?;
        validate_header::<MeshDesc>(d.header)?;
        self.check_upload(
            d.handle,
            d.revision,
            1,
            self.meshes.len(),
            self.config.max_meshes,
        )?;
        let candidate = resources::mesh(&self.gpu, &self.budget, &self.config, &d)?;
        // Normal mode belongs to the mesh. Refresh only affected instance uniforms
        // atomically when a revision switches supplied normals/flat shading.
        let mut replacements = Vec::new();
        for (&vh, v) in &self.viewports {
            for (&id, i) in &v.instances {
                if i.record.mesh_handle == d.handle
                    && self
                        .meshes
                        .get(&d.handle)
                        .is_some_and(|old| old.normal_mode != d.normal_mode)
                {
                    replacements.push((
                        vh,
                        id,
                        resources::instance(&self.gpu, &self.budget, i.record, d.normal_mode)?,
                    ));
                }
            }
        }
        if d.handle == 0 {
            self.meshes.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        }
        let handle = if d.handle == 0 {
            self.handles.mint(1)?
        } else {
            d.handle
        };
        self.mesh_bytes += d.vertex_count as u64 * 32 + d.index_count as u64 * 4;
        self.meshes.insert(handle, candidate);
        for (vh, id, instance) in replacements {
            self.viewports
                .get_mut(&vh)
                .unwrap()
                .instances
                .insert(id, instance);
        }
        Ok(handle)
    }
    pub unsafe fn texture_upload(&mut self, d: TextureDesc) -> Result<u64, Status> {
        self.ready()?;
        validate_header::<TextureDesc>(d.header)?;
        self.check_upload(
            d.handle,
            d.revision,
            3,
            self.textures.len(),
            self.config.max_textures,
        )?;
        let candidate = resources::texture(&self.gpu, &self.budget, &self.config, &d)?;
        let mut materials = Vec::new();
        for (&h, m) in &self.materials {
            if m.texture.as_ref().is_some_and(|(h, _)| *h == d.handle) {
                materials.push((
                    h,
                    resources::material(
                        &self.gpu,
                        &self.budget,
                        m.revision,
                        &m.layers,
                        Some((d.handle, candidate.clone())),
                    )?,
                ));
            }
        }
        if d.handle == 0 {
            self.textures.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        }
        let handle = if d.handle == 0 {
            self.handles.mint(3)?
        } else {
            d.handle
        };
        self.texture_bytes += d.width as u64 * d.height as u64 * 4;
        self.textures.insert(handle, candidate);
        for (h, m) in materials {
            self.materials.insert(h, m);
        }
        Ok(handle)
    }
    pub unsafe fn material_upload(&mut self, d: MaterialDesc) -> Result<u64, Status> {
        self.ready()?;
        validate_header::<MaterialDesc>(d.header)?;
        self.check_upload(
            d.handle,
            d.revision,
            2,
            self.materials.len(),
            self.config.max_materials,
        )?;
        if d.layer_count == 0 || d.layer_count > 3 {
            return Err(UNSUPPORTED);
        }
        let layers = array::<MaterialLayer>(d.layers_address, d.layer_count, d.layer_stride)?;
        material_values(layers)?;
        let texture = if layers[0].texture_handle == 0 {
            None
        } else {
            let h = layers[0].texture_handle;
            Some((h, self.textures.get(&h).ok_or(MISSING_RESOURCE)?.clone()))
        };
        let candidate = resources::material(&self.gpu, &self.budget, d.revision, layers, texture)?;
        if d.handle == 0 {
            self.materials.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        }
        let handle = if d.handle == 0 {
            self.handles.mint(2)?
        } else {
            d.handle
        };
        self.materials.insert(handle, candidate);
        Ok(handle)
    }
    pub fn resource_release(&mut self, h: u64) -> Result<(), Status> {
        self.owner()?;
        match h >> 60 {
            1 | 2 => {
                let kind = (h >> 60) as u8;
                self.resource_revision(h, kind)?;
                if self.viewports.values().any(|v| {
                    v.instances.values().any(|i| {
                        i.record.mesh_handle == h
                            || i.record.front_material_handle == h
                            || i.record.back_material_handle == h
                    })
                }) {
                    return Err(RESOURCE_IN_USE);
                }
                if kind == 1 {
                    self.meshes.remove(&h);
                } else {
                    self.materials.remove(&h);
                }
            }
            3 => {
                self.resource_revision(h, 3)?;
                if self
                    .materials
                    .values()
                    .any(|m| m.texture.as_ref().is_some_and(|(t, _)| *t == h))
                {
                    return Err(RESOURCE_IN_USE);
                }
                self.textures.remove(&h);
            }
            _ => return Err(STALE_HANDLE),
        }
        Ok(())
    }
    pub fn viewport_set(&mut self, d: ViewportDesc) -> Result<u64, Status> {
        self.ready()?;
        validate_header::<ViewportDesc>(d.header)?;
        color(&d.clear_linear_rgba, false)?;
        if d.reserved != [0; 2]
            || d.pixel_width > self.config.max_viewport_dimension
            || d.pixel_height > self.config.max_viewport_dimension
        {
            return Err(INVALID_ARGUMENT);
        }
        newer(
            d.revision,
            if d.handle == 0 {
                0
            } else {
                self.viewport(d.handle)?.revision
            },
        )?;
        if d.handle == 0 && self.viewports.len() >= self.config.max_viewports as usize {
            return Err(BUDGET_EXCEEDED);
        }
        if d.handle == 0 {
            self.viewports.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        }
        let unchanged = d.handle != 0
            && self
                .viewport(d.handle)?
                .targets
                .as_ref()
                .is_some_and(|t| t.width == d.pixel_width && t.height == d.pixel_height);
        let targets = if unchanged {
            self.viewport(d.handle)?.targets.clone()
        } else if d.pixel_width == 0 || d.pixel_height == 0 {
            None
        } else {
            Some(Targets::create(
                &self.gpu,
                &self.budget,
                d.pixel_width,
                d.pixel_height,
                self.config.readback_slots_per_viewport,
            )?)
        };
        if d.handle != 0 {
            let v = self.viewport_mut(d.handle)?;
            v.targets = targets;
            v.revision = d.revision;
            v.clear = d.clear_linear_rgba;
            return Ok(d.handle);
        }
        let charge = self
            .budget
            .reserve(96 + self.config.max_lights as u64 * 64)?;
        let camera = CameraUniform::zeroed();
        let camera_buffer = self.gpu.uniform("viewport camera", &camera);
        let lights_buffer = self.gpu.device.create_buffer(&wgpu::BufferDescriptor {
            label: Some("viewport persistent lights"),
            size: self.config.max_lights as u64 * 64,
            usage: wgpu::BufferUsages::STORAGE | wgpu::BufferUsages::COPY_DST,
            mapped_at_creation: false,
        });
        let camera_bind = self
            .gpu
            .device
            .create_bind_group(&wgpu::BindGroupDescriptor {
                label: Some("viewport camera and lights"),
                layout: &self.gpu.camera_layout,
                entries: &[
                    wgpu::BindGroupEntry {
                        binding: 0,
                        resource: camera_buffer.as_entire_binding(),
                    },
                    wgpu::BindGroupEntry {
                        binding: 1,
                        resource: lights_buffer.as_entire_binding(),
                    },
                ],
            });
        self.gpu.check()?;
        let handle = self.handles.mint(4)?;
        self.viewports.insert(
            handle,
            Viewport {
                revision: d.revision,
                clear: d.clear_linear_rgba,
                targets,
                camera_revision: 0,
                light_revision: 0,
                scene_revision: 0,
                camera,
                camera_buffer,
                lights_buffer,
                camera_bind,
                instances: HashMap::new(),
                tombstones: HashMap::new(),
                _charge: charge,
            },
        );
        Ok(handle)
    }
    pub fn viewport_release(&mut self, h: u64) -> Result<(), Status> {
        self.owner()?;
        self.viewports.remove(&h).ok_or(STALE_HANDLE)?;
        Ok(())
    }
    pub fn camera_set(&mut self, d: CameraDesc) -> Result<(), Status> {
        self.ready()?;
        validate_header::<CameraDesc>(d.header)?;
        newer(
            d.revision,
            self.viewport(d.viewport_handle)?.camera_revision,
        )?;
        matrix(&d.view_row_major)?;
        matrix(&d.projection_row_major)?;
        let inverse = math::affine_inverse(&d.view_row_major)?;
        matrix(&inverse)?;
        let matrix =
            math::gpu_columns(&math::multiply(&d.view_row_major, &d.projection_row_major))?;
        let v = self.viewport(d.viewport_handle)?;
        let candidate = CameraUniform {
            matrix,
            eye: [
                inverse[12] as f32,
                inverse[13] as f32,
                inverse[14] as f32,
                1.,
            ],
            info: [
                u32::from(math::determinant3(&d.view_row_major) < 0.),
                v.camera.info[1],
                0,
                0,
            ],
        };
        self.gpu
            .queue
            .write_buffer(&v.camera_buffer, 0, bytemuck::bytes_of(&candidate));
        self.gpu.check()?;
        let v = self.viewport_mut(d.viewport_handle)?;
        v.camera = candidate;
        v.camera_revision = d.revision;
        Ok(())
    }
    pub unsafe fn lights_set(&mut self, d: LightsDesc) -> Result<(), Status> {
        self.ready()?;
        validate_header::<LightsDesc>(d.header)?;
        newer(d.revision, self.viewport(d.viewport_handle)?.light_revision)?;
        if d.light_count > self.config.max_lights {
            return Err(BUDGET_EXCEEDED);
        }
        let lights = array::<Light>(d.lights_address, d.light_count, d.light_stride)?;
        // Validate every record before the first temporary allocation or GPU write.
        for l in lights {
            light_values(l)?;
        }
        let values: Vec<_> = lights.iter().map(light_values).collect::<Result<_, _>>()?;
        let v = self.viewport(d.viewport_handle)?;
        if !values.is_empty() {
            self.gpu
                .queue
                .write_buffer(&v.lights_buffer, 0, bytemuck::cast_slice(&values));
        }
        let mut camera = v.camera;
        camera.info[1] = d.light_count;
        self.gpu
            .queue
            .write_buffer(&v.camera_buffer, 0, bytemuck::bytes_of(&camera));
        self.gpu.check()?;
        let v = self.viewport_mut(d.viewport_handle)?;
        v.camera = camera;
        v.light_revision = d.revision;
        Ok(())
    }
    pub unsafe fn scene_delta(&mut self, d: SceneDelta) -> Result<(), Status> {
        self.ready()?;
        validate_header::<SceneDelta>(d.header)?;
        let v = self.viewport(d.viewport_handle)?;
        newer(d.revision, v.scene_revision)?;
        if d.upsert_count > self.config.max_instances || d.removal_count > self.config.max_instances
        {
            return Err(BUDGET_EXCEEDED);
        }
        let upserts = array::<Instance>(d.upserts_address, d.upsert_count, d.upsert_stride)?;
        let removals = array::<Removal>(d.removals_address, d.removal_count, d.removal_stride)?;
        // Scalar validation precedes allocation. GPU resources remain untouched
        // until all identities, dependencies and revisions pass as one transaction.
        for i in upserts {
            if i.object_id == 0 || i.flags & !1 != 0 || i.front_face_policy > 1 {
                return Err(INVALID_ARGUMENT);
            }
            let previous = v
                .instances
                .get(&i.object_id)
                .map(|old| old.record.revision)
                .or_else(|| v.tombstones.get(&i.object_id).copied())
                .unwrap_or(0);
            newer(i.revision, previous)?;
            matrix(&i.world_row_major)?;
            matrix(&math::affine_inverse(&i.world_row_major)?)?;
            if !self.meshes.contains_key(&i.mesh_handle)
                || (i.front_material_handle != 0
                    && !self.materials.contains_key(&i.front_material_handle))
                || (i.back_material_handle != 0
                    && !self.materials.contains_key(&i.back_material_handle))
            {
                return Err(MISSING_RESOURCE);
            }
        }
        for r in removals {
            if r.object_id == 0 {
                return Err(INVALID_ARGUMENT);
            }
            let previous = v
                .instances
                .get(&r.object_id)
                .map(|old| old.record.revision)
                .or_else(|| v.tombstones.get(&r.object_id).copied())
                .unwrap_or(0);
            newer(r.revision, previous)?;
        }
        let _validation_charge = self
            .budget
            .reserve((upserts.len() + removals.len()) as u64 * 32)?;
        let mut identities = HashSet::new();
        identities
            .try_reserve(upserts.len() + removals.len())
            .map_err(|_| BUDGET_EXCEEDED)?;
        for id in upserts
            .iter()
            .map(|i| i.object_id)
            .chain(removals.iter().map(|r| r.object_id))
        {
            if !identities.insert(id) {
                return Err(INVALID_ARGUMENT);
            }
        }
        let count = v.instances.len()
            + upserts
                .iter()
                .filter(|i| !v.instances.contains_key(&i.object_id))
                .count()
            - removals
                .iter()
                .filter(|r| v.instances.contains_key(&r.object_id))
                .count();
        if count > self.config.max_instances as usize {
            return Err(BUDGET_EXCEEDED);
        }
        let tombstone_count = v.tombstones.len()
            + removals
                .iter()
                .filter(|r| !v.tombstones.contains_key(&r.object_id))
                .count()
            - upserts
                .iter()
                .filter(|i| v.tombstones.contains_key(&i.object_id))
                .count();
        if tombstone_count > self.config.max_instances as usize {
            return Err(BUDGET_EXCEEDED);
        }
        let mut candidates = Vec::with_capacity(upserts.len());
        for i in upserts {
            candidates.push(resources::instance(
                &self.gpu,
                &self.budget,
                *i,
                self.meshes[&i.mesh_handle].normal_mode,
            )?);
        }
        // Pre-reserve hash tables before mutation; failure preserves the previous scene.
        let v = self.viewport_mut(d.viewport_handle)?;
        v.instances
            .try_reserve(upserts.len())
            .map_err(|_| BUDGET_EXCEEDED)?;
        v.tombstones
            .try_reserve(removals.len())
            .map_err(|_| BUDGET_EXCEEDED)?;
        for r in removals {
            v.instances.remove(&r.object_id);
            v.tombstones.insert(r.object_id, r.revision);
        }
        for i in candidates {
            v.tombstones.remove(&i.record.object_id);
            v.instances.insert(i.record.object_id, i);
        }
        v.scene_revision = d.revision;
        Ok(())
    }
    pub fn scene_clear(&mut self, h: u64, revision: u64) -> Result<(), Status> {
        self.ready()?;
        let v = self.viewport_mut(h)?;
        newer(revision, v.scene_revision)?;
        v.instances.clear();
        v.tombstones.clear();
        v.scene_revision = revision;
        Ok(())
    }
    pub fn render(&mut self, h: u64) -> Result<u64, Status> {
        self.ready()?;
        self.poll()?;
        if self.frames.len() + self.retired.len()
            >= self.config.max_viewports as usize * self.config.readback_slots_per_viewport as usize
        {
            return Err(BUSY);
        }
        self.frames.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        self.retired.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        let v = self.viewport(h)?;
        if v.camera_revision == 0 {
            return Err(MISSING_RESOURCE);
        }
        let targets = v.targets.clone().ok_or(UNSUPPORTED)?;
        let mut draw_refs = Vec::with_capacity(v.instances.len());
        // Stable object ordering makes equal-depth results reproducible.
        let mut ids: Vec<_> = v.instances.keys().copied().collect();
        ids.sort_unstable();
        for id in ids {
            let i = &v.instances[&id];
            if i.record.flags & 1 == 0 {
                continue;
            }
            let front = if i.record.front_material_handle == 0 {
                self.empty.clone()
            } else {
                self.materials
                    .get(&i.record.front_material_handle)
                    .ok_or(MISSING_RESOURCE)?
                    .clone()
            };
            let back = if i.record.back_material_handle == 0 {
                self.empty.clone()
            } else {
                self.materials
                    .get(&i.record.back_material_handle)
                    .ok_or(MISSING_RESOURCE)?
                    .clone()
            };
            draw_refs.push(DrawRefs {
                mesh: self
                    .meshes
                    .get(&i.record.mesh_handle)
                    .ok_or(MISSING_RESOURCE)?
                    .clone(),
                front,
                back,
                instance: i.clone(),
            });
        }
        let next_serial = self.serial.checked_add(1).ok_or(INTERNAL_ERROR)?;
        let frame_handle = self.handles.mint(5)?;
        let slot = targets.claim()?;
        // From this point a panic/error must release the slot; ClaimGuard provides that.
        let mut claim = ClaimGuard(Some(slot.clone()));
        let v = self.viewport(h)?;
        let mut encoder = self
            .gpu
            .device
            .create_command_encoder(&wgpu::CommandEncoderDescriptor {
                label: Some("viewport render/readback"),
            });
        {
            let mut pass = encoder.begin_render_pass(&wgpu::RenderPassDescriptor {
                label: Some("opaque depth pass"),
                color_attachments: &[Some(wgpu::RenderPassColorAttachment {
                    view: &slot.view,
                    resolve_target: None,
                    depth_slice: None,
                    ops: wgpu::Operations {
                        load: wgpu::LoadOp::Clear(clear_color(v.clear)),
                        store: wgpu::StoreOp::Store,
                    },
                })],
                depth_stencil_attachment: Some(wgpu::RenderPassDepthStencilAttachment {
                    view: &targets.depth,
                    depth_ops: Some(wgpu::Operations {
                        load: wgpu::LoadOp::Clear(1.),
                        store: wgpu::StoreOp::Store,
                    }),
                    stencil_ops: None,
                }),
                timestamp_writes: None,
                occlusion_query_set: None,
                multiview_mask: None,
            });
            pass.set_pipeline(&self.gpu.pipeline);
            pass.set_bind_group(0, &v.camera_bind, &[]);
            for draw in &draw_refs {
                pass.set_bind_group(1, &draw.instance.world_bind, &[]);
                pass.set_bind_group(2, &draw.front.bind, &[]);
                pass.set_bind_group(3, &draw.back.bind, &[]);
                pass.set_vertex_buffer(0, draw.mesh.vertex.slice(..));
                pass.set_index_buffer(draw.mesh.index.slice(..), wgpu::IndexFormat::Uint32);
                pass.draw_indexed(0..draw.mesh.index_count, 0, 0..1);
            }
        }
        encoder.copy_texture_to_buffer(
            slot.texture.as_image_copy(),
            wgpu::TexelCopyBufferInfo {
                buffer: &slot.readback,
                layout: wgpu::TexelCopyBufferLayout {
                    offset: 0,
                    bytes_per_row: Some(targets.padded_row),
                    rows_per_image: Some(targets.height),
                },
            },
            extent(targets.width, targets.height),
        );
        let revisions = (v.scene_revision, v.camera_revision, v.light_revision);
        let signal = Arc::new(AtomicU8::new(MAP_PENDING));
        let callback = signal.clone();
        let command = encoder.finish();
        let draw_count = draw_refs.len() as u64;
        let submitted = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
            self.gpu.queue.submit([command]);
            slot.readback
                .slice(..)
                .map_async(wgpu::MapMode::Read, move |result| {
                    callback.store(
                        if result.is_ok() {
                            MAP_READY
                        } else {
                            MAP_FAILED
                        },
                        Ordering::Release,
                    );
                });
        }));
        self.serial = next_serial;
        let frame = Frame {
            viewport: h,
            scene_revision: revisions.0,
            camera_revision: revisions.1,
            light_revision: revisions.2,
            serial: self.serial,
            targets,
            slot,
            signal,
            image_ready: false,
            texture_leased: false,
            draws: draw_refs,
        };
        if submitted.is_err() {
            // Submission may have reached the driver before a host panic. Retain
            // resources until the queue confirms completion; never reuse that slot
            // on the optimistic assumption that no GPU work escaped the call.
            let failed = frame.signal.clone();
            self.gpu.queue.on_submitted_work_done(move || {
                failed.store(MAP_FAILED, Ordering::Release);
            });
            self.retired.push(frame);
            claim.0 = None;
            return Err(GPU_FAILURE);
        }
        if let Err(status) = self.gpu.check() {
            self.retired.push(frame);
            claim.0 = None;
            return Err(status);
        }
        self.rendered += 1;
        self.draws += draw_count;
        self.frames.insert(frame_handle, frame);
        claim.0 = None;
        Ok(frame_handle)
    }
    pub fn poll(&mut self) -> Result<(), Status> {
        self.owner()?;
        let lost = self.gpu.device.poll(wgpu::PollType::Poll).is_err()
            || self.gpu.lost.load(Ordering::Acquire);
        if lost {
            for frame in self.frames.values().chain(self.retired.iter()) {
                frame.signal.store(MAP_FAILED, Ordering::Release);
            }
        }
        for frame in self.frames.values_mut() {
            if frame.gpu_ready() {
                frame.draws.clear();
            }
        }
        let mut index = 0;
        while index < self.retired.len() {
            if self.retired[index].retire()? {
                self.retired.swap_remove(index);
            } else {
                index += 1;
            }
        }
        if lost {
            Err(DEVICE_LOST)
        } else {
            self.gpu.check()
        }
    }
    pub fn frame_image(&mut self, h: u64, wait: u32) -> Result<ImageLease, Status> {
        self.owner()?;
        if wait > self.config.max_wait_ms {
            return Err(INVALID_ARGUMENT);
        }
        if !self.frames.contains_key(&h) {
            return Err(STALE_HANDLE);
        }
        let deadline = Instant::now() + Duration::from_millis(wait as u64);
        loop {
            // Already acquired CPU bytes remain valid through device loss until release.
            if self.frames[&h].image_ready {
                return self.frames.get_mut(&h).unwrap().image(h);
            }
            self.poll()?;
            if self.frames[&h].gpu_ready() {
                return self.frames.get_mut(&h).unwrap().image(h);
            }
            if Instant::now() >= deadline {
                return Err(PENDING);
            }
            std::thread::sleep(
                Duration::from_millis(1).min(deadline.saturating_duration_since(Instant::now())),
            );
        }
    }
    pub fn frame_texture(&mut self, h: u64) -> Result<TextureLease, Status> {
        self.ready()?;
        let f = self.frames.get_mut(&h).ok_or(STALE_HANDLE)?;
        f.texture_leased = true;
        Ok(TextureLease {
            header: Header::of::<TextureLease>(),
            frame_handle: h,
            viewport_handle: f.viewport,
            device_generation: self.handles.epoch as u64,
            submission_serial: f.serial,
            pixel_width: f.targets.width,
            pixel_height: f.targets.height,
            backend: backend(&self.gpu.info),
            format: 1,
        })
    }
    pub fn frame_release(&mut self, h: u64) -> Result<(), Status> {
        self.owner()?;
        let mut frame = self.frames.remove(&h).ok_or(STALE_HANDLE)?;
        if !frame.retire()? {
            self.retired.push(frame);
        }
        Ok(())
    }
    pub fn capabilities(&self) -> Capabilities {
        let info = &self.gpu.info;
        let kind = match info.device_type {
            wgpu::DeviceType::IntegratedGpu => 1,
            wgpu::DeviceType::DiscreteGpu => 2,
            wgpu::DeviceType::VirtualGpu => 3,
            wgpu::DeviceType::Cpu => 4,
            _ => 0,
        };
        let mut name = [0; 128];
        let bytes = info.name.as_bytes();
        let mut n = bytes.len().min(127);
        while !info.name.is_char_boundary(n) {
            n -= 1;
        }
        name[..n].copy_from_slice(&bytes[..n]);
        Capabilities {
            header: Header::of::<Capabilities>(),
            backend: backend(info),
            device_kind: kind,
            capability_flags: 511 | if kind == 1 || kind == 2 { 512 } else { 0 },
            device_generation: self.handles.epoch as u64,
            adapter_vendor: info.vendor,
            adapter_device: info.device,
            max_texture_dimension: self.gpu.device.limits().max_texture_dimension_2d,
            max_buffer_bytes_low: self
                .gpu
                .device
                .limits()
                .max_buffer_size
                .min(u32::MAX as u64) as u32,
            resident_bytes: self.budget.used(),
            submitted_frames: self.frames.len() as u64 + self.retired.len() as u64,
            mesh_upload_bytes: self.mesh_bytes,
            texture_upload_bytes: self.texture_bytes,
            rendered_frames: self.rendered,
            draw_calls: self.draws,
            device_state: if self.gpu.lost.load(Ordering::Acquire) {
                1
            } else if self.gpu.error.load(Ordering::Acquire) {
                2
            } else {
                0
            },
            reserved: 0,
            adapter_name_utf8: name,
        }
    }
}
struct ClaimGuard(Option<Arc<Slot>>);
impl Drop for ClaimGuard {
    fn drop(&mut self) {
        if let Some(slot) = &self.0 {
            if let Ok(mut data) = slot.data.lock() {
                data.busy = false;
            }
        }
    }
}
pub fn backend(info: &wgpu::AdapterInfo) -> u32 {
    match info.backend {
        wgpu::Backend::Vulkan => 1,
        wgpu::Backend::Metal => 2,
        wgpu::Backend::Dx12 => 4,
        _ => 0,
    }
}
