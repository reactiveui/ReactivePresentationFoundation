//! Independent persistent desktop offscreen renderer. No window/app loop.
//! The C boundary accepts borrowed input only for the duration of each call.
#[cfg(not(target_pointer_width = "64"))]
compile_error!("The RPF viewport v1 fixed-width address ABI requires a 64-bit target");
pub mod abi;
mod frames;
mod gpu;
mod lifetime;
pub mod math;
mod renderer;
mod resources;

use abi::*;
use renderer::Renderer;
use std::{
    collections::HashMap,
    panic::{catch_unwind, AssertUnwindSafe},
    sync::atomic::{AtomicU64, Ordering},
    sync::{Mutex, OnceLock},
};

#[derive(Default)]
struct Registry {
    live: HashMap<u64, Renderer>,
    retired: HashMap<u64, Renderer>,
    cpu_frames: HashMap<(u64, u64), frames::CpuFrame>,
}
static REGISTRY: OnceLock<Mutex<Registry>> = OnceLock::new();
static NEXT_CONTEXT: AtomicU64 = AtomicU64::new(1);
fn registry() -> &'static Mutex<Registry> {
    REGISTRY.get_or_init(|| Mutex::new(Registry::default()))
}
fn boundary(operation: impl FnOnce() -> Result<(), Status>) -> Status {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(Ok(())) => OK,
        Ok(Err(s)) => s,
        Err(_) => INTERNAL_ERROR,
    }
}
fn with_context<T>(
    h: u64,
    operation: impl FnOnce(&mut Renderer) -> Result<T, Status>,
) -> Result<T, Status> {
    let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
    let renderer = all.live.get_mut(&h).ok_or(STALE_HANDLE)?;
    renderer.owner()?;
    let result = operation(renderer);
    if let Err(status) = &result {
        let detail = if *status == GPU_FAILURE || *status == DEVICE_LOST {
            renderer
                .gpu
                .diagnostic
                .lock()
                .map(|s| s.clone())
                .unwrap_or_default()
        } else {
            String::new()
        };
        renderer.last_error = format!("native viewport status {status}: {detail}");
    }
    result
}
fn with_frame_context<T>(
    h: u64,
    operation: impl FnOnce(&mut Renderer) -> Result<T, Status>,
) -> Result<T, Status> {
    let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
    let retired = !all.live.contains_key(&h);
    let renderer = if retired {
        all.retired.get_mut(&h)
    } else {
        all.live.get_mut(&h)
    }
    .ok_or(STALE_HANDLE)?;
    renderer.owner()?;
    let result = operation(renderer);
    if retired && result.is_ok() {
        detach_cpu_frames(&mut all, h)?;
    }
    let done = retired
        && all
            .retired
            .get(&h)
            .is_some_and(|r| r.frames.is_empty() && r.retired.is_empty());
    if done {
        all.retired.remove(&h);
    }
    result
}
fn detach_cpu_frames(all: &mut Registry, context: u64) -> Result<(), Status> {
    let renderer = all.retired.get_mut(&context).ok_or(STALE_HANDLE)?;
    let ids: Vec<_> = renderer
        .frames
        .iter()
        .filter(|(_, f)| f.image_ready && !f.texture_leased)
        .map(|(&id, _)| id)
        .collect();
    all.cpu_frames
        .try_reserve(ids.len())
        .map_err(|_| BUDGET_EXCEEDED)?;
    for id in ids {
        let frame = renderer.frames.remove(&id).unwrap();
        let cpu = frame.into_cpu(id, renderer.owner, renderer.config.max_wait_ms)?;
        all.cpu_frames.insert((context, id), cpu);
    }
    Ok(())
}
fn next_context() -> Result<u64, Status> {
    let mut current = NEXT_CONTEXT.load(Ordering::Acquire);
    loop {
        let next = current.checked_add(1).ok_or(INTERNAL_ERROR)?;
        match NEXT_CONTEXT.compare_exchange_weak(current, next, Ordering::AcqRel, Ordering::Acquire)
        {
            Ok(_) => return Ok(current),
            Err(value) => current = value,
        }
    }
}
unsafe fn write_output<T>(ptr: *mut T, value: T) -> Result<(), Status> {
    output_valid(ptr)?;
    ptr.write(value);
    Ok(())
}

