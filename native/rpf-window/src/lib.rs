//! Thread-affine native framebuffer windows for the managed Skia host.
// Keyboard ABI v1: six u32 fields, 24 bytes; key identities are explicit, never minifb ordinals.
#[repr(C)]
#[derive(Clone, Copy)]
pub struct InputEvent {
    pub version: u32,
    pub kind: u32,
    pub key: u32,
    pub scalar: u32,
    pub modifiers: u32,
    pub repeat: u32,
}

struct KeyboardInput {
    events: std::rc::Rc<RefCell<EventQueue>>,
    held: std::rc::Rc<RefCell<std::collections::HashSet<Key>>>,
    #[cfg(target_os = "windows")]
    pending_high_surrogate: Option<u32>,
}

impl KeyboardInput {
    fn modifiers(&self) -> u32 {
        let mut value = 0;
        let held = self.held.borrow();
        for (left, right, flag) in [
            (Key::LeftAlt, Key::RightAlt, 1),
            (Key::LeftCtrl, Key::RightCtrl, 2),
            (Key::LeftShift, Key::RightShift, 4),
            (Key::LeftSuper, Key::RightSuper, 8),
        ] {
            if held.contains(&left) || held.contains(&right) {
                value |= flag;
            }
        }
        value
    }
}

impl InputCallback for KeyboardInput {
    fn add_char(&mut self, scalar: u32) {
        // Win32 WM_CHAR delivers UTF-16 units. The other backends deliver scalars.
        #[cfg(target_os = "windows")]
        let scalar = {
            if (0xD800..=0xDBFF).contains(&scalar) {
                self.pending_high_surrogate = Some(scalar);
                return;
            }
            let high = self.pending_high_surrogate.take();
            if (0xDC00..=0xDFFF).contains(&scalar) {
                let Some(high) = high else {
                    return;
                };
                0x10000 + ((high - 0xD800) << 10) + (scalar - 0xDC00)
            } else {
                scalar
            }
        };
        if char::from_u32(scalar).is_none() {
            return;
        }
        self.events.borrow_mut().push(
            InputEvent {
                version: 1,
                kind: 3,
                key: 0,
                scalar,
                modifiers: self.modifiers(),
                repeat: 0,
            }
            .into(),
        );
    }

    fn set_key_state(&mut self, key: Key, state: bool) {
        let code = key_code(key);
        if code == 0 {
            return;
        }
        let repeat = {
            let mut held = self.held.borrow_mut();
            if state {
                !held.insert(key)
            } else {
                held.remove(&key);
                false
            }
        };
        self.events.borrow_mut().push(
            InputEvent {
                version: 1,
                kind: if state { 1 } else { 2 },
                key: code,
                scalar: 0,
                modifiers: self.modifiers(),
                repeat: u32::from(repeat),
            }
            .into(),
        );
    }
}

fn key_code(key: Key) -> u32 {
    match key {
        Key::Backspace => 1,
        Key::Tab => 2,
        Key::Enter => 3,
        Key::Escape => 4,
        Key::Space => 5,
        Key::Delete => 6,
        Key::Left => 7,
        Key::Right => 8,
        Key::Up => 9,
        Key::Down => 10,
        Key::Home => 11,
        Key::End => 12,
        Key::A => 13,
        Key::B => 14,
        Key::C => 15,
        Key::D => 16,
        Key::E => 17,
        Key::F => 18,
        Key::G => 19,
        Key::H => 20,
        Key::I => 21,
        Key::J => 22,
        Key::K => 23,
        Key::L => 24,
        Key::M => 25,
        Key::N => 26,
        Key::O => 27,
        Key::P => 28,
        Key::Q => 29,
        Key::R => 30,
        Key::S => 31,
        Key::T => 32,
        Key::U => 33,
        Key::V => 34,
        Key::W => 35,
        Key::X => 36,
        Key::Y => 37,
        Key::Z => 38,
        Key::Key0 => 39,
        Key::Key1 => 40,
        Key::Key2 => 41,
        Key::Key3 => 42,
        Key::Key4 => 43,
        Key::Key5 => 44,
        Key::Key6 => 45,
        Key::Key7 => 46,
        Key::Key8 => 47,
        Key::Key9 => 48,
        Key::LeftShift => 49,
        Key::RightShift => 50,
        Key::LeftCtrl => 51,
        Key::RightCtrl => 52,
        Key::LeftAlt => 53,
        Key::RightAlt => 54,
        Key::LeftSuper => 55,
        Key::RightSuper => 56,
        _ => 0,
    }
}

