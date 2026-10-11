//! Thread-affine native framebuffer windows for the managed Skia host.
use minifb::{MouseButton, MouseMode, Window, WindowOptions};
use std::cell::RefCell;
use std::collections::{HashMap, VecDeque};
use std::sync::atomic::{AtomicU64, Ordering};

thread_local! {
    static WINDOWS: RefCell<HashMap<u64, HostedWindow>> = RefCell::new(HashMap::new());
}
static NEXT_HANDLE: AtomicU64 = AtomicU64::new(1);

struct HostedWindow {
    window: Window,
    events: VecDeque<PointerEvent>,
    #[cfg(not(target_os = "windows"))]
    pointer: PointerSnapshot,
}

#[cfg(not(target_os = "windows"))]
struct PointerSnapshot {
    position: (f32, f32),
    buttons: [bool; 3],
}

// minifb exposes sampled pointer state, not pointer callbacks. Capture after
// every event pump, including presentation, so those transitions survive until poll.
#[cfg(not(target_os = "windows"))]
fn capture_pointer_events(host: &mut HostedWindow) {
    let position = host.window.get_mouse_pos(MouseMode::Pass).unwrap_or((-1.0, -1.0));
    if position != host.pointer.position {
        host.events.push_back(PointerEvent { kind: 3, x: position.0, y: position.1, button: 0 });
    }
    for (index, button) in [MouseButton::Left, MouseButton::Right, MouseButton::Middle].into_iter().enumerate() {
        let down = host.window.get_mouse_down(button);
        if down != host.pointer.buttons[index] {
            host.events.push_back(PointerEvent { kind: if down { 4 } else { 5 },
                x: position.0, y: position.1, button: index as u32 + 1 });
            host.pointer.buttons[index] = down;
        }
    }
    host.pointer.position = position;
}

#[cfg(target_os = "macos")]
unsafe extern "C" {
    fn pthread_main_np() -> std::ffi::c_int;
}

/// Cocoa windows must be created and pumped on the process main thread.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_is_main_thread() -> i32 {
    #[cfg(target_os = "macos")]
    { unsafe { pthread_main_np() } }
    #[cfg(not(target_os = "macos"))]
    { 1 }
}

#[repr(C)]
pub struct PointerEvent {
    pub kind: i32,
    pub x: f32,
    pub y: f32,
    pub button: u32,
}

#[cfg(target_os = "windows")]
fn pump_pointer_events(window: &Window, events: &mut VecDeque<PointerEvent>) {
    use winapi::um::winuser::*;
    use winapi::shared::windef::HWND;
    let handle = window.get_window_handle() as HWND;
    let mut message: MSG = unsafe { std::mem::zeroed() };
    while unsafe { PeekMessageW(&mut message, handle, WM_MOUSEFIRST, WM_MOUSELAST, PM_REMOVE) } != 0 {
        let event = match message.message {
            WM_MOUSEMOVE => Some((3, 0)),
            WM_LBUTTONDOWN => Some((4, 1)),
            WM_LBUTTONUP => Some((5, 1)),
            WM_RBUTTONDOWN => Some((4, 2)),
            WM_RBUTTONUP => Some((5, 2)),
            _ => None,
        };
        if let Some((kind, button)) = event {
            events.push_back(PointerEvent { kind, button,
                x: (message.lParam as u16 as i16) as f32,
                y: ((message.lParam >> 16) as u16 as i16) as f32 });
        }
        unsafe { TranslateMessage(&message); DispatchMessageW(&message); }
    }
}

#[cfg(not(target_os = "windows"))]
fn pump_pointer_events(_window: &Window, _events: &mut VecDeque<PointerEvent>) {}

#[repr(C)]
pub struct WindowState {
    pub width: u32,
    pub height: u32,
    pub mouse_x: f32,
    pub mouse_y: f32,
    pub left_button: u32,
    pub open: u32,
}

/// Title is borrowed UTF-8; a nonzero length requires a valid pointer.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_create(title: *const u8, length: u32, width: u32, height: u32) -> u64 {
    if rpf_window_is_main_thread() == 0 { return 0; }
    if (title.is_null() && length != 0) || length > 4096 || width == 0 || height == 0 || width > 8192 || height > 8192
        || u64::from(width) * u64::from(height) > 16_777_216 {
        return 0;
    }
    let bytes = if length == 0 { &[] } else { unsafe { std::slice::from_raw_parts(title, length as usize) } };
    let Ok(text) = std::str::from_utf8(bytes) else { return 0; };
    let Ok(mut window) = Window::new(text, width as usize, height as usize,
        WindowOptions { resize: true, ..WindowOptions::default() }) else { return 0; };
    window.set_target_fps(0);
    let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
    WINDOWS.with(|windows| windows.borrow_mut().insert(id, HostedWindow { window, events: VecDeque::new(),
        #[cfg(not(target_os = "windows"))]
        pointer: PointerSnapshot { position: (-1.0, -1.0), buttons: [false; 3] },
    }));
    id
}

/// Polls on the creating thread. The state pointer must address a writable WindowState.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_poll(id: u64, state: *mut WindowState) -> i32 {
    if state.is_null() { return -1; }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else { return -1; };
        pump_pointer_events(&host.window, &mut host.events);
        host.window.update();
        #[cfg(not(target_os = "windows"))]
        capture_pointer_events(host);
        let window = &host.window;
        let (width, height) = window.get_size();
        let (mouse_x, mouse_y) = window.get_mouse_pos(MouseMode::Pass).unwrap_or((-1.0, -1.0));
        unsafe { *state = WindowState { width: width as u32, height: height as u32,
            mouse_x, mouse_y, left_button: u32::from(window.get_mouse_down(MouseButton::Left)),
            open: u32::from(window.is_open()) }; }
        0
    })
}

/// Pixels are borrowed opaque 0x00RRGGBB values and must match the stated dimensions.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_present(id: u64, pixels: *const u32, count: u64, width: u32, height: u32) -> i32 {
    if pixels.is_null() || width == 0 || height == 0 || width > 8192 || height > 8192
        || count != u64::from(width) * u64::from(height) { return -1; }
    let pixels = unsafe { std::slice::from_raw_parts(pixels, count as usize) };
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else { return -1; };
        pump_pointer_events(&host.window, &mut host.events);
        let result = host.window.update_with_buffer(pixels, width as usize, height as usize);
        #[cfg(not(target_os = "windows"))]
        capture_pointer_events(host);
        match result {
            Ok(()) => 0, Err(_) => -2,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_close(id: u64) -> i32 {
    WINDOWS.with(|windows| if windows.borrow_mut().remove(&id).is_some() { 0 } else { -1 })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_topmost(id: u64, topmost: u32) -> i32 {
    WINDOWS.with(|windows| {
        let windows = windows.borrow();
        let Some(host) = windows.get(&id) else { return -1; };
        host.window.topmost(topmost != 0);
        0
    })
}

/// Returns 1 with one ordered event, 0 when empty, or -1 for a foreign handle.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_next_pointer(id: u64, event: *mut PointerEvent) -> i32 {
    if event.is_null() { return -1; }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else { return -1; };
        match host.events.pop_front() {
            Some(next) => { unsafe { *event = next; } 1 },
            None => 0,
        }
    })
}