/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_default_context_desc(output: *mut ContextDesc) -> Status {
    boundary(|| write_output(output, ContextDesc::default()))
}
/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_context_create(
    desc: *const ContextDesc,
    output: *mut u64,
) -> Status {
    boundary(|| {
        output_valid(output)?;
        let desc = input(desc)?;
        resources::validate_context(&desc)?;
        let renderer = Renderer::create(desc)?;
        let handle = next_context()?;
        let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
        all.live.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        all.live.insert(handle, renderer);
        output.write(handle);
        Ok(())
    })
}
/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_context_capabilities(
    context: u64,
    output: *mut Capabilities,
) -> Status {
    boundary(|| {
        output_valid(output)?;
        let value = with_context(context, |r| Ok(r.capabilities()))?;
        output.write(value);
        Ok(())
    })
}
/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_context_last_error(
    context: u64,
    address: u64,
    capacity: u32,
    required: *mut u32,
) -> Status {
    boundary(|| {
        output_valid(required)?;
        with_context(context, |r| {
            let count = u32::try_from(r.last_error.len() + 1).map_err(|_| INTERNAL_ERROR)?;
            if capacity == 0 {
                required.write(count);
                return Ok(());
            }
            if address == 0
                || address > usize::MAX as u64
                || (address as usize).checked_add(capacity as usize).is_none()
            {
                return Err(INVALID_ARGUMENT);
            }
            if capacity < count {
                return Err(BUDGET_EXCEEDED);
            }
            std::ptr::copy_nonoverlapping(
                r.last_error.as_ptr(),
                address as *mut u8,
                r.last_error.len(),
            );
            (address as *mut u8).add(r.last_error.len()).write(0);
            required.write(count);
            Ok(())
        })
    })
}
#[no_mangle]
pub extern "C" fn rpf3d_context_reset(context: u64) -> Status {
    boundary(|| {
        let config = with_context(context, |r| {
            if !r.frames.is_empty() {
                return Err(BUSY);
            }
            let _ = r.poll();
            if !r.retired.is_empty() {
                return Err(PENDING);
            }
            Ok(r.config)
        })?;
        // Candidate device is created outside the global registry lock. Failure leaves
        // the old device generation and every good resource untouched.
        let candidate = Renderer::create(config)?;
        let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
        let old = all.live.get(&context).ok_or(STALE_HANDLE)?;
        old.owner()?;
        if !old.frames.is_empty() || !old.retired.is_empty() {
            return Err(BUSY);
        }
        all.live.insert(context, candidate);
        Ok(())
    })
}
#[no_mangle]
pub extern "C" fn rpf3d_context_destroy(context: u64) -> Status {
    boundary(|| {
        let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
        all.live.get(&context).ok_or(STALE_HANDLE)?.owner()?;
        all.retired.try_reserve(1).map_err(|_| BUDGET_EXCEEDED)?;
        let count = all.live[&context].frames.len();
        all.cpu_frames
            .try_reserve(count)
            .map_err(|_| BUDGET_EXCEEDED)?;
        let r = all.live.get_mut(&context).unwrap();
        let _ = r.poll();
        // Logical destruction invalidates every scene/resource operation while
        // retaining independent frame bytes and submitted generations. The owner
        // thread continues release/poll through the separate retirement registry.
        r.viewports.clear();
        r.meshes.clear();
        r.materials.clear();
        r.textures.clear();
        let renderer = all.live.remove(&context).unwrap();
        // Already copied CPU-only images move their Vec and payload charge without
        // reallocating or changing addresses. They no longer retain a GPU device,
        // targets, resource cache, pipeline or mapped readback buffer.
        all.retired.insert(context, renderer);
        detach_cpu_frames(&mut all, context)?;
        if all
            .retired
            .get(&context)
            .is_some_and(|r| r.frames.is_empty() && r.retired.is_empty())
        {
            all.retired.remove(&context);
        }
        Ok(())
    })
}
macro_rules! upload {
    ($name:ident,$record:ty,$method:ident) => {
        /// Calls the version-one borrowed-memory native boundary.
        ///
        /// # Safety
        /// Input records and addressed arrays must remain initialized/readable
        /// during the call. Outputs must identify distinct writable storage.
        /// The context must be operated on its original owner OS thread.
        #[no_mangle]
        pub unsafe extern "C" fn $name(
            context: u64,
            desc: *const $record,
            output: *mut u64,
        ) -> Status {
            boundary(|| {
                output_valid(output)?;
                let record = input(desc)?;
                let handle = with_context(context, |r| r.$method(record))?;
                output.write(handle);
                Ok(())
            })
        }
    };
}
upload!(rpf3d_mesh_upload, MeshDesc, mesh_upload);
upload!(rpf3d_texture_upload, TextureDesc, texture_upload);
upload!(rpf3d_material_upload, MaterialDesc, material_upload);
upload!(rpf3d_viewport_set, ViewportDesc, viewport_set);
macro_rules! set_record {
    ($name:ident,$record:ty,$method:ident) => {
        /// Calls the version-one borrowed-memory native boundary.
        ///
        /// # Safety
        /// Input records and addressed arrays must remain initialized/readable
        /// during the call. Outputs must identify distinct writable storage.
        /// The context must be operated on its original owner OS thread.
        #[no_mangle]
        pub unsafe extern "C" fn $name(context: u64, desc: *const $record) -> Status {
            boundary(|| {
                let record = input(desc)?;
                with_context(context, |r| r.$method(record))
            })
        }
    };
}
set_record!(rpf3d_camera_set, CameraDesc, camera_set);
set_record!(rpf3d_lights_set, LightsDesc, lights_set);
set_record!(rpf3d_scene_delta, SceneDelta, scene_delta);
#[no_mangle]
pub extern "C" fn rpf3d_resource_release(context: u64, handle: u64) -> Status {
    boundary(|| with_context(context, |r| r.resource_release(handle)))
}
#[no_mangle]
pub extern "C" fn rpf3d_viewport_release(context: u64, handle: u64) -> Status {
    boundary(|| with_context(context, |r| r.viewport_release(handle)))
}
#[no_mangle]
pub extern "C" fn rpf3d_scene_clear(context: u64, viewport: u64, revision: u64) -> Status {
    boundary(|| with_context(context, |r| r.scene_clear(viewport, revision)))
}
/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_render(context: u64, viewport: u64, output: *mut u64) -> Status {
    boundary(|| {
        output_valid(output)?;
        let frame = with_context(context, |r| r.render(viewport))?;
        output.write(frame);
        Ok(())
    })
}
/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_frame_acquire_image(
    context: u64,
    frame: u64,
    wait: u32,
    output: *mut ImageLease,
) -> Status {
    boundary(|| {
        output_valid(output)?;
        {
            let all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
            if let Some(cpu) = all.cpu_frames.get(&(context, frame)) {
                cpu.owner()?;
                if wait > cpu.max_wait {
                    return Err(INVALID_ARGUMENT);
                }
                output.write(cpu.image);
                return Ok(());
            }
        }
        let image = with_frame_context(context, |r| r.frame_image(frame, wait))?;
        output.write(image);
        Ok(())
    })
}
/// Calls the version-one borrowed-memory native boundary.
///
/// # Safety
/// Nonnull inputs and their addressed arrays must remain initialized/readable
/// during the call. Outputs must identify distinct writable storage of their
/// declared type. Call context operations only on the context owner OS thread.
#[no_mangle]
pub unsafe extern "C" fn rpf3d_frame_acquire_texture(
    context: u64,
    frame: u64,
    output: *mut TextureLease,
) -> Status {
    boundary(|| {
        output_valid(output)?;
        {
            let all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
            if let Some(cpu) = all.cpu_frames.get(&(context, frame)) {
                cpu.owner()?;
                return Err(UNSUPPORTED);
            }
        }
        let texture = with_frame_context(context, |r| r.frame_texture(frame))?;
        output.write(texture);
        Ok(())
    })
}
#[no_mangle]
pub extern "C" fn rpf3d_frame_release(context: u64, frame: u64) -> Status {
    boundary(|| {
        {
            let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
            if let Some(cpu) = all.cpu_frames.get(&(context, frame)) {
                cpu.owner()?;
                all.cpu_frames.remove(&(context, frame));
                return Ok(());
            }
        }
        with_frame_context(context, |r| r.frame_release(frame))
    })
}
#[no_mangle]
pub extern "C" fn rpf3d_poll(context: u64) -> Status {
    boundary(|| {
        let mut all = registry().lock().map_err(|_| INTERNAL_ERROR)?;
        if let Some(renderer) = all.live.get_mut(&context) {
            return renderer.poll();
        }
        let has_cpu = all.cpu_frames.keys().any(|(ctx, _)| *ctx == context);
        let Some(renderer) = all.retired.get_mut(&context) else {
            if has_cpu {
                all.cpu_frames
                    .iter()
                    .find(|((ctx, _), _)| *ctx == context)
                    .unwrap()
                    .1
                    .owner()?;
                return Err(PENDING);
            }
            return Err(STALE_HANDLE);
        };
        renderer.owner()?;
        let result = renderer.poll();
        if renderer.frames.is_empty() && renderer.retired.is_empty() {
            all.retired.remove(&context);
            return if has_cpu { Err(PENDING) } else { Ok(()) };
        }
        result?;
        Err(PENDING)
    })
}