/// Returns 1 for a keyboard packet, 0 when empty; -1 rejects handles/pointers,
/// -2 rejects incompatible ABI versions or sizes before writing the destination.
///
/// # Safety
/// A non-null `event` must point to aligned writable storage for one `InputEvent`
/// for the duration of this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_next_input(
    id: u64,
    version: u32,
    size: u32,
    event: *mut InputEvent,
) -> i32 {
    if version != 1 || size != std::mem::size_of::<InputEvent>() as u32 {
        return -2;
    }
    if event.is_null() {
        return -1;
    }
    if let Some(result) = popup::next_event(id, 1) {
        return match result {
            Ok(Some(next)) => {
                unsafe {
                    event.write(InputEvent {
                        version: 1,
                        kind: next.kind,
                        key: next.key,
                        scalar: next.scalar,
                        modifiers: next.modifiers,
                        repeat: next.repeat,
                    });
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        };
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        match host.input.borrow_mut().next(1) {
            Ok(Some(next)) => {
                unsafe {
                    *event = InputEvent {
                        version: 1,
                        kind: next.kind,
                        key: next.key,
                        scalar: next.scalar,
                        modifiers: next.modifiers,
                        repeat: next.repeat,
                    };
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        }
    })
}

/// Reports OS activation independently of logical keyboard focus.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_is_active(id: u64) -> i32 {
    if let Some(active) = popup::active(id) {
        return i32::from(active);
    }
    WINDOWS.with(|windows| {
        let windows = windows.borrow();
        let Some(host) = windows.get(&id) else {
            return -1;
        };
        i32::from(host.window.is_active())
    })
}
use minifb::{InputCallback, Key, MouseButton, MouseMode, Window, WindowOptions};
use std::cell::RefCell;
use std::collections::HashMap;
mod events;
mod popup;
use events::{EventQueue, WindowEvent};
use std::sync::atomic::{AtomicU64, Ordering};

thread_local! {
    static WINDOWS: RefCell<HashMap<u64, HostedWindow>> = RefCell::new(HashMap::new());
}
static NEXT_HANDLE: AtomicU64 = AtomicU64::new(1);

struct HostedWindow {
    window: Window,
    pointer_inside: bool,
    #[cfg(not(target_os = "windows"))]
    wheel_residual: (f64, f64),
    input: std::rc::Rc<RefCell<EventQueue>>,
    held: std::rc::Rc<RefCell<std::collections::HashSet<Key>>>,
    #[cfg(not(target_os = "windows"))]
    pointer: PointerSnapshot,
    // Fields drop in declaration order: icons must outlive the native window.
    #[cfg(target_os = "windows")]
    _icons: WindowIcons,
}

#[cfg(target_os = "windows")]
struct WindowIcons {
    large: winapi::shared::windef::HICON,
    small: winapi::shared::windef::HICON,
}

#[cfg(target_os = "windows")]
impl Drop for WindowIcons {
    fn drop(&mut self) {
        for icon in [self.large, self.small] {
            if !icon.is_null() {
                unsafe { winapi::um::winuser::DestroyIcon(icon) };
            }
        }
    }
}

#[cfg(target_os = "windows")]
fn set_window_icons(window: &Window, executable: Option<&std::path::Path>) -> WindowIcons {
    use std::os::windows::ffi::OsStrExt;
    use winapi::um::winuser::{ICON_BIG, ICON_SMALL, SendMessageW, WM_SETICON};
    let mut icons = WindowIcons {
        large: std::ptr::null_mut(),
        small: std::ptr::null_mut(),
    };
    let executable = executable
        .map(std::path::Path::to_path_buf)
        .or_else(|| std::env::current_exe().ok());
    let Some(executable) = executable else {
        return icons;
    };
    let path: Vec<u16> = executable.as_os_str().encode_wide().chain([0]).collect();
    // Use the apphost's icon, including ApplicationIcon supplied by the app.
    unsafe {
        winapi::um::shellapi::ExtractIconExW(
            path.as_ptr(),
            0,
            &mut icons.large,
            &mut icons.small,
            1,
        );
        let handle = window.get_window_handle() as winapi::shared::windef::HWND;
        if !icons.large.is_null() {
            SendMessageW(handle, WM_SETICON, ICON_BIG as usize, icons.large as isize);
        }
        if !icons.small.is_null() {
            SendMessageW(
                handle,
                WM_SETICON,
                ICON_SMALL as usize,
                icons.small as isize,
            );
        }
    }
    icons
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
    let position = popup::pointer_position(&host.window)
        .or_else(|| host.window.get_mouse_pos(MouseMode::Pass))
        .unwrap_or((-1.0, -1.0));
    if let Some(inside) = popup::pointer_inside(&host.window) {
        if host.pointer_inside && !inside {
            host.input.borrow_mut().push(
                PointerEvent {
                    kind: 6,
                    x: -1.0,
                    y: -1.0,
                    button: 0,
                }
                .into(),
            );
        }
        host.pointer_inside = inside;
    }
    if position != host.pointer.position {
        host.input.borrow_mut().push(
            PointerEvent {
                kind: 3,
                x: position.0,
                y: position.1,
                button: 0,
            }
            .into(),
        );
    }
    for (index, button) in [MouseButton::Left, MouseButton::Right, MouseButton::Middle]
        .into_iter()
        .enumerate()
    {
        let down = host.window.get_mouse_down(button);
        if down != host.pointer.buttons[index] {
            host.input.borrow_mut().push(
                PointerEvent {
                    kind: if down { 4 } else { 5 },
                    x: position.0,
                    y: position.1,
                    button: index as u32 + 1,
                }
                .into(),
            );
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
    {
        unsafe { pthread_main_np() }
    }
    #[cfg(not(target_os = "macos"))]
    {
        1
    }
}

#[repr(C)]
pub struct PointerEvent {
    pub kind: i32,
    pub x: f32,
    pub y: f32,
    pub button: u32,
}

#[cfg(target_os = "windows")]
fn pump_pointer_events(host: &mut HostedWindow) {
    use winapi::shared::windef::HWND;
    use winapi::um::winuser::*;
    let handle = host.window.get_window_handle() as HWND;
    if let Some(inside) = popup::pointer_inside(&host.window) {
        if host.pointer_inside && !inside {
            host.input.borrow_mut().push(
                PointerEvent {
                    kind: 6,
                    x: -1.0,
                    y: -1.0,
                    button: 0,
                }
                .into(),
            );
        }
        host.pointer_inside = inside;
    }
    let mut message: MSG = unsafe { std::mem::zeroed() };
    // Drain keyboard and pointer messages together to retain their per-window order.
    // minifb otherwise consumes every host's thread queue using scan codes only.
    while unsafe { PeekMessageW(&mut message, handle, WM_KEYFIRST, WM_MOUSELAST, PM_REMOVE) } != 0 {
        if missing_key_scan_code(message.message, message.wParam, message.lParam) {
            let scan_code = unsafe { MapVirtualKeyW(message.wParam as u32, MAPVK_VK_TO_VSC_EX) };
            message.lParam = normalize_key_scan_code(message.lParam, scan_code);
        }
        let event = match message.message {
            WM_MOUSEMOVE => Some((3, 0)),
            WM_LBUTTONDOWN => Some((4, 1)),
            WM_LBUTTONUP => Some((5, 1)),
            WM_RBUTTONDOWN => Some((4, 2)),
            WM_RBUTTONUP => Some((5, 2)),
            _ => None,
        };
        if let Some((kind, button)) = event {
            host.input.borrow_mut().push(
                PointerEvent {
                    kind,
                    button,
                    x: (message.lParam as u16 as i16) as f32,
                    y: ((message.lParam >> 16) as u16 as i16) as f32,
                }
                .into(),
            );
        }
        if matches!(message.message, WM_MOUSEWHEEL | WM_MOUSEHWHEEL) {
            let mut position = winapi::shared::windef::POINT {
                x: (message.lParam as u16 as i16) as i32,
                y: ((message.lParam >> 16) as u16 as i16) as i32,
            };
            if unsafe { ScreenToClient(handle, &mut position) } != 0 {
                let delta = ((message.wParam >> 16) as u16 as i16) as i32;
                let mut modifiers = 0;
                if message.wParam & MK_CONTROL != 0 {
                    modifiers |= 2;
                }
                if message.wParam & MK_SHIFT != 0 {
                    modifiers |= 4;
                }
                if unsafe { GetKeyState(VK_MENU) } < 0 {
                    modifiers |= 1;
                }
                if unsafe { GetKeyState(VK_LWIN) } < 0 || unsafe { GetKeyState(VK_RWIN) } < 0 {
                    modifiers |= 8;
                }
                host.input.borrow_mut().push(
                    WheelEvent {
                        version: 1,
                        x: position.x as f32,
                        y: position.y as f32,
                        horizontal: if message.message == WM_MOUSEHWHEEL {
                            delta
                        } else {
                            0
                        },
                        vertical: if message.message == WM_MOUSEWHEEL {
                            delta
                        } else {
                            0
                        },
                        modifiers,
                    }
                    .into(),
                );
            }
        }
        unsafe {
            TranslateMessage(&message);
            DispatchMessageW(&message);
        }
    }
}

fn missing_key_scan_code(message: u32, virtual_key: usize, lparam: isize) -> bool {
    // VK_PACKET carries Unicode text, not a physical key identity.
    matches!(message, 0x0100 | 0x0101 | 0x0104 | 0x0105)
        && (1..=0xFE).contains(&virtual_key)
        && virtual_key != 0xE7
        && (lparam & 0x00FF_0000) == 0
}

fn normalize_key_scan_code(lparam: isize, mapped_scan_code: u32) -> isize {
    if (lparam & 0x00FF_0000) != 0 || mapped_scan_code & 0xFF == 0 {
        return lparam;
    }
    let scan_bits = ((mapped_scan_code & 0xFF) as isize) << 16;
    // MAPVK_VK_TO_VSC_EX returns the E0/E1 prefix in its high byte. Only E0
    // denotes the extended-key flag in a Win32 key-message lParam.
    let extended_bit = if mapped_scan_code & 0xFF00 == 0xE000 {
        0x0100_0000
    } else {
        0
    };
    lparam | scan_bits | extended_bit
}

/// Normalizes scan-code bits for a physical Win32 keyboard message.
/// Character packets and existing scan codes are preserved unchanged.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_normalize_key_message(
    message: u32,
    virtual_key: u32,
    lparam: i64,
    mapped_scan_code: u32,
) -> i64 {
    if missing_key_scan_code(message, virtual_key as usize, lparam as isize) {
        normalize_key_scan_code(lparam as isize, mapped_scan_code) as i64
    } else {
        lparam
    }
}

#[cfg(not(target_os = "windows"))]
fn pump_pointer_events(_host: &mut HostedWindow) {}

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
///
/// # Safety
/// For a nonzero `length`, `title` must reference at least `length` readable bytes
/// that remain valid for the duration of this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_create(
    title: *const u8,
    length: u32,
    width: u32,
    height: u32,
) -> u64 {
    if rpf_window_is_main_thread() == 0 {
        return 0;
    }
    if (title.is_null() && length != 0)
        || length > 4096
        || width == 0
        || height == 0
        || width > 8192
        || height > 8192
        || u64::from(width) * u64::from(height) > 16_777_216
    {
        return 0;
    }
    let bytes = if length == 0 {
        &[]
    } else {
        unsafe { std::slice::from_raw_parts(title, length as usize) }
    };
    let Ok(text) = std::str::from_utf8(bytes) else {
        return 0;
    };
    let Ok(mut window) = Window::new(
        text,
        width as usize,
        height as usize,
        WindowOptions {
            resize: true,
            ..WindowOptions::default()
        },
    ) else {
        return 0;
    };
    window.set_target_fps(0);
    #[cfg(target_os = "windows")]
    let icons = set_window_icons(&window, None);
    let input = std::rc::Rc::new(RefCell::new(EventQueue::default()));
    let held = std::rc::Rc::new(RefCell::new(std::collections::HashSet::new()));
    window.set_input_callback(Box::new(KeyboardInput {
        events: input.clone(),
        held: held.clone(),
        #[cfg(target_os = "windows")]
        pending_high_surrogate: None,
    }));
    let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
    WINDOWS.with(|windows| {
        windows.borrow_mut().insert(
            id,
            HostedWindow {
                window,
                pointer_inside: false,
                #[cfg(target_os = "windows")]
                _icons: icons,
                input,
                held,
                #[cfg(not(target_os = "windows"))]
                wheel_residual: (0.0, 0.0),
                #[cfg(not(target_os = "windows"))]
                pointer: PointerSnapshot {
                    position: (-1.0, -1.0),
                    buttons: [false; 3],
                },
            },
        )
    });
    id
}

/// Applies application icons when the window is hosted by a separate runner.
///
/// # Safety
/// A non-null `path` must address `length` readable UTF-8 bytes for this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_set_icon_path(id: u64, path: *const u8, length: u32) -> i32 {
    if path.is_null() || length == 0 || length > 32768 {
        return -1;
    }
    let bytes = unsafe { std::slice::from_raw_parts(path, length as usize) };
    let Ok(path) = std::str::from_utf8(bytes) else {
        return -1;
    };
    if path.contains('\0') {
        return -1;
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        #[cfg(target_os = "windows")]
        {
            let icons = set_window_icons(&host.window, Some(std::path::Path::new(path)));
            if icons.large.is_null() && icons.small.is_null() {
                return 0;
            }
            host._icons = icons;
        }
        #[cfg(not(target_os = "windows"))]
        let _ = host;
        0
    })
}

