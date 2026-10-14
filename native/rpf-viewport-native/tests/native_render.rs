//! Explicit adapter gates: ignored by ordinary cargo test. Run these only after
//! capability probing confirms a Vulkan/Metal/DX12 adapter (CPU is acceptable).
use rpf_viewport_native::{abi::*, math::IDENTITY, *};
use std::{
    mem::MaybeUninit,
    time::{Duration, Instant},
};

struct Fixture {
    context: u64,
    viewport: u64,
    frames: Vec<u64>,
    revision: u64,
}
impl Fixture {
    fn new(slots: u32) -> Self {
        Self::with_budget(slots, 256 * 1024 * 1024)
    }
    fn with_budget(slots: u32, bytes: u64) -> Self {
        let config = ContextDesc {
            backend_mask: 1,
            force_fallback_adapter: 1,
            readback_slots_per_viewport: slots,
            max_viewport_dimension: 256,
            max_texture_dimension: 256,
            max_wait_ms: 50,
            max_resident_bytes: bytes,
            ..Default::default()
        };
        let mut context = 0;
        unsafe {
            assert_eq!(
                rpf3d_context_create(&config, &mut context),
                OK,
                "a real fallback Vulkan adapter is required"
            );
        }
        let desc = ViewportDesc {
            header: Header::of::<ViewportDesc>(),
            handle: 0,
            revision: 1,
            pixel_width: 64,
            pixel_height: 64,
            clear_linear_rgba: [0.; 4],
            reserved: [0; 2],
        };
        let mut viewport = 0;
        unsafe {
            assert_eq!(rpf3d_viewport_set(context, &desc, &mut viewport), OK);
        }
        let mut fixture = Self {
            context,
            viewport,
            frames: Vec::new(),
            revision: 0,
        };
        fixture.camera(IDENTITY, IDENTITY, 1);
        fixture
    }
    fn camera(&mut self, view: [f64; 16], projection: [f64; 16], revision: u64) {
        let camera = CameraDesc {
            header: Header::of::<CameraDesc>(),
            viewport_handle: self.viewport,
            revision,
            view_row_major: view,
            projection_row_major: projection,
        };
        unsafe {
            assert_eq!(rpf3d_camera_set(self.context, &camera), OK);
        }
    }
    fn mesh(&self, z: f32) -> u64 {
        let vertices = [
            Vertex {
                position: [-0.7, -0.7, z],
                normal: [0., 0., 1.],
                uv: [0., 1.],
            },
            Vertex {
                position: [0.7, -0.7, z],
                normal: [0., 0., 1.],
                uv: [1., 1.],
            },
            Vertex {
                position: [0., 0.7, z],
                normal: [0., 0., 1.],
                uv: [0.5, 0.],
            },
        ];
        self.upload_mesh(0, 1, &vertices, &[0, 1, 2])
    }
    fn upload_mesh(&self, handle: u64, revision: u64, vertices: &[Vertex], indices: &[u32]) -> u64 {
        let desc = MeshDesc {
            header: Header::of::<MeshDesc>(),
            handle,
            revision,
            vertices_address: vertices.as_ptr() as u64,
            indices_address: indices.as_ptr() as u64,
            vertex_count: vertices.len() as u32,
            index_count: indices.len() as u32,
            vertex_stride: 32,
            normal_mode: 0,
        };
        let mut result = 0;
        unsafe {
            assert_eq!(rpf3d_mesh_upload(self.context, &desc, &mut result), OK);
        }
        result
    }
    fn material(&self, kind: u32, color: [f32; 4], texture: u64) -> u64 {
        let layer = MaterialLayer {
            kind,
            reserved: 0,
            texture_handle: texture,
            color_linear_rgba: color,
            ambient_linear_rgba: color,
            specular_power: 16.,
            reserved_tail: [0; 3],
        };
        self.layers(0, 1, &[layer])
    }
    fn layers(&self, handle: u64, revision: u64, layers: &[MaterialLayer]) -> u64 {
        let desc = MaterialDesc {
            header: Header::of::<MaterialDesc>(),
            handle,
            revision,
            layers_address: layers.as_ptr() as u64,
            layer_count: layers.len() as u32,
            layer_stride: 64,
        };
        let mut result = 0;
        unsafe {
            assert_eq!(rpf3d_material_upload(self.context, &desc, &mut result), OK);
        }
        result
    }
    fn instance(id: u64, mesh: u64, front: u64, back: u64) -> Instance {
        Instance {
            object_id: id,
            revision: 1,
            mesh_handle: mesh,
            front_material_handle: front,
            back_material_handle: back,
            flags: 1,
            front_face_policy: 0,
            world_row_major: IDENTITY,
        }
    }
    fn scene(&mut self, instances: &[Instance]) {
        self.revision += 1;
        let desc = SceneDelta {
            header: Header::of::<SceneDelta>(),
            viewport_handle: self.viewport,
            revision: self.revision,
            upserts_address: instances.as_ptr() as u64,
            removals_address: 0,
            upsert_count: instances.len() as u32,
            upsert_stride: 176,
            removal_count: 0,
            removal_stride: 16,
        };
        unsafe {
            assert_eq!(rpf3d_scene_delta(self.context, &desc), OK);
        }
    }
    fn lights(&self, lights: &[Light], revision: u64) {
        let desc = LightsDesc {
            header: Header::of::<LightsDesc>(),
            viewport_handle: self.viewport,
            revision,
            lights_address: lights.as_ptr() as u64,
            light_count: lights.len() as u32,
            light_stride: 72,
        };
        unsafe {
            assert_eq!(rpf3d_lights_set(self.context, &desc), OK);
        }
    }
    fn render(&mut self) -> u64 {
        let mut frame = 0;
        unsafe {
            assert_eq!(rpf3d_render(self.context, self.viewport, &mut frame), OK);
        }
        self.frames.push(frame);
        frame
    }
    fn image(&self, frame: u64) -> ImageLease {
        let deadline = Instant::now() + Duration::from_secs(5);
        loop {
            let mut output = MaybeUninit::uninit();
            let status =
                unsafe { rpf3d_frame_acquire_image(self.context, frame, 50, output.as_mut_ptr()) };
            if status == OK {
                return unsafe { output.assume_init() };
            }
            assert_eq!(status, PENDING);
            assert!(
                Instant::now() < deadline,
                "bounded GPU readback did not complete"
            );
        }
    }
    fn pixel(image: &ImageLease, x: usize, y: usize) -> [u8; 4] {
        let pixels = unsafe {
            std::slice::from_raw_parts(image.bytes_address as *const u8, image.byte_count as usize)
        };
        pixels[y * image.row_stride as usize + x * 4..y * image.row_stride as usize + x * 4 + 4]
            .try_into()
            .unwrap()
    }
    fn release(&mut self, frame: u64) {
        assert_eq!(rpf3d_frame_release(self.context, frame), OK);
        self.frames.retain(|h| *h != frame);
    }
    fn resize(&mut self, width: u32, height: u32, revision: u64) {
        let desc = ViewportDesc {
            header: Header::of::<ViewportDesc>(),
            handle: self.viewport,
            revision,
            pixel_width: width,
            pixel_height: height,
            clear_linear_rgba: [0.; 4],
            reserved: [0; 2],
        };
        let mut output = 0;
        unsafe {
            assert_eq!(rpf3d_viewport_set(self.context, &desc, &mut output), OK);
        }
        assert_eq!(output, self.viewport);
    }
}
impl Drop for Fixture {
    fn drop(&mut self) {
        for frame in self.frames.drain(..) {
            let _ = rpf3d_frame_release(self.context, frame);
        }
        let deadline = Instant::now() + Duration::from_secs(5);
        loop {
            let status = rpf3d_context_destroy(self.context);
            if status != PENDING {
                break;
            }
            if Instant::now() > deadline {
                break;
            }
        }
    }
}
fn light(kind: u32) -> Light {
    Light {
        kind,
        reserved: 0,
        color_linear_rgb: [1.; 3],
        range: 0.,
        position: [0., 0., 2.],
        constant_attenuation: 1.,
        direction: [0., 0., -1.],
        linear_attenuation: 0.,
        quadratic_attenuation: 0.,
        inner_cone_degrees: 30.,
        outer_cone_degrees: 90.,
        reserved_tail: 0,
    }
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn actual_depth_pixels_revisions_and_retirement() {
    let mut f = Fixture::new(3);
    let near = f.mesh(0.2);
    let far = f.mesh(0.8);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    let green = f.material(2, [0., 1., 0., 1.], 0);
    f.scene(&[
        Fixture::instance(1, near, red, 0),
        Fixture::instance(2, far, green, 0),
    ]);
    let first = f.render();
    let image = f.image(first);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 0, 255, 255]);
    assert_eq!(Fixture::pixel(&image, 0, 0), [0; 4]);
    let mut invalid = MeshDesc {
        header: Header::of::<MeshDesc>(),
        handle: near,
        revision: 2,
        vertices_address: 0,
        indices_address: 0,
        vertex_count: 3,
        index_count: 3,
        vertex_stride: 32,
        normal_mode: 0,
    };
    let mut unchanged = 99;
    unsafe {
        assert_eq!(
            rpf3d_mesh_upload(f.context, &invalid, &mut unchanged),
            INVALID_ARGUMENT
        );
    }
    assert_eq!(unchanged, 99);
    invalid.revision = 1;
    unsafe {
        assert_eq!(
            rpf3d_mesh_upload(f.context, &invalid, &mut unchanged),
            STALE_REVISION
        );
    }
    assert_eq!(rpf3d_resource_release(f.context, near), RESOURCE_IN_USE);
    f.revision += 1;
    assert_eq!(rpf3d_scene_clear(f.context, f.viewport, f.revision), OK);
    assert_eq!(rpf3d_resource_release(f.context, near), OK);
    assert_eq!(rpf3d_resource_release(f.context, near), STALE_HANDLE);
    f.resize(32, 32, 2);
    let second = f.render();
    let clear = f.image(second);
    assert_eq!(Fixture::pixel(&clear, 16, 16), [0; 4]);
    // A viewport resize and resource retirement preserve the first independent lease.
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 0, 255, 255]);
    f.release(first);
    f.release(second);
    assert_eq!(rpf3d_frame_release(f.context, first), STALE_HANDLE);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn asymmetric_world_translation_scale_and_front_back_reflection() {
    let mut f = Fixture::new(2);
    let mesh = f.mesh(0.5);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    let blue = f.material(2, [0., 0., 1., 1.], 0);
    let mut instance = Fixture::instance(1, mesh, red, blue);
    instance.world_row_major = [
        0.25, 0., 0., 0., 0., 0.5, 0., 0., 0., 0., 1., 0., 0.5, 0.25, 0., 1.,
    ];
    f.scene(&[instance]);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(Fixture::pixel(&image, 48, 24), [0, 0, 255, 255]);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0; 4]);
    f.release(frame);
    instance.revision = 2;
    instance.world_row_major[0] = -0.25;
    f.scene(&[instance]);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(Fixture::pixel(&image, 48, 24), [255, 0, 0, 255]);
    f.release(frame);
    instance.revision = 3;
    instance.front_face_policy = 1;
    f.scene(&[instance]);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(Fixture::pixel(&image, 48, 24), [0, 0, 255, 255]);
    f.release(frame);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn diffuse_ambient_directional_point_spot_and_opaque_texture() {
    let mut f = Fixture::new(2);
    let mesh = f.mesh(0.5);
    let diffuse = f.material(0, [1., 0., 0., 1.], 0);
    f.scene(&[Fixture::instance(1, mesh, diffuse, 0)]);
    for kind in 0..4 {
        f.lights(&[light(kind)], kind as u64 + 1);
        let frame = f.render();
        let image = f.image(frame);
        let pixel = Fixture::pixel(&image, 32, 32);
        assert!(pixel[2] >= 250, "kind {kind}: {pixel:?}");
        assert_eq!(pixel[0], 0);
        f.release(frame);
    }
    let rgba = [0u8, 255, 0, 255];
    let desc = TextureDesc {
        header: Header::of::<TextureDesc>(),
        handle: 0,
        revision: 1,
        rgba_address: rgba.as_ptr() as u64,
        width: 1,
        height: 1,
        row_stride: 4,
        reserved: 0,
    };
    let mut texture = 0;
    unsafe {
        assert_eq!(rpf3d_texture_upload(f.context, &desc, &mut texture), OK);
    }
    let textured = f.material(2, [1.; 4], texture);
    let mut i = Fixture::instance(1, mesh, textured, 0);
    i.revision = 2;
    f.scene(&[i]);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 255, 0, 255]);
    f.release(frame);
    let transparent = [0u8, 255, 0, 128];
    let invalid = TextureDesc {
        handle: texture,
        revision: 2,
        rgba_address: transparent.as_ptr() as u64,
        ..desc
    };
    let mut unchanged = 99;
    unsafe {
        assert_eq!(
            rpf3d_texture_upload(f.context, &invalid, &mut unchanged),
            UNSUPPORTED
        );
    }
    assert_eq!(unchanged, 99);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 255, 0, 255]);
    f.release(frame);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn bounded_slots_wrong_thread_camera_only_and_device_generation() {
    let mut f = Fixture::new(1);
    let mesh = f.mesh(0.5);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    f.scene(&[Fixture::instance(1, mesh, red, 0)]);
    let first = f.render();
    let old = f.image(first);
    let mut untouched = 123;
    unsafe {
        assert_eq!(rpf3d_render(f.context, f.viewport, &mut untouched), BUSY);
    }
    assert_eq!(untouched, 123);
    assert_eq!(rpf3d_context_reset(f.context), BUSY);
    let context = f.context;
    assert_eq!(
        std::thread::spawn(move || rpf3d_poll(context))
            .join()
            .unwrap(),
        WRONG_THREAD
    );
    let mut caps = MaybeUninit::uninit();
    unsafe {
        assert_eq!(rpf3d_context_capabilities(f.context, caps.as_mut_ptr()), OK);
    }
    let before = unsafe { caps.assume_init() };
    assert_eq!(before.backend, 1);
    assert_eq!(
        before.device_kind, 4,
        "fixture deliberately requests a software adapter"
    );
    assert_eq!(before.capability_flags & 512, 0);
    f.release(first);
    let mut view = IDENTITY;
    view[12] = 0.25;
    f.camera(view, IDENTITY, 2);
    let second = f.render();
    let new = f.image(second);
    assert_eq!(Fixture::pixel(&new, 40, 32), [0, 0, 255, 255]);
    f.release(second);
    unsafe {
        assert_eq!(rpf3d_context_capabilities(f.context, caps.as_mut_ptr()), OK);
    }
    let after = unsafe { caps.assume_init() };
    assert_eq!(before.mesh_upload_bytes, after.mesh_upload_bytes);
    assert_eq!(before.texture_upload_bytes, after.texture_upload_bytes);
    assert_eq!(old.camera_revision, 1);
    assert_eq!(new.camera_revision, 2);
    assert_eq!(rpf3d_context_reset(f.context), OK);
    unsafe {
        assert_eq!(rpf3d_context_capabilities(f.context, caps.as_mut_ptr()), OK);
    }
    let reset = unsafe { caps.assume_init() };
    assert_ne!(reset.device_generation, before.device_generation);
    assert_eq!(rpf3d_resource_release(f.context, mesh), STALE_HANDLE);
    assert_eq!(rpf3d_viewport_release(f.context, f.viewport), STALE_HANDLE);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn failed_scene_delta_is_atomic_and_readback_cancel_is_bounded() {
    let mut f = Fixture::new(2);
    let mesh = f.mesh(0.5);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    f.scene(&[Fixture::instance(1, mesh, red, 0)]);
    let mut replacement = Fixture::instance(1, mesh, red, 0);
    replacement.revision = 2;
    replacement.world_row_major[12] = 0.5;
    let mut invalid = Fixture::instance(2, mesh, red, 0);
    invalid.world_row_major[0] = f64::NAN;
    let batch = [replacement, invalid];
    let desc = SceneDelta {
        header: Header::of::<SceneDelta>(),
        viewport_handle: f.viewport,
        revision: 2,
        upserts_address: batch.as_ptr() as u64,
        removals_address: 0,
        upsert_count: 2,
        upsert_stride: 176,
        removal_count: 0,
        removal_stride: 16,
    };
    unsafe {
        assert_eq!(rpf3d_scene_delta(f.context, &desc), INVALID_ARGUMENT);
    }
    let canceled = f.render();
    f.release(canceled);
    let deadline = Instant::now() + Duration::from_secs(5);
    loop {
        assert_eq!(rpf3d_poll(f.context), OK);
        let mut caps = MaybeUninit::uninit();
        unsafe {
            assert_eq!(rpf3d_context_capabilities(f.context, caps.as_mut_ptr()), OK);
        }
        if unsafe { caps.assume_init() }.submitted_frames == 0 {
            break;
        }
        assert!(Instant::now() < deadline);
    }
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(image.scene_revision, 1);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 0, 255, 255]);
    f.release(frame);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn specular_layer_group_nonuniform_normals_and_depth_clipping() {
    let mut f = Fixture::new(2);
    let vertices = [
        Vertex {
            position: [-0.7, -0.7, 0.5],
            normal: [1., 0., 1.],
            uv: [0.; 2],
        },
        Vertex {
            position: [0.7, -0.7, 0.5],
            normal: [1., 0., 1.],
            uv: [0.; 2],
        },
        Vertex {
            position: [0., 0.7, 0.5],
            normal: [1., 0., 1.],
            uv: [0.; 2],
        },
    ];
    let mesh = f.upload_mesh(0, 1, &vertices, &[0, 1, 2]);
    let layer = |kind, color| MaterialLayer {
        kind,
        reserved: 0,
        texture_handle: 0,
        color_linear_rgba: color,
        ambient_linear_rgba: [0., 0., 0., 1.],
        specular_power: 16.,
        reserved_tail: [0; 3],
    };
    let material = f.layers(
        0,
        1,
        &[
            layer(0, [0.25, 0., 0., 1.]),
            layer(1, [0., 0.25, 0., 1.]),
            layer(2, [0., 0., 0.25, 1.]),
        ],
    );
    let mut instance = Fixture::instance(1, mesh, material, 0);
    instance.world_row_major[0] = 2.;
    f.scene(&[instance]);
    // Inverse-transpose turns (1,0,1) into (.5,0,1). Light direction aligns with
    // this normal; camera also aligns so the specular half-vector has unit dot.
    let length = 1.25f32.sqrt();
    let normal = [0.5 / length, 0., 1. / length];
    let mut directional = light(1);
    directional.direction = [-normal[0], 0., -normal[2]];
    f.lights(&[directional], 1);
    let mut view = IDENTITY;
    view[12] = -normal[0] as f64 * 2.;
    view[14] = -(0.5 + normal[2] as f64 * 2.);
    let mut projection = IDENTITY;
    projection[10] = -0.25;
    projection[12] = normal[0] as f64 * 2.;
    f.camera(view, projection, 2);
    let frame = f.render();
    let image = f.image(frame);
    let pixel = Fixture::pixel(&image, 32, 32);
    for channel in &pixel[..3] {
        assert!(
            (134..=138).contains(channel),
            "inverse normal/layer response {pixel:?}"
        );
    }
    assert_eq!(pixel[3], 255);
    f.release(frame);
    f.camera(IDENTITY, IDENTITY, 3);
    for (index, z) in [-0.2, 1.2].into_iter().enumerate() {
        instance.revision = index as u64 + 2;
        instance.world_row_major[14] = z - 0.5;
        f.scene(&[instance]);
        let frame = f.render();
        let image = f.image(frame);
        assert_eq!(Fixture::pixel(&image, 32, 32), [0; 4]);
        f.release(frame);
    }
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn simultaneous_viewports_and_same_device_texture_seam_keep_independent_images() {
    let mut f = Fixture::new(2);
    let mesh = f.mesh(0.5);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    f.scene(&[Fixture::instance(1, mesh, red, 0)]);
    let frame = f.render();
    let mut token = MaybeUninit::uninit();
    unsafe {
        assert_eq!(
            rpf3d_frame_acquire_texture(f.context, frame, token.as_mut_ptr()),
            OK
        );
    }
    let token = unsafe { token.assume_init() };
    assert_eq!(token.frame_handle, frame);
    assert_eq!(token.format, 1);
    assert_eq!(
        with_gpu_frame(f.context, frame, |device, queue, _, extent| {
            assert_eq!(extent.width, 64);
            assert_eq!(extent.height, 64);
            queue.submit([device.create_command_encoder(&Default::default()).finish()]);
            extent.width
        }),
        Ok(64)
    );
    let first = f.image(frame);
    let desc = ViewportDesc {
        header: Header::of::<ViewportDesc>(),
        handle: 0,
        revision: 1,
        pixel_width: 16,
        pixel_height: 8,
        clear_linear_rgba: [0., 0., 1., 0.5],
        reserved: [0; 2],
    };
    let mut second_viewport = 0;
    unsafe {
        assert_eq!(
            rpf3d_viewport_set(f.context, &desc, &mut second_viewport),
            OK
        );
    }
    let camera = CameraDesc {
        header: Header::of::<CameraDesc>(),
        viewport_handle: second_viewport,
        revision: 1,
        view_row_major: IDENTITY,
        projection_row_major: IDENTITY,
    };
    unsafe {
        assert_eq!(rpf3d_camera_set(f.context, &camera), OK);
    }
    let mut second_frame = 0;
    unsafe {
        assert_eq!(
            rpf3d_render(f.context, second_viewport, &mut second_frame),
            OK
        );
    }
    f.frames.push(second_frame);
    let second = f.image(second_frame);
    assert_eq!(Fixture::pixel(&second, 8, 4), [128, 0, 0, 128]);
    assert_eq!(rpf3d_viewport_release(f.context, second_viewport), OK);
    assert_eq!(Fixture::pixel(&first, 32, 32), [0, 0, 255, 255]);
    assert_eq!(Fixture::pixel(&second, 8, 4), [128, 0, 0, 128]);
    f.release(frame);
    f.release(second_frame);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn transfer_budget_failure_preserves_existing_render_and_lease_payload_accounting() {
    let mut f = Fixture::with_budget(1, 80 * 1024);
    let mesh = f.mesh(0.5);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    f.scene(&[Fixture::instance(1, mesh, red, 0)]);
    let vertices = vec![
        Vertex {
            position: [0., 0., 0.5],
            normal: [0., 0., 1.],
            uv: [0.; 2]
        };
        1024
    ];
    let indices = [0u32, 1, 2];
    let desc = MeshDesc {
        header: Header::of::<MeshDesc>(),
        handle: mesh,
        revision: 2,
        vertices_address: vertices.as_ptr() as u64,
        indices_address: indices.as_ptr() as u64,
        vertex_count: 1024,
        index_count: 3,
        vertex_stride: 32,
        normal_mode: 0,
    };
    let mut unchanged = 77;
    unsafe {
        assert_eq!(
            rpf3d_mesh_upload(f.context, &desc, &mut unchanged),
            BUDGET_EXCEEDED
        );
    }
    assert_eq!(unchanged, 77);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 0, 255, 255]);
    let mut caps = MaybeUninit::uninit();
    unsafe {
        assert_eq!(rpf3d_context_capabilities(f.context, caps.as_mut_ptr()), OK);
    }
    let caps = unsafe { caps.assume_init() };
    // One slot includes CPU image + GPU color + staging + depth, not only meshes.
    assert!(caps.resident_bytes >= 64 * 64 * 4 * 4);
    assert!(caps.resident_bytes <= 80 * 1024);
    f.release(frame);
}