/// Actual same-device composition seam. The callback may submit work with the
/// queue but must not call this ABI recursively. No external native handle is
/// manufactured; the frame keeps its color texture alive until explicit release.
/// This API does not perform window composition or promise interop with Skia.
pub fn with_gpu_frame<T>(
    context: u64,
    frame: u64,
    compose: impl FnOnce(&wgpu::Device, &wgpu::Queue, &wgpu::TextureView, wgpu::Extent3d) -> T,
) -> Result<T, Status> {
    with_frame_context(context, |r| {
        r.ready()?;
        let f = r.frames.get_mut(&frame).ok_or(STALE_HANDLE)?;
        f.texture_leased = true;
        Ok(compose(
            &r.gpu.device,
            &r.gpu.queue,
            &f.slot.view,
            gpu::extent(f.targets.width, f.targets.height),
        ))
    })
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn abi_layout_and_invalid_addresses() {
        assert_eq!(std::mem::size_of::<ContextDesc>(), 80);
        assert_eq!(std::mem::size_of::<Vertex>(), 32);
        assert_eq!(std::mem::size_of::<MaterialLayer>(), 64);
        assert_eq!(std::mem::size_of::<Light>(), 72);
        assert_eq!(std::mem::size_of::<Instance>(), 176);
        assert_eq!(std::mem::size_of::<ImageLease>(), 80);
        assert_eq!(std::mem::size_of::<TextureLease>(), 56);
        unsafe {
            assert_eq!(array::<Vertex>(0, 1, 32).unwrap_err(), INVALID_ARGUMENT);
            assert_eq!(array::<Vertex>(0, 1, 31).unwrap_err(), ABI_MISMATCH);
            assert_eq!(
                rpf3d_default_context_desc(std::ptr::null_mut()),
                INVALID_ARGUMENT
            );
        }
        assert_eq!(rpf3d_poll(u64::MAX), STALE_HANDLE);
        let invalid = ContextDesc {
            max_lights: u32::MAX,
            ..Default::default()
        };
        let mut unchanged = 42;
        unsafe {
            assert_eq!(
                rpf3d_context_create(&invalid, &mut unchanged),
                INVALID_ARGUMENT
            );
        }
        assert_eq!(unchanged, 42);
    }
    #[test]
    #[ignore = "requires confirmed fallback Vulkan adapter"]
    fn destroyed_device_preserves_acquired_cpu_lease_and_reset_changes_generation() {
        let config = ContextDesc {
            backend_mask: 1,
            force_fallback_adapter: 1,
            max_texture_dimension: 64,
            max_viewport_dimension: 64,
            ..Default::default()
        };
        let mut context = 0;
        unsafe {
            assert_eq!(rpf3d_context_create(&config, &mut context), OK);
        }
        let desc = ViewportDesc {
            header: Header::of::<ViewportDesc>(),
            handle: 0,
            revision: 1,
            pixel_width: 8,
            pixel_height: 8,
            clear_linear_rgba: [1., 0., 0., 1.],
            reserved: [0; 2],
        };
        let mut viewport = 0;
        unsafe {
            assert_eq!(rpf3d_viewport_set(context, &desc, &mut viewport), OK);
        }
        let camera = CameraDesc {
            header: Header::of::<CameraDesc>(),
            viewport_handle: viewport,
            revision: 1,
            view_row_major: math::IDENTITY,
            projection_row_major: math::IDENTITY,
        };
        unsafe {
            assert_eq!(rpf3d_camera_set(context, &camera), OK);
        }
        let mut frame = 0;
        unsafe {
            assert_eq!(rpf3d_render(context, viewport, &mut frame), OK);
        }
        let mut lease = std::mem::MaybeUninit::<ImageLease>::uninit();
        let deadline = std::time::Instant::now() + std::time::Duration::from_secs(5);
        loop {
            let status =
                unsafe { rpf3d_frame_acquire_image(context, frame, 50, lease.as_mut_ptr()) };
            if status == OK {
                break;
            }
            assert_eq!(status, PENDING);
            assert!(std::time::Instant::now() < deadline);
        }
        let lease = unsafe { lease.assume_init() };
        let generation = with_context(context, |r| {
            r.gpu.device.destroy();
            Ok(r.handles.epoch)
        })
        .unwrap();
        assert_eq!(rpf3d_poll(context), DEVICE_LOST);
        let mut reacquired = std::mem::MaybeUninit::uninit();
        unsafe {
            assert_eq!(
                rpf3d_frame_acquire_image(context, frame, 0, reacquired.as_mut_ptr()),
                OK
            );
        }
        assert_eq!(
            unsafe { reacquired.assume_init() }.bytes_address,
            lease.bytes_address
        );
        assert_eq!(
            unsafe { std::slice::from_raw_parts(lease.bytes_address as *const u8, 4) },
            [0, 0, 255, 255]
        );
        assert_eq!(rpf3d_frame_release(context, frame), OK);
        assert_eq!(rpf3d_context_reset(context), OK);
        assert_ne!(
            with_context(context, |r| Ok(r.handles.epoch)).unwrap(),
            generation
        );
        assert_eq!(rpf3d_viewport_release(context, viewport), STALE_HANDLE);
        assert_eq!(rpf3d_context_destroy(context), OK);
    }
    #[test]
    #[ignore = "requires confirmed fallback Vulkan adapter"]
    fn cpu_image_retirement_drops_gpu_renderer_before_final_release() {
        let config = ContextDesc {
            backend_mask: 1,
            force_fallback_adapter: 1,
            max_texture_dimension: 64,
            max_viewport_dimension: 64,
            ..Default::default()
        };
        let mut context = 0;
        unsafe {
            assert_eq!(rpf3d_context_create(&config, &mut context), OK);
        }
        let desc = ViewportDesc {
            header: Header::of::<ViewportDesc>(),
            handle: 0,
            revision: 1,
            pixel_width: 8,
            pixel_height: 8,
            clear_linear_rgba: [1., 0., 0., 1.],
            reserved: [0; 2],
        };
        let mut viewport = 0;
        unsafe {
            assert_eq!(rpf3d_viewport_set(context, &desc, &mut viewport), OK);
        }
        let camera = CameraDesc {
            header: Header::of::<CameraDesc>(),
            viewport_handle: viewport,
            revision: 1,
            view_row_major: math::IDENTITY,
            projection_row_major: math::IDENTITY,
        };
        unsafe {
            assert_eq!(rpf3d_camera_set(context, &camera), OK);
        }
        let mut frame = 0;
        unsafe {
            assert_eq!(rpf3d_render(context, viewport, &mut frame), OK);
        }
        let mut lease = std::mem::MaybeUninit::<ImageLease>::uninit();
        let deadline = std::time::Instant::now() + std::time::Duration::from_secs(5);
        loop {
            let status =
                unsafe { rpf3d_frame_acquire_image(context, frame, 50, lease.as_mut_ptr()) };
            if status == OK {
                break;
            }
            assert_eq!(status, PENDING);
            assert!(std::time::Instant::now() < deadline);
        }
        let lease = unsafe { lease.assume_init() };
        assert_eq!(rpf3d_context_destroy(context), OK);
        {
            let all = registry().lock().unwrap();
            assert!(!all.live.contains_key(&context));
            assert!(!all.retired.contains_key(&context));
            assert_eq!(
                all.cpu_frames[&(context, frame)].image.bytes_address,
                lease.bytes_address
            );
        }
        assert_eq!(
            unsafe { std::slice::from_raw_parts(lease.bytes_address as *const u8, 4) },
            [0, 0, 255, 255]
        );
        assert_eq!(rpf3d_frame_release(context, frame), OK);
        assert!(!registry()
            .lock()
            .unwrap()
            .cpu_frames
            .contains_key(&(context, frame)));
    }
}
