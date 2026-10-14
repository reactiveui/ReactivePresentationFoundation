// First-party ABI adapters for the TUnit native protocol tests. This module is
// absent from production libraries unless the test-support feature is enabled.
use super::events::{EventQueue, WindowEvent};
use super::WheelEvent;
use super::wheel::{WheelUnit, normalize_wheel_delta};

/// Native X11 capture is unavailable on this platform.
#[cfg(not(target_os = "linux"))]
#[unsafe(no_mangle)]
pub extern "C" fn rpf_test_capture_x11_input(
    _pointer_before_text: u32,
    _output: *mut WindowEvent,
    _capacity: u32,
) -> i32 {
    -4
}

/// Replays captured input through the production queue with one dequeue per
/// category (zero ordered, one keyboard, two pointer, three wheel).
///
/// # Safety
/// Input and category arrays must address count/poll_count readable entries;
/// output must address capacity writable aligned WindowEvents.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_test_replay_events(
    input: *const WindowEvent,
    count: u32,
    poll_categories: *const u32,
    poll_count: u32,
    output: *mut WindowEvent,
    capacity: u32,
) -> i32 {
    if count > 8192
        || poll_count > 8192
        || (count != 0 && input.is_null())
        || (poll_count != 0 && poll_categories.is_null())
        || (capacity != 0 && output.is_null())
    {
        return -1;
    }
    let mut queue = EventQueue::default();
    for index in 0..count {
        let packet = unsafe { input.add(index as usize).read() };
        if packet.version != 1
            || !(1..=3).contains(&packet.category)
            || !packet.x.is_finite()
            || !packet.y.is_finite()
            || packet.modifiers & !15 != 0
        {
            return -1;
        }
        queue.push(packet);
    }
    // Validate every category before consuming; never partially write output.
    for index in 0..poll_count {
        if unsafe { poll_categories.add(index as usize).read() } > 3 {
            return -1;
        }
    }
    let mut result = Vec::new();
    for index in 0..poll_count {
        let category = unsafe { poll_categories.add(index as usize).read() };
        match queue.next(category) {
            Ok(Some(packet)) => result.push(packet),
            Ok(None) => {}
            Err(status) => return status,
        }
    }
    if result.len() > capacity as usize {
        return -2;
    }
    for (index, packet) in result.iter().enumerate() {
        unsafe {
            output.add(index).write(*packet);
        }
    }
    result.len() as i32
}

#[repr(C)]
pub struct WheelDelta {
    pub horizontal: i32,
    pub vertical: i32,
}

/// Runs the production unit-aware normalizer without creating a native window.
/// Returns -1 on invalid input without changing either remainder or output.
///
/// # Safety
/// Remainder pointers must reference separate aligned writable f64 values.
/// `output` must reference aligned writable storage for one WheelDelta.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_test_normalize_wheel(
    unit: u32,
    horizontal: f64,
    vertical: f64,
    horizontal_remainder: *mut f64,
    vertical_remainder: *mut f64,
    output: *mut WheelDelta,
) -> i32 {
    if output.is_null() || horizontal_remainder.is_null() || vertical_remainder.is_null() {
        return -1;
    }
    let unit = match unit {
        1 => WheelUnit::Lines,
        2 => WheelUnit::Pixels,
        _ => return -1,
    };
    let remainder = unsafe { (horizontal_remainder.read(), vertical_remainder.read()) };
    let Some(((horizontal, vertical), remainder)) =
        normalize_wheel_delta(unit, horizontal, vertical, remainder)
    else {
        return -1;
    };
    unsafe {
        horizontal_remainder.write(remainder.0);
        vertical_remainder.write(remainder.1);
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
    const MAXIMUM_SAMPLES: u32 = 8192;
    if count > MAXIMUM_SAMPLES
        || (count != 0 && input.is_null())
        || (capacity != 0 && output.is_null())
    {
        return -1;
    }
    let mut queue = EventQueue::default();
    for index in 0..count {
        let packet = unsafe { input.add(index as usize).read() };
        if packet.version != 1
            || !packet.x.is_finite()
            || !packet.y.is_finite()
            || packet.modifiers & !15 != 0
        {
            return -1;
        }
        queue.push(packet.into());
    }
    let mut result = Vec::new();
    loop {
        match queue.next(3) {
            Ok(Some(packet)) => result.push(packet),
            Ok(None) => break,
            Err(status) => return status,
        }
    }
    if result.len() > capacity as usize {
        return -2;
    }
    let length = result.len() as i32;
    for (index, packet) in result.into_iter().enumerate() {
        unsafe {
            output.add(index).write(WheelEvent {
                version: 1,
                x: packet.x,
                y: packet.y,
                horizontal: packet.horizontal,
                vertical: packet.vertical,
                modifiers: packet.modifiers,
            });
        }
    }
    length
}
