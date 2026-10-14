use std::mem::size_of;
pub const ABI: u32 = 1;
pub const OK: u32 = 0;
pub const EMPTY: u32 = 1;
pub const BUSY: u32 = 2;
pub const INVALID: u32 = 3;
pub const STALE: u32 = 4;
pub const THREAD: u32 = 5;
pub const UNSUPPORTED: u32 = 6;
pub const FAILURE: u32 = 7;
pub const PANIC: u32 = 8;
pub const CLOSED: u32 = 0;
pub const OPENING: u32 = 1;
pub const READY: u32 = 2;
pub const PLAYING: u32 = 3;
pub const PAUSED: u32 = 4;
pub const STOPPED: u32 = 5;
pub const ENDED: u32 = 6;
pub const FAILED: u32 = 7;
pub const PLAY: u32 = 1;
pub const PAUSE: u32 = 2;
pub const STOP: u32 = 3;
pub const SEEK: u32 = 4;
pub const RATE: u32 = 5;
pub const MIX: u32 = 6;
pub const SCRUB: u32 = 7;
pub const CLOSE: u32 = 8;
pub const OPENED: u32 = 1;
pub const END: u32 = 2;
pub const ERROR: u32 = 3;
pub const SEEKED: u32 = 4;
pub const CLOSED_EVENT: u32 = 5;
pub const VIDEO: u32 = 1;
pub const AUDIO: u32 = 2;
pub const CAN_SEEK: u32 = 4;
pub const CAN_PAUSE: u32 = 8;
pub const AUDIO_DEVICE: u32 = 16;
pub const ESTIMATED_AUDIO_CLOCK: u32 = 32;
#[repr(C)]
#[derive(Clone, Copy, Default)]
pub struct Capabilities {
    pub byte_size: u32,
    pub abi_version: u32,
    pub flags: u64,
    pub avformat_major: u32,
    pub avcodec_major: u32,
    pub avutil_major: u32,
    pub swscale_major: u32,
    pub swresample_major: u32,
    pub reserved: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Default)]
pub struct Create {
    pub byte_size: u32,
    pub abi_version: u32,
    pub video_bytes: u64,
    pub video_frames: u32,
    pub audio_milliseconds: u32,
    pub decode_threads: u32,
    pub reserved: u32,
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct Open {
    pub byte_size: u32,
    pub abi_version: u32,
    pub source_generation: u64,
    pub source: *const u8,
    pub source_length: u64,
    pub desired_state: u32,
    pub scrubbing: u32,
    pub rate: f64,
    pub volume: f64,
    pub balance: f64,
    pub muted: u32,
    pub reserved: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Default)]
pub struct Command {
    pub byte_size: u32,
    pub abi_version: u32,
    pub source_generation: u64,
    pub serial: u64,
    pub kind: u32,
    pub reserved: u32,
    pub position: i64,
    pub value: f64,
    pub aux: f64,
    pub flag: u32,
    pub padding: u32,
}
#[repr(C)]
#[derive(Clone, Copy, Default)]
pub struct State {
    pub byte_size: u32,
    pub abi_version: u32,
    pub source_generation: u64,
    pub accepted_serial: u64,
    pub actual_state: u32,
    pub desired_state: u32,
    pub flags: u32,
    pub duration_kind: u32,
    pub position: i64,
    pub duration: i64,
    pub width: u32,
    pub height: u32,
    pub display_aspect: f64,
    pub dropped_frames: u64,
    pub audio_underruns: u64,
    pub retained_video_bytes: u64,
    pub queued_audio_frames: u64,
    pub pending_commands: u32,
    pub reserved: u32,
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct Event {
    pub byte_size: u32,
    pub abi_version: u32,
    pub source_generation: u64,
    pub serial: u64,
    pub kind: u32,
    pub status: u32,
    pub position: i64,
    pub message_length: u32,
    pub reserved: u32,
    pub message: [u8; 512],
}
impl Event {
    pub fn new(
        generation: u64,
        serial: u64,
        kind: u32,
        status: u32,
        position: i64,
        message: &str,
    ) -> Self {
        let mut e = Self {
            byte_size: size_of::<Self>() as u32,
            abi_version: ABI,
            source_generation: generation,
            serial,
            kind,
            status,
            position,
            message_length: 0,
            reserved: 0,
            message: [0; 512],
        };
        let mut count = message.len().min(512);
        while !message.is_char_boundary(count) {
            count -= 1;
        }
        e.message[..count].copy_from_slice(&message.as_bytes()[..count]);
        e.message_length = count as u32;
        e
    }
}
#[repr(C)]
#[derive(Clone, Copy)]
pub struct Frame {
    pub byte_size: u32,
    pub abi_version: u32,
    pub lease: u64,
    pub session: u64,
    pub source_generation: u64,
    pub sequence: u64,
    pub pts: i64,
    pub duration: i64,
    pub width: u32,
    pub height: u32,
    pub pixel_format: u32,
    pub color_flags: u32,
    pub stride: u64,
    pub byte_length: u64,
    pub pixels: *const u8,
}
pub(crate) unsafe fn valid<T>(p: *const T) -> bool {
    if p.is_null() || (p as usize) % std::mem::align_of::<T>() != 0 {
        return false;
    }
    let h = p.cast::<u32>();
    *h == size_of::<T>() as u32 && *h.add(1) == ABI
}
pub(crate) fn initialized<T: Default>() -> T {
    let mut value = T::default();
    unsafe {
        let p = (&mut value as *mut T).cast::<u32>();
        *p = size_of::<T>() as u32;
        *p.add(1) = ABI;
    }
    value
}
