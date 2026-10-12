// First-party ABI adapters for the TUnit native protocol tests. This module is
// absent from production libraries unless the test-support feature is enabled.
use super::{WheelBackend, WheelEvent, normalize_wheel_delta, queue_wheel_event};
use std::collections::VecDeque;

#[repr(C)]
pub struct WheelDelta {
    pub horizontal: f64,
    pub vertical: f64,
}

/// Runs the production backend normalizer without creating a native window.
///
/// # Safety
/// `output` must reference aligned writable storage for one WheelDelta.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_test_normalize_wheel(
    backend: u32,
    horizontal: f32,
    vertical: f32,
    output: *mut WheelDelta,
) -> i32 {
    if output.is_null() || !horizontal.is_finite() || !vertical.is_finite() {
        return -1;
    }
    let backend = match backend {
        1 => WheelBackend::X11,
        2 => WheelBackend::Cocoa,
        3 => WheelBackend::Wayland,
        _ => return -1,
    };
    let (horizontal, vertical) = normalize_wheel_delta(backend, horizontal, vertical);
    unsafe {
        output.write(WheelDelta {
            horizontal,
            vertical,
        });
    }
    1
}

/// Replays samples through the production bounded wheel queue.
///
/// # Safety
/// `input` must reference `count` readable WheelEvents. `output` must reference
/// `capacity` writable WheelEvents; both arrays must be aligned.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_test_replay_wheel(
    input: *const WheelEvent,
    count: u32,
    output: *mut WheelEvent,
    capacity: u32,
) -> i32 {
    const MAXIMUM_SAMPLES: u32 = 4096;
    if count > MAXIMUM_SAMPLES
        || (count != 0 && input.is_null())
        || (capacity != 0 && output.is_null())
    {
        return -1;
    }
    let mut queue = VecDeque::new();
    for index in 0..count {
        let packet = unsafe { input.add(index as usize).read() };
        if packet.version != 1
            || !packet.x.is_finite()
            || !packet.y.is_finite()
            || packet.modifiers & !15 != 0
        {
            return -1;
        }
        queue_wheel_event(&mut queue, packet);
    }
    if queue.len() > capacity as usize {
        return -2;
    }
    let length = queue.len() as i32;
    for (index, packet) in queue.into_iter().enumerate() {
        unsafe {
            output.add(index).write(packet);
        }
    }
    length
}