/// Polls on the creating thread. The state pointer must address a writable WindowState.
///
/// # Safety
/// A non-null `state` must point to aligned writable storage for one `WindowState`
/// for the duration of this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_poll(id: u64, state: *mut WindowState) -> i32 {
    if state.is_null() {
        return -1;
    }
    if let Some(value) = popup::poll(id) {
        unsafe {
            state.write(value);
        }
        return 0;
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        // minifb's Win32 pump dispatches messages for every window on this thread.
        // Preserve each window's ordered input and normalize keys before any host pumps.
        for host in windows.values_mut() {
            pump_pointer_events(host);
        }
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        pump_pointer_events(host);
        host.window.update();
        if !host.window.is_active() {
            host.held.borrow_mut().clear();
        }
        #[cfg(not(target_os = "windows"))]
        capture_pointer_events(host);
        #[cfg(not(target_os = "windows"))]
        capture_wheel_events(host);
        let window = &host.window;
        let (width, height) = window.get_size();
        let (mouse_x, mouse_y) = window
            .get_mouse_pos(MouseMode::Pass)
            .unwrap_or((-1.0, -1.0));
        unsafe {
            *state = WindowState {
                width: width as u32,
                height: height as u32,
                mouse_x,
                mouse_y,
                left_button: u32::from(window.get_mouse_down(MouseButton::Left)),
                open: u32::from(window.is_open()),
            };
        }
        0
    })
}