#[test]
#[ignore = "requires confirmed fallback Vulkan adapter"]
fn logical_context_destroy_keeps_independent_image_and_owner_thread_release() {
    let mut f = Fixture::new(2);
    let mesh = f.mesh(0.5);
    let red = f.material(2, [1., 0., 0., 1.], 0);
    f.scene(&[Fixture::instance(1, mesh, red, 0)]);
    let frame = f.render();
    let image = f.image(frame);
    assert_eq!(rpf3d_context_destroy(f.context), OK);
    assert_eq!(Fixture::pixel(&image, 32, 32), [0, 0, 255, 255]);
    let mut reacquired = MaybeUninit::uninit();
    unsafe {
        assert_eq!(
            rpf3d_frame_acquire_image(f.context, frame, 0, reacquired.as_mut_ptr()),
            OK
        );
    }
    assert_eq!(
        unsafe { reacquired.assume_init() }.bytes_address,
        image.bytes_address
    );
    let context = f.context;
    assert_eq!(
        std::thread::spawn(move || rpf3d_frame_release(context, frame))
            .join()
            .unwrap(),
        WRONG_THREAD
    );
    assert_eq!(rpf3d_resource_release(f.context, mesh), STALE_HANDLE);
    f.release(frame);
    assert_eq!(rpf3d_frame_release(f.context, frame), STALE_HANDLE);
    assert_eq!(rpf3d_context_destroy(f.context), STALE_HANDLE);
}
