use crate::{
    abi::*,
    lifetime::{Budget, Charge},
    math,
};
use bytemuck::{Pod, Zeroable};
use std::{
    future::Future,
    sync::{
        atomic::{AtomicBool, Ordering},
        Arc, Mutex,
    },
    task::{Context, Poll, Waker},
    time::{Duration, Instant},
};
use wgpu::util::DeviceExt;

#[repr(C)]
#[derive(Clone, Copy, Pod, Zeroable)]
pub struct CameraUniform {
    pub matrix: [[f32; 4]; 4],
    pub eye: [f32; 4],
    pub info: [u32; 4],
}
#[repr(C)]
#[derive(Clone, Copy, Pod, Zeroable)]
pub struct WorldUniform {
    pub matrix: [[f32; 4]; 4],
    pub normal: [[f32; 4]; 4],
    pub info: [u32; 4],
}
#[repr(C)]
#[derive(Clone, Copy, Pod, Zeroable)]
pub struct MaterialUniform {
    pub diffuse: [f32; 4],
    pub ambient: [f32; 4],
    pub specular: [f32; 4],
    pub emissive: [f32; 4],
    pub info: [f32; 4],
}
#[repr(C)]
#[derive(Clone, Copy, Pod, Zeroable)]
pub struct LightUniform {
    pub color_kind: [f32; 4],
    pub position_range: [f32; 4],
    pub direction_inner: [f32; 4],
    pub attenuation_outer: [f32; 4],
}

pub struct Gpu {
    pub device: wgpu::Device,
    pub queue: wgpu::Queue,
    pub info: wgpu::AdapterInfo,
    pub pipeline: wgpu::RenderPipeline,
    pub camera_layout: wgpu::BindGroupLayout,
    pub world_layout: wgpu::BindGroupLayout,
    pub material_layout: wgpu::BindGroupLayout,
    pub sampler: wgpu::Sampler,
    pub white: wgpu::TextureView,
    pub lost: Arc<AtomicBool>,
    pub error: Arc<AtomicBool>,
    pub diagnostic: Arc<Mutex<String>>,
    pub _charge: Charge,
}
static STARTING: AtomicBool = AtomicBool::new(false);
struct StartupGuard;
impl Drop for StartupGuard {
    fn drop(&mut self) {
        STARTING.store(false, Ordering::Release);
    }
}

