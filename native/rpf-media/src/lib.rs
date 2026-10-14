//! Versioned C ABI. No raw decoder/session addresses cross the managed boundary.
#[cfg(not(all(target_pointer_width = "64", target_endian = "little")))]
compile_error!("rpf-media ABI v1 supports only little-endian 64-bit desktop targets");
mod abi;
mod audio;
mod decode;
mod engine;
pub use abi::*;
use engine::{lock, OpenWork, Pixels, Session, Work};
use std::{
    collections::HashMap,
    mem::size_of,
    sync::{
        atomic::{AtomicU64, Ordering},
        Arc, Mutex, OnceLock,
    },
};
struct Lease {
    session: u64,
    _pixels: Arc<Pixels>,
}
static SESSIONS: OnceLock<Mutex<HashMap<u64, Arc<Session>>>> = OnceLock::new();
static LEASES: OnceLock<Mutex<HashMap<u64, Lease>>> = OnceLock::new();
static NEXT_SESSION: AtomicU64 = AtomicU64::new(1);
static NEXT_LEASE: AtomicU64 = AtomicU64::new(1);
fn sessions() -> &'static Mutex<HashMap<u64, Arc<Session>>> {
    SESSIONS.get_or_init(|| Mutex::new(HashMap::new()))
}
fn leases() -> &'static Mutex<HashMap<u64, Lease>> {
    LEASES.get_or_init(|| Mutex::new(HashMap::new()))
}
fn get(handle: u64) -> Result<Arc<Session>, u32> {
    lock(sessions()).get(&handle).cloned().ok_or(STALE)
}
fn owner(handle: u64) -> Result<Arc<Session>, u32> {
    let s = get(handle)?;
    if s.owner() {
        Ok(s)
    } else {
        Err(THREAD)
    }
}
fn protect(f: impl FnOnce() -> u32) -> u32 {
    std::panic::catch_unwind(std::panic::AssertUnwindSafe(f)).unwrap_or(PANIC)
}
fn next(counter: &AtomicU64) -> Result<u64, u32> {
    let mut old = counter.load(Ordering::Acquire);
    loop {
        let updated = old.checked_add(1).ok_or(FAILURE)?;
        match counter.compare_exchange_weak(old, updated, Ordering::AcqRel, Ordering::Acquire) {
            Ok(_) => return Ok(old),
            Err(actual) => old = actual,
        }
    }
}
macro_rules! attempt {
    ($e:expr) => {
        match $e {
            Ok(v) => v,
            Err(s) => return s,
        }
    };
}
#[no_mangle]
/// # Safety
/// `out` points to an aligned writable capability packet initialized with its size/version.
pub unsafe extern "C" fn rpf_media_capabilities(out: *mut Capabilities) -> u32 {
    protect(|| {
        if !abi::valid(out) {
            return INVALID;
        }
        *out = Capabilities {
            byte_size: size_of::<Capabilities>() as u32,
            abi_version: ABI,
            flags: 7,
            avformat_major: ffmpeg_sys_next::avformat_version() >> 16,
            avcodec_major: ffmpeg_sys_next::avcodec_version() >> 16,
            avutil_major: ffmpeg_sys_next::avutil_version() >> 16,
            swscale_major: ffmpeg_sys_next::swscale_version() >> 16,
            swresample_major: ffmpeg_sys_next::swresample_version() >> 16,
            reserved: 0,
        };
        if (*out).avformat_major != ffmpeg_sys_next::LIBAVFORMAT_VERSION_MAJOR as u32
            || (*out).avcodec_major != ffmpeg_sys_next::LIBAVCODEC_VERSION_MAJOR as u32
            || (*out).avutil_major != ffmpeg_sys_next::LIBAVUTIL_VERSION_MAJOR as u32
            || (*out).swscale_major != ffmpeg_sys_next::LIBSWSCALE_VERSION_MAJOR as u32
            || (*out).swresample_major != ffmpeg_sys_next::LIBSWRESAMPLE_VERSION_MAJOR as u32
        {
            return UNSUPPORTED;
        }
        OK
    })
}
#[no_mangle]
/// # Safety
/// `request` is an accessible initialized packet and `out` is an aligned writable u64.
pub unsafe extern "C" fn rpf_media_create(request: *const Create, out: *mut u64) -> u32 {
    protect(|| {
        if !abi::valid(request) || out.is_null() || (out as usize) % 8 != 0 {
            return INVALID;
        }
        let r = *request;
        if r.reserved != 0
            || !(1_048_576..=536_870_912).contains(&r.video_bytes)
            || !(1..=8).contains(&r.video_frames)
            || !(50..=2000).contains(&r.audio_milliseconds)
            || !(1..=4).contains(&r.decode_threads)
        {
            return INVALID;
        }
        let mut capabilities: Capabilities = initialized();
        let status = rpf_media_capabilities(&mut capabilities);
        if status != OK {
            return status;
        }
        let mut registry = lock(sessions());
        if registry.len() >= 64 {
            return BUSY;
        }
        let handle = attempt!(next(&NEXT_SESSION));
        let session = Session::new(r);
        if engine::start(session.clone()).is_err() {
            return FAILURE;
        }
        registry.insert(handle, session);
        *out = handle;
        OK
    })
}
#[no_mangle]
/// # Safety
/// `request` is accessible; its source pointer spans source_length readable bytes for this call.
pub unsafe extern "C" fn rpf_media_open(handle: u64, request: *const Open) -> u32 {
    protect(|| {
        if !abi::valid(request) {
            return INVALID;
        }
        let r = *request;
        if r.reserved != 0
            || r.source_generation == 0
            || r.source.is_null()
            || r.source_length == 0
            || r.source_length > 32768
            || r.scrubbing > 1
            || r.muted > 1
            || !matches!(r.desired_state, PLAYING | PAUSED | STOPPED)
            || !r.rate.is_finite()
            || !(0.0..=16.0).contains(&r.rate)
            || !r.volume.is_finite()
            || !(0.0..=1.0).contains(&r.volume)
            || !r.balance.is_finite()
            || !(-1.0..=1.0).contains(&r.balance)
        {
            return INVALID;
        }
        let bytes = std::slice::from_raw_parts(r.source, r.source_length as usize);
        let source = attempt!(std::str::from_utf8(bytes).map_err(|_| INVALID));
        // URI resolution is managed. This ABI receives an absolute desktop local path.
        if source.as_bytes().contains(&0) || !std::path::Path::new(source).is_absolute() {
            return UNSUPPORTED;
        }
        let session = attempt!(owner(handle));
        let mut queue = lock(&session.queue);
        if r.source_generation <= session.generation.load(Ordering::Acquire) {
            return STALE;
        }
        let epoch = attempt!(next(&session.epoch)).saturating_add(1);
        session
            .generation
            .store(r.source_generation, Ordering::Release);
        // Open replaces queued work from the old source; its lifecycle records are invalidated.
        queue.commands.clear();
        queue.last_serial = 0;
        let mut shared = lock(&session.shared);
        shared.current = None;
        shared.events.clear();
        shared.state = initialized();
        shared.state.source_generation = r.source_generation;
        shared.state.actual_state = OPENING;
        shared.state.desired_state = r.desired_state;
        drop(shared);
        queue.commands.push_back(Work::Open(OpenWork {
            path: source.to_owned(),
            generation: r.source_generation,
            epoch,
            desired: r.desired_state,
            scrub: r.scrubbing != 0,
            rate: r.rate,
            volume: r.volume,
            balance: r.balance,
            muted: r.muted != 0,
        }));
        session.wake.notify_all();
        OK
    })
}
#[no_mangle]
/// # Safety
/// `request` points to an aligned readable command initialized with its size/version.
pub unsafe extern "C" fn rpf_media_command(handle: u64, request: *const Command) -> u32 {
    protect(|| {
        if !abi::valid(request) {
            return INVALID;
        }
        let r = *request;
        if r.reserved != 0
            || r.padding != 0
            || r.serial == 0
            || !(PLAY..=CLOSE).contains(&r.kind)
            || r.flag > 1
        {
            return INVALID;
        }
        if r.kind == SEEK && r.position < 0 {
            return INVALID;
        }
        if r.kind == RATE && (!r.value.is_finite() || !(0.0..=16.0).contains(&r.value)) {
            return INVALID;
        }
        if r.kind == MIX
            && (!r.value.is_finite()
                || !(0.0..=1.0).contains(&r.value)
                || !r.aux.is_finite()
                || !(-1.0..=1.0).contains(&r.aux))
        {
            return INVALID;
        }
        let session = attempt!(owner(handle));
        let mut queue = lock(&session.queue);
        if !session.valid(r.source_generation) || r.serial <= queue.last_serial {
            return STALE;
        }
        let state = lock(&session.shared).state;
        if state.actual_state == FAILED && r.kind != CLOSE {
            return FAILURE;
        }
        if matches!(r.kind, SEEK | RATE) && state.actual_state == OPENING {
            return UNSUPPORTED;
        }
        if matches!(r.kind, SEEK | STOP | RATE)
            && state.actual_state != OPENING
            && state.flags & CAN_SEEK == 0
        {
            return UNSUPPORTED;
        }
        if queue.commands.len() == engine::COMMANDS && r.kind != CLOSE {
            return BUSY;
        }
        let interrupt = r.kind == CLOSE
            || (state.actual_state != OPENING
                && (matches!(r.kind, SEEK | STOP | RATE)
                    || r.kind == PLAY && state.actual_state == ENDED));
        let epoch = if interrupt {
            attempt!(next(&session.epoch)).saturating_add(1)
        } else {
            session.epoch.load(Ordering::Acquire)
        };
        if r.kind == CLOSE {
            queue.commands.clear();
            let mut shared = lock(&session.shared);
            shared.current = None;
            shared.events.clear();
            shared.state = initialized();
            shared.state.source_generation = r.source_generation;
            shared.state.accepted_serial = r.serial;
        }
        queue.last_serial = r.serial;
        queue.commands.push_back(Work::Command(r, epoch));
        session.wake.notify_all();
        OK
    })
}
#[no_mangle]
/// # Safety
/// `out` points to an aligned writable state packet initialized with its size/version.
pub unsafe extern "C" fn rpf_media_state(handle: u64, out: *mut State) -> u32 {
    protect(|| {
        if !abi::valid(out) {
            return INVALID;
        }
        let session = attempt!(owner(handle));
        let queued = lock(&session.queue).commands.len();
        let mut state = lock(&session.shared).state;
        state.pending_commands = queued as u32;
        state.retained_video_bytes = session.bytes.load(Ordering::Acquire);
        *out = state;
        OK
    })
}
#[no_mangle]
/// # Safety
/// `out` points to an aligned writable event packet initialized with its size/version.
pub unsafe extern "C" fn rpf_media_poll_event(handle: u64, out: *mut Event) -> u32 {
    protect(|| {
        if !abi::valid(out) {
            return INVALID;
        }
        let session = attempt!(owner(handle));
        let event = lock(&session.shared).events.pop_front();
        if let Some(event) = event {
            *out = event;
            session.wake.notify_all();
            OK
        } else {
            EMPTY
        }
    })
}
#[no_mangle]
/// # Safety
/// `out` is an aligned writable frame packet; acquired pixels are read only until lease release.
pub unsafe extern "C" fn rpf_media_acquire_frame(handle: u64, out: *mut Frame) -> u32 {
    protect(|| {
        if !abi::valid(out) {
            return INVALID;
        }
        let session = attempt!(owner(handle));
        let pixels = match lock(&session.shared).current.clone() {
            Some(pixels) => pixels,
            None => return EMPTY,
        };
        let mut registry = lock(leases());
        if registry.len() >= 1024 || registry.values().filter(|l| l.session == handle).count() >= 8
        {
            return BUSY;
        }
        let lease = attempt!(next(&NEXT_LEASE));
        *out = Frame {
            byte_size: size_of::<Frame>() as u32,
            abi_version: ABI,
            lease,
            session: handle,
            source_generation: pixels.generation,
            sequence: pixels.sequence,
            pts: pixels.pts,
            duration: pixels.duration,
            width: pixels.width,
            height: pixels.height,
            pixel_format: 1,
            color_flags: 1 | if pixels.late_preview { 2 } else { 0 },
            stride: pixels.width as u64 * 4,
            byte_length: pixels.bytes.len() as u64,
            pixels: pixels.bytes.as_ptr(),
        };
        registry.insert(
            lease,
            Lease {
                session: handle,
                _pixels: pixels,
            },
        );
        OK
    })
}
#[no_mangle]
pub extern "C" fn rpf_media_release_frame(handle: u64, lease: u64) -> u32 {
    protect(|| {
        let mut registry = lock(leases());
        if !registry.get(&lease).is_some_and(|l| l.session == handle) {
            return STALE;
        }
        registry.remove(&lease);
        OK
    })
}
#[no_mangle]
pub extern "C" fn rpf_media_cancel(handle: u64) -> u32 {
    protect(|| {
        let session = attempt!(get(handle));
        attempt!(next(&session.epoch));
        session.wake.notify_all();
        OK
    })
}
#[no_mangle]
pub extern "C" fn rpf_media_release(handle: u64) -> u32 {
    protect(|| {
        let session = attempt!(lock(sessions()).remove(&handle).ok_or(STALE));
        session.released.store(true, Ordering::Release);
        let _ = next(&session.epoch);
        lock(&session.queue).commands.clear();
        let mut shared = lock(&session.shared);
        shared.current = None;
        shared.events.clear();
        session.wake.notify_all();
        OK
    })
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn layout() {
        assert_eq!(size_of::<Capabilities>(), 40);
        assert_eq!(size_of::<Create>(), 32);
        assert_eq!(size_of::<Open>(), 72);
        assert_eq!(size_of::<Command>(), 64);
        assert_eq!(size_of::<State>(), 112);
        assert_eq!(size_of::<Event>(), 560);
        assert_eq!(size_of::<Frame>(), 96);
    }
    #[test]
    fn widened_timestamp() {
        assert_eq!(
            decode::rational_ticks(
                30000,
                ffmpeg_sys_next::AVRational {
                    num: 1001,
                    den: 30000
                }
            ),
            Some(10_010_000_000)
        );
        assert!(decode::rational_ticks(
            i64::MAX,
            ffmpeg_sys_next::AVRational {
                num: i32::MAX,
                den: 1
            }
        )
        .is_none());
    }
    #[test]
    fn malformed_size_rejected() {
        let mut request: Create = initialized();
        request.byte_size = 0;
        let mut handle = 0;
        assert_eq!(unsafe { rpf_media_create(&request, &mut handle) }, INVALID);
    }
    #[test]
    fn repeated_and_foreign_lease_release() {
        let bytes = Arc::new(AtomicU64::new(4));
        let pixels = Arc::new(Pixels {
            bytes: vec![1, 2, 3, 4],
            width: 1,
            height: 1,
            pts: 0,
            duration: 1,
            generation: 1,
            sequence: 1,
            late_preview: false,
            accounting: bytes.clone(),
        });
        let id = next(&NEXT_LEASE).unwrap();
        lock(leases()).insert(
            id,
            Lease {
                session: 123,
                _pixels: pixels,
            },
        );
        assert_eq!(rpf_media_release_frame(124, id), STALE);
        assert_eq!(bytes.load(Ordering::Acquire), 4);
        assert_eq!(rpf_media_release_frame(123, id), OK);
        assert_eq!(bytes.load(Ordering::Acquire), 0);
        assert_eq!(rpf_media_release_frame(123, id), STALE);
    }
}