/// Pixels are borrowed opaque 0x00RRGGBB values and must match the stated dimensions.
///
/// # Safety
/// A non-null `pixels` must reference `count` aligned readable `u32` values that
/// remain valid and are not mutated for the duration of this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_present(
    id: u64,
    pixels: *const u32,
    count: u64,
    width: u32,
    height: u32,
) -> i32 {
    if pixels.is_null()
        || width == 0
        || height == 0
        || width > 8192
        || height > 8192
        || count != u64::from(width) * u64::from(height)
    {
        return -1;
    }
    let pixels = unsafe { std::slice::from_raw_parts(pixels, count as usize) };
    if let Some(status) = popup::present(id, pixels, width, height) {
        return status;
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        for host in windows.values_mut() {
            pump_pointer_events(host);
        }
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        pump_pointer_events(host);
        let result = host
            .window
            .update_with_buffer(pixels, width as usize, height as usize);
        if !host.window.is_active() {
            host.held.borrow_mut().clear();
        }
        #[cfg(not(target_os = "windows"))]
        capture_pointer_events(host);
        #[cfg(not(target_os = "windows"))]
        capture_wheel_events(host);
        match result {
            Ok(()) => 0,
            Err(_) => -2,
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_close(id: u64) -> i32 {
    if popup::close(id) {
        return 0;
    }
    WINDOWS.with(|windows| {
        if windows.borrow_mut().remove(&id).is_some() {
            0
        } else {
            -1
        }
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_topmost(id: u64, topmost: u32) -> i32 {
    if let Some(status) = popup::topmost(id, topmost != 0) {
        return status;
    }
    WINDOWS.with(|windows| {
        let windows = windows.borrow();
        let Some(host) = windows.get(&id) else {
            return -1;
        };
        host.window.topmost(topmost != 0);
        0
    })
}

/// Returns 1 with one ordered event, 0 when empty, or -1 for a foreign handle.
///
/// # Safety
/// A non-null `event` must point to aligned writable storage for one `PointerEvent`
/// for the duration of this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_next_pointer(id: u64, event: *mut PointerEvent) -> i32 {
    if event.is_null() {
        return -1;
    }
    if let Some(result) = popup::next_event(id, 2) {
        return match result {
            Ok(Some(next)) => {
                unsafe {
                    event.write(PointerEvent {
                        kind: next.kind as i32,
                        x: next.x,
                        y: next.y,
                        button: next.button,
                    });
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        };
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        match host.input.borrow_mut().next(2) {
            Ok(Some(next)) => {
                unsafe {
                    *event = PointerEvent {
                        kind: next.kind as i32,
                        x: next.x,
                        y: next.y,
                        button: next.button,
                    };
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        }
    })
}

mod clipboard;

/// Returns one captured event in order, zero when empty, -1 for invalid storage
/// or handles, -2 for incompatible ABI, and -3 when pending input overflowed.
///
/// # Safety
/// `event` must address aligned writable storage for one 48-byte WindowEvent.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_next_event(
    id: u64,
    version: u32,
    size: u32,
    event: *mut WindowEvent,
) -> i32 {
    if version != 1 || size as usize != std::mem::size_of::<WindowEvent>() {
        return -2;
    }
    if event.is_null() {
        return -1;
    }
    if let Some(result) = popup::next_event(id, 0) {
        return match result {
            Ok(Some(next)) => {
                unsafe {
                    event.write(next);
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        };
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        match host.input.borrow_mut().next(0) {
            Ok(Some(packet)) => {
                unsafe {
                    event.write(packet);
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        }
    })
}

// Wheel ABI v1 is independent of the existing keyboard and pointer packets.
#[repr(C)]
#[derive(Clone, Copy)]
pub struct WheelEvent {
    pub version: u32,
    pub x: f32,
    pub y: f32,
    pub horizontal: i32,
    pub vertical: i32,
    pub modifiers: u32,
}

// minifb exposes different axis signs on its supported native backends.
#[cfg(any(not(target_os = "windows"), feature = "test-support"))]
#[derive(Clone, Copy)]
enum WheelBackend {
    Cocoa,
    X11,
    Wayland,
}

#[cfg(any(not(target_os = "windows"), feature = "test-support"))]
fn normalize_wheel_delta(backend: WheelBackend, horizontal: f32, vertical: f32) -> (f64, f64) {
    const INPUT_UNIT_DELTA: f64 = 120.0;
    let horizontal = f64::from(horizontal) * INPUT_UNIT_DELTA;
    let vertical = f64::from(vertical) * INPUT_UNIT_DELTA;
    match backend {
        WheelBackend::Cocoa | WheelBackend::X11 => (-horizontal, vertical),
        WheelBackend::Wayland => (horizontal, -vertical),
    }
}

#[cfg(not(target_os = "windows"))]
fn wheel_backend(window: &Window) -> Option<WheelBackend> {
    use minifb::HasWindowHandle;
    use raw_window_handle::RawWindowHandle;
    match window.window_handle().ok()?.as_raw() {
        RawWindowHandle::AppKit(_) => Some(WheelBackend::Cocoa),
        RawWindowHandle::Xlib(_) | RawWindowHandle::Xcb(_) => Some(WheelBackend::X11),
        RawWindowHandle::Wayland(_) => Some(WheelBackend::Wayland),
        _ => None,
    }
}

#[cfg(not(target_os = "windows"))]
fn capture_wheel_events(host: &mut HostedWindow) {
    let Some((horizontal, vertical)) = host.window.get_scroll_wheel() else {
        return;
    };
    if !horizontal.is_finite() || !vertical.is_finite() {
        return;
    }
    let Some(backend) = wheel_backend(&host.window) else {
        return;
    };
    let (horizontal, vertical) = normalize_wheel_delta(backend, horizontal, vertical);
    host.wheel_residual.0 += horizontal;
    host.wheel_residual.1 += vertical;
    let horizontal = host
        .wheel_residual
        .0
        .clamp(i32::MIN as f64, i32::MAX as f64) as i32;
    let vertical = host
        .wheel_residual
        .1
        .clamp(i32::MIN as f64, i32::MAX as f64) as i32;
    host.wheel_residual.0 -= f64::from(horizontal);
    host.wheel_residual.1 -= f64::from(vertical);
    if horizontal == 0 && vertical == 0 {
        return;
    }
    let Some((x, y)) = host.window.get_mouse_pos(MouseMode::Pass) else {
        return;
    };
    let held = host.held.borrow();
    let mut modifiers = 0;
    for (left, right, flag) in [
        (Key::LeftAlt, Key::RightAlt, 1),
        (Key::LeftCtrl, Key::RightCtrl, 2),
        (Key::LeftShift, Key::RightShift, 4),
        (Key::LeftSuper, Key::RightSuper, 8),
    ] {
        if held.contains(&left) || held.contains(&right) {
            modifiers |= flag;
        }
    }
    host.input.borrow_mut().push(
        WheelEvent {
            version: 1,
            x,
            y,
            horizontal,
            vertical,
            modifiers,
        }
        .into(),
    );
}

/// Returns one wheel packet, zero when empty, -1 for invalid handles or pointers,
/// and -2 for an incompatible version or packet size.
///
/// # Safety
/// `event` must reference aligned writable storage for a WheelEvent.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_next_wheel(
    id: u64,
    version: u32,
    size: u32,
    event: *mut WheelEvent,
) -> i32 {
    if event.is_null() {
        return -1;
    }
    if version != 1 || size as usize != std::mem::size_of::<WheelEvent>() {
        return -2;
    }
    if let Some(result) = popup::next_event(id, 3) {
        return match result {
            Ok(Some(next)) => {
                unsafe {
                    event.write(WheelEvent {
                        version: 1,
                        x: next.x,
                        y: next.y,
                        horizontal: next.horizontal,
                        vertical: next.vertical,
                        modifiers: next.modifiers,
                    });
                }
                1
            }
            Ok(None) => 0,
            Err(status) => status,
        };
    }
    WINDOWS.with(|windows| {
        let mut windows = windows.borrow_mut();
        let Some(host) = windows.get_mut(&id) else {
            return -1;
        };
        let packet = match host.input.borrow_mut().next(3) {
            Ok(Some(packet)) => packet,
            Ok(None) => return 0,
            Err(status) => return status,
        };
        unsafe {
            event.write(WheelEvent {
                version: 1,
                x: packet.x,
                y: packet.y,
                horizontal: packet.horizontal,
                vertical: packet.vertical,
                modifiers: packet.modifiers,
            });
        }
        1
    })
}

#[cfg(feature = "test-support")]
mod test_support;
