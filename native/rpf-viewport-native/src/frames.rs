use crate::{
    abi::*,
    gpu::{self, Gpu},
    lifetime::{Budget, Charge},
    resources::{DrawInstance, Material, Mesh},
};
use std::{
    sync::{
        atomic::{AtomicU8, Ordering},
        Arc, Mutex,
    },
    thread::ThreadId,
};

pub const MAP_PENDING: u8 = 0;
pub const MAP_READY: u8 = 1;
pub const MAP_FAILED: u8 = 2;
pub struct SlotData {
    pub busy: bool,
    pub pixels: Vec<u8>,
    pub charge: Option<Charge>,
}
pub struct Slot {
    pub texture: wgpu::Texture,
    pub view: wgpu::TextureView,
    pub readback: wgpu::Buffer,
    pub data: Mutex<SlotData>,
}
pub struct Targets {
    pub width: u32,
    pub height: u32,
    pub padded_row: u32,
    pub depth: wgpu::TextureView,
    pub _depth_texture: wgpu::Texture,
    pub slots: Vec<Arc<Slot>>,
    pub _charge: Charge,
}
impl Targets {
    pub fn create(
        gpu: &Gpu,
        budget: &Arc<Budget>,
        width: u32,
        height: u32,
        slots: u32,
    ) -> Result<Arc<Self>, Status> {
        let padded_row = (width.checked_mul(4).ok_or(INVALID_ARGUMENT)? + 255) & !255;
        let pixels = width as u64 * height as u64 * 4;
        let staging = padded_row as u64 * height as u64;
        if staging > gpu.device.limits().max_buffer_size {
            return Err(BUDGET_EXCEEDED);
        }
        // Color, mapped GPU staging, persistent packed CPU image, and shared depth.
        let charge = budget.reserve(pixels + slots as u64 * (pixels + staging))?;
        gpu.checked(|| {
            let depth_texture = gpu::color_texture(
                &gpu.device,
                width,
                height,
                wgpu::TextureFormat::Depth32Float,
                wgpu::TextureUsages::RENDER_ATTACHMENT,
            );
            let depth = depth_texture.create_view(&Default::default());
            let mut images = Vec::with_capacity(slots as usize);
            for _ in 0..slots {
                let cpu_charge = budget.reserve(pixels)?;
                let texture = gpu::color_texture(
                    &gpu.device,
                    width,
                    height,
                    wgpu::TextureFormat::Bgra8Unorm,
                    wgpu::TextureUsages::RENDER_ATTACHMENT
                        | wgpu::TextureUsages::COPY_SRC
                        | wgpu::TextureUsages::TEXTURE_BINDING,
                );
                let view = texture.create_view(&Default::default());
                let readback = gpu.device.create_buffer(&wgpu::BufferDescriptor {
                    label: Some("persistent viewport readback"),
                    size: staging,
                    usage: wgpu::BufferUsages::COPY_DST | wgpu::BufferUsages::MAP_READ,
                    mapped_at_creation: false,
                });
                let mut bytes = Vec::new();
                bytes
                    .try_reserve_exact(pixels as usize)
                    .map_err(|_| BUDGET_EXCEEDED)?;
                bytes.resize(pixels as usize, 0);
                images.push(Arc::new(Slot {
                    texture,
                    view,
                    readback,
                    data: Mutex::new(SlotData {
                        busy: false,
                        pixels: bytes,
                        charge: Some(cpu_charge),
                    }),
                }));
            }
            gpu.check()?;
            Ok(Arc::new(Self {
                width,
                height,
                padded_row,
                depth,
                _depth_texture: depth_texture,
                slots: images,
                _charge: charge,
            }))
        })
    }
    pub fn claim(&self) -> Result<Arc<Slot>, Status> {
        for slot in &self.slots {
            let mut data = slot.data.lock().map_err(|_| INTERNAL_ERROR)?;
            if !data.busy {
                data.busy = true;
                return Ok(slot.clone());
            }
        }
        Err(BUSY)
    }
}
pub struct DrawRefs {
    pub mesh: Arc<Mesh>,
    pub front: Arc<Material>,
    pub back: Arc<Material>,
    pub instance: Arc<DrawInstance>,
}
pub struct Frame {
    pub viewport: u64,
    pub scene_revision: u64,
    pub camera_revision: u64,
    pub light_revision: u64,
    pub serial: u64,
    pub targets: Arc<Targets>,
    pub slot: Arc<Slot>,
    pub signal: Arc<AtomicU8>,
    pub image_ready: bool,
    pub texture_leased: bool,
    pub draws: Vec<DrawRefs>,
}
impl Frame {
    pub fn gpu_ready(&self) -> bool {
        self.signal.load(Ordering::Acquire) != MAP_PENDING
    }
    pub fn retire(&mut self) -> Result<bool, Status> {
        if !self.gpu_ready() {
            return Ok(false);
        }
        if !self.image_ready && self.signal.load(Ordering::Acquire) == MAP_READY {
            self.slot.readback.unmap();
        }
        self.draws.clear();
        self.slot.data.lock().map_err(|_| INTERNAL_ERROR)?.busy = false;
        Ok(true)
    }
    pub fn image(&mut self, handle: u64) -> Result<ImageLease, Status> {
        if !self.image_ready {
            match self.signal.load(Ordering::Acquire) {
                MAP_PENDING => return Err(PENDING),
                MAP_FAILED => return Err(GPU_FAILURE),
                _ => {}
            }
        }
        let mut data = self.slot.data.lock().map_err(|_| INTERNAL_ERROR)?;
        if !self.image_ready {
            let mapped = self
                .slot
                .readback
                .slice(..)
                .get_mapped_range()
                .map_err(|_| GPU_FAILURE)?;
            let row_bytes = self.targets.width as usize * 4;
            for row in 0..self.targets.height as usize {
                data.pixels[row * row_bytes..(row + 1) * row_bytes].copy_from_slice(
                    &mapped[row * self.targets.padded_row as usize
                        ..row * self.targets.padded_row as usize + row_bytes],
                );
            }
            drop(mapped);
            self.slot.readback.unmap();
            self.image_ready = true;
            self.draws.clear();
        }
        Ok(ImageLease {
            header: Header::of::<ImageLease>(),
            frame_handle: handle,
            viewport_handle: self.viewport,
            scene_revision: self.scene_revision,
            camera_revision: self.camera_revision,
            light_revision: self.light_revision,
            bytes_address: data.pixels.as_ptr() as u64,
            byte_count: data.pixels.len() as u64,
            pixel_width: self.targets.width,
            pixel_height: self.targets.height,
            row_stride: self.targets.width * 4,
            reserved: 0,
        })
    }
    pub fn into_cpu(
        mut self,
        handle: u64,
        owner: ThreadId,
        max_wait: u32,
    ) -> Result<CpuFrame, Status> {
        let image = self.image(handle)?;
        let mut data = self.slot.data.lock().map_err(|_| INTERNAL_ERROR)?;
        let pixels = std::mem::take(&mut data.pixels);
        let charge = data.charge.take().ok_or(INTERNAL_ERROR)?;
        Ok(CpuFrame {
            owner,
            max_wait,
            image,
            _pixels: pixels,
            _charge: charge,
        })
    }
}
pub struct CpuFrame {
    pub owner: ThreadId,
    pub max_wait: u32,
    pub image: ImageLease,
    pub _pixels: Vec<u8>,
    pub _charge: Charge,
}
impl CpuFrame {
    pub fn owner(&self) -> Result<(), Status> {
        if self.owner == std::thread::current().id() {
            Ok(())
        } else {
            Err(WRONG_THREAD)
        }
    }
}