impl Gpu {
    /// Drivers cannot be forcibly interrupted. A single bounded startup worker owns
    /// copied configuration only; an abandoned result destroys itself on completion.
    pub fn create(desc: ContextDesc, budget: Arc<Budget>) -> Result<Self, Status> {
        if STARTING
            .compare_exchange(false, true, Ordering::AcqRel, Ordering::Acquire)
            .is_err()
        {
            return Err(BUSY);
        }
        let (send, recv) = std::sync::mpsc::sync_channel(1);
        let guard = StartupGuard;
        std::thread::Builder::new()
            .name("rpf3d-adapter".into())
            .spawn(move || {
                let _guard = guard;
                let result = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
                    pollster::block_on(Self::initialize(desc, budget))
                }))
                .unwrap_or(Err(GPU_FAILURE));
                let _ = send.send(result);
            })
            .map_err(|_| INTERNAL_ERROR)?;
        recv.recv_timeout(std::time::Duration::from_secs(10))
            .map_err(|_| ADAPTER_UNAVAILABLE)?
    }
    async fn initialize(desc: ContextDesc, budget: Arc<Budget>) -> Result<Self, Status> {
        let charge = budget.reserve(4096)?;
        let mut backends = wgpu::Backends::empty();
        if desc.backend_mask & 1 != 0 {
            backends |= wgpu::Backends::VULKAN;
        }
        if desc.backend_mask & 2 != 0 {
            backends |= wgpu::Backends::METAL;
        }
        if desc.backend_mask & 4 != 0 {
            backends |= wgpu::Backends::DX12;
        }
        let instance = wgpu::Instance::new(wgpu::InstanceDescriptor {
            backends,
            ..wgpu::InstanceDescriptor::new_without_display_handle()
        });
        let adapter = instance
            .request_adapter(&wgpu::RequestAdapterOptions {
                power_preference: wgpu::PowerPreference::HighPerformance,
                force_fallback_adapter: desc.force_fallback_adapter != 0,
                compatible_surface: None,
                apply_limit_buckets: false,
            })
            .await
            .map_err(|_| ADAPTER_UNAVAILABLE)?;
        let info = adapter.get_info();
        let limits = wgpu::Limits::default().using_resolution(adapter.limits());
        if desc.max_texture_dimension > limits.max_texture_dimension_2d
            || desc.max_viewport_dimension > limits.max_texture_dimension_2d
        {
            return Err(UNSUPPORTED);
        }
        let (device, queue) = adapter
            .request_device(&wgpu::DeviceDescriptor {
                label: Some("RPF independent viewport device"),
                required_features: wgpu::Features::empty(),
                required_limits: limits,
                experimental_features: wgpu::ExperimentalFeatures::disabled(),
                memory_hints: wgpu::MemoryHints::MemoryUsage,
                trace: wgpu::Trace::Off,
            })
            .await
            .map_err(|_| GPU_FAILURE)?;
        let lost = Arc::new(AtomicBool::new(false));
        let lost_callback = lost.clone();
        device.set_device_lost_callback(move |_, _| {
            lost_callback.store(true, Ordering::Release);
        });
        let error = Arc::new(AtomicBool::new(false));
        let error_callback = error.clone();
        let diagnostic = Arc::new(Mutex::new(String::new()));
        let diagnostic_callback = diagnostic.clone();
        device.on_uncaptured_error(Arc::new(move |failure: wgpu::Error| {
            if let Ok(mut text) = diagnostic_callback.lock() {
                *text = failure.to_string();
            }
            error_callback.store(true, Ordering::Release);
        }));
        let camera_layout = device.create_bind_group_layout(&wgpu::BindGroupLayoutDescriptor {
            label: Some("camera/lights"),
            entries: &[
                buffer_entry(
                    0,
                    wgpu::ShaderStages::VERTEX_FRAGMENT,
                    wgpu::BufferBindingType::Uniform,
                ),
                buffer_entry(
                    1,
                    wgpu::ShaderStages::FRAGMENT,
                    wgpu::BufferBindingType::Storage { read_only: true },
                ),
            ],
        });
        let world_layout = device.create_bind_group_layout(&wgpu::BindGroupLayoutDescriptor {
            label: Some("instance"),
            entries: &[buffer_entry(
                0,
                wgpu::ShaderStages::VERTEX_FRAGMENT,
                wgpu::BufferBindingType::Uniform,
            )],
        });
        let material_layout = device.create_bind_group_layout(&wgpu::BindGroupLayoutDescriptor {
            label: Some("material"),
            entries: &[
                buffer_entry(
                    0,
                    wgpu::ShaderStages::FRAGMENT,
                    wgpu::BufferBindingType::Uniform,
                ),
                wgpu::BindGroupLayoutEntry {
                    binding: 1,
                    visibility: wgpu::ShaderStages::FRAGMENT,
                    ty: wgpu::BindingType::Texture {
                        sample_type: wgpu::TextureSampleType::Float { filterable: true },
                        view_dimension: wgpu::TextureViewDimension::D2,
                        multisampled: false,
                    },
                    count: None,
                },
                wgpu::BindGroupLayoutEntry {
                    binding: 2,
                    visibility: wgpu::ShaderStages::FRAGMENT,
                    ty: wgpu::BindingType::Sampler(wgpu::SamplerBindingType::Filtering),
                    count: None,
                },
            ],
        });
        let shader = device.create_shader_module(wgpu::ShaderModuleDescriptor {
            label: Some("RPF independent viewport WGSL"),
            source: wgpu::ShaderSource::Wgsl(include_str!("../shaders/viewport.wgsl").into()),
        });
        let layout = device.create_pipeline_layout(&wgpu::PipelineLayoutDescriptor {
            label: Some("viewport"),
            bind_group_layouts: &[
                Some(&camera_layout),
                Some(&world_layout),
                Some(&material_layout),
                Some(&material_layout),
            ],
            immediate_size: 0,
        });
        let attributes = wgpu::vertex_attr_array![0=>Float32x3,1=>Float32x3,2=>Float32x2];
        let pipeline = device.create_render_pipeline(&wgpu::RenderPipelineDescriptor {
            label: Some("opaque indexed viewport"),
            layout: Some(&layout),
            vertex: wgpu::VertexState {
                module: &shader,
                entry_point: Some("vs_main"),
                compilation_options: Default::default(),
                buffers: &[Some(wgpu::VertexBufferLayout {
                    array_stride: 32,
                    step_mode: wgpu::VertexStepMode::Vertex,
                    attributes: &attributes,
                })],
            },
            primitive: wgpu::PrimitiveState {
                topology: wgpu::PrimitiveTopology::TriangleList,
                front_face: wgpu::FrontFace::Ccw,
                cull_mode: None,
                ..Default::default()
            },
            depth_stencil: Some(wgpu::DepthStencilState {
                format: wgpu::TextureFormat::Depth32Float,
                depth_write_enabled: Some(true),
                depth_compare: Some(wgpu::CompareFunction::Less),
                stencil: Default::default(),
                bias: Default::default(),
            }),
            multisample: Default::default(),
            fragment: Some(wgpu::FragmentState {
                module: &shader,
                entry_point: Some("fs_main"),
                compilation_options: Default::default(),
                targets: &[Some(wgpu::ColorTargetState {
                    format: wgpu::TextureFormat::Bgra8Unorm,
                    blend: None,
                    write_mask: wgpu::ColorWrites::ALL,
                })],
            }),
            multiview_mask: None,
            cache: None,
        });
        let sampler = device.create_sampler(&wgpu::SamplerDescriptor {
            label: Some("clamped opaque image"),
            mag_filter: wgpu::FilterMode::Linear,
            min_filter: wgpu::FilterMode::Linear,
            ..Default::default()
        });
        let texture = color_texture(
            &device,
            1,
            1,
            wgpu::TextureFormat::Rgba8UnormSrgb,
            wgpu::TextureUsages::TEXTURE_BINDING | wgpu::TextureUsages::COPY_DST,
        );
        queue.write_texture(
            texture.as_image_copy(),
            &[255, 255, 255, 255],
            wgpu::TexelCopyBufferLayout {
                offset: 0,
                bytes_per_row: Some(4),
                rows_per_image: Some(1),
            },
            extent(1, 1),
        );
        let white = texture.create_view(&Default::default());
        // Force one nonblocking poll to expose synchronous pipeline validation.
        device.poll(wgpu::PollType::Poll).map_err(|_| DEVICE_LOST)?;
        if error.load(Ordering::Acquire) {
            return Err(GPU_FAILURE);
        }
        Ok(Self {
            device,
            queue,
            info,
            pipeline,
            camera_layout,
            world_layout,
            material_layout,
            sampler,
            white,
            lost,
            error,
            diagnostic,
            _charge: charge,
        })
    }
    pub fn check(&self) -> Result<(), Status> {
        if self.lost.load(Ordering::Acquire) {
            Err(DEVICE_LOST)
        } else if self.error.load(Ordering::Acquire) {
            Err(GPU_FAILURE)
        } else {
            Ok(())
        }
    }
    /// Scope recoverable transfer failures so they do not poison a device that
    /// still owns the previous good generation. Never block waiting for the GPU.
    pub fn checked<T>(&self, operation: impl FnOnce() -> Result<T, Status>) -> Result<T, Status> {
        self.check()?;
        let memory_scope = self.device.push_error_scope(wgpu::ErrorFilter::OutOfMemory);
        let validation_scope = self.device.push_error_scope(wgpu::ErrorFilter::Validation);
        let result = std::panic::catch_unwind(std::panic::AssertUnwindSafe(operation));
        let validation = validation_scope.pop();
        let memory = memory_scope.pop();
        let deadline = Instant::now() + Duration::from_millis(100);
        let a = self.poll_future(validation, deadline)?;
        let b = self.poll_future(memory, deadline)?;
        if let Some(failure) = a.or(b) {
            if let Ok(mut text) = self.diagnostic.lock() {
                *text = failure.to_string();
            }
            return Err(GPU_FAILURE);
        }
        self.check()?;
        result.map_err(|_| GPU_FAILURE)?
    }
    fn poll_future<F: Future>(&self, future: F, deadline: Instant) -> Result<F::Output, Status> {
        let waker = Waker::noop();
        let mut context = Context::from_waker(waker);
        let mut future = Box::pin(future);
        loop {
            if let Poll::Ready(value) = future.as_mut().poll(&mut context) {
                return Ok(value);
            }
            self.device
                .poll(wgpu::PollType::Poll)
                .map_err(|_| DEVICE_LOST)?;
            if Instant::now() >= deadline {
                return Err(GPU_FAILURE);
            }
            std::thread::sleep(Duration::from_millis(1));
        }
    }
    pub fn uniform<T: Pod>(&self, label: &str, value: &T) -> wgpu::Buffer {
        self.device
            .create_buffer_init(&wgpu::util::BufferInitDescriptor {
                label: Some(label),
                contents: bytemuck::bytes_of(value),
                usage: wgpu::BufferUsages::UNIFORM | wgpu::BufferUsages::COPY_DST,
            })
    }
    pub fn material_bind(
        &self,
        buffer: &wgpu::Buffer,
        texture: &wgpu::TextureView,
    ) -> wgpu::BindGroup {
        self.device.create_bind_group(&wgpu::BindGroupDescriptor {
            label: Some("persistent material"),
            layout: &self.material_layout,
            entries: &[
                wgpu::BindGroupEntry {
                    binding: 0,
                    resource: buffer.as_entire_binding(),
                },
                wgpu::BindGroupEntry {
                    binding: 1,
                    resource: wgpu::BindingResource::TextureView(texture),
                },
                wgpu::BindGroupEntry {
                    binding: 2,
                    resource: wgpu::BindingResource::Sampler(&self.sampler),
                },
            ],
        })
    }
}
fn buffer_entry(
    binding: u32,
    visibility: wgpu::ShaderStages,
    ty: wgpu::BufferBindingType,
) -> wgpu::BindGroupLayoutEntry {
    wgpu::BindGroupLayoutEntry {
        binding,
        visibility,
        ty: wgpu::BindingType::Buffer {
            ty,
            has_dynamic_offset: false,
            min_binding_size: None,
        },
        count: None,
    }
}
pub fn extent(width: u32, height: u32) -> wgpu::Extent3d {
    wgpu::Extent3d {
        width,
        height,
        depth_or_array_layers: 1,
    }
}
pub fn color_texture(
    device: &wgpu::Device,
    width: u32,
    height: u32,
    format: wgpu::TextureFormat,
    usage: wgpu::TextureUsages,
) -> wgpu::Texture {
    device.create_texture(&wgpu::TextureDescriptor {
        label: Some("persistent viewport image"),
        size: extent(width, height),
        mip_level_count: 1,
        sample_count: 1,
        dimension: wgpu::TextureDimension::D2,
        format,
        usage,
        view_formats: &[],
    })
}
pub fn clear_color(linear: [f32; 4]) -> wgpu::Color {
    wgpu::Color {
        r: math::srgb(linear[0]) * linear[3] as f64,
        g: math::srgb(linear[1]) * linear[3] as f64,
        b: math::srgb(linear[2]) * linear[3] as f64,
        a: linear[3] as f64,
    }
}
