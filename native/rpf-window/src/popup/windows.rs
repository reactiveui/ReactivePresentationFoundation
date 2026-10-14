//! Dedicated Win32 popup surfaces. Regular minifb windows retain their backend.
use super::{PopupConfiguration, UNSUPPORTED, WindowGeometry, validate};
use crate::{
    NEXT_HANDLE, WINDOWS, WindowState,
    events::{EventQueue, WindowEvent},
};
use std::{cell::RefCell, collections::HashMap, ffi::c_void, ptr, rc::Rc, sync::atomic::Ordering};
use winapi::{
    shared::{
        minwindef::{HINSTANCE, LPARAM, LRESULT, UINT, WPARAM},
        windef::{HDC, HWND, POINT, RECT},
    },
    um::{wingdi::*, winuser::*},
};

#[link(name = "kernel32")]
unsafe extern "system" {
    #[link_name = "GetModuleHandleW"]
    fn module_handle(name: *const u16) -> HINSTANCE;
    #[link_name = "GetProcAddress"]
    fn procedure(module: HINSTANCE, name: *const i8) -> *const c_void;
    #[link_name = "GetLastError"]
    fn last_error() -> u32;
    #[link_name = "SetLastError"]
    fn set_error(error: u32);
    #[link_name = "GetCurrentThreadId"]
    fn current_thread_id() -> u32;
}

thread_local! { static POPUPS: RefCell<HashMap<u64, Popup>> = RefCell::new(HashMap::new()); }

struct State {
    input: EventQueue,
    mouse: (f32, f32),
    left: bool,
    open: bool,
    activate: bool,
    tracking_leave: bool,
    width: u32,
    height: u32,
    frame: Vec<u32>,
    painted: bool,
    high_surrogate: Option<u32>,
    modifiers: [bool; 8],
}

struct Callback {
    state: Rc<RefCell<State>>,
}

struct Popup {
    hwnd: HWND,
    // This allocation remains stable from WM_NCCREATE through WM_NCDESTROY.
    callback: Box<Callback>,
}

impl Drop for Popup {
    fn drop(&mut self) {
        let open = self.callback.state.borrow().open;
        if open && unsafe { IsWindow(self.hwnd) } != 0 {
            unsafe {
                DestroyWindow(self.hwnd);
            }
        }
    }
}

fn wide(value: &str) -> Vec<u16> {
    value.encode_utf16().chain([0]).collect()
}

fn dpi(hwnd: HWND) -> Result<f64, i32> {
    let library = wide("user32.dll");
    let module = unsafe { module_handle(library.as_ptr()) };
    let address = unsafe { procedure(module, c"GetDpiForWindow".as_ptr()) };
    if module.is_null() || address.is_null() {
        return Err(UNSUPPORTED);
    }
    let function: unsafe extern "system" fn(HWND) -> UINT = unsafe { std::mem::transmute(address) };
    let value = unsafe { function(hwnd) };
    if !(48..=1536).contains(&value) {
        return Err(UNSUPPORTED);
    }
    Ok(f64::from(value) / 96.0)
}

fn handles(id: u64) -> Result<HWND, i32> {
    if let Some(result) = POPUPS.with(|popups| {
        popups.borrow().get(&id).map(|popup| {
            if popup.callback.state.borrow().open {
                Ok(popup.hwnd)
            } else {
                Err(-1)
            }
        })
    }) {
        return result;
    }
    WINDOWS.with(|windows| {
        let windows = windows.borrow();
        let host = windows.get(&id).ok_or(-1)?;
        let hwnd = host.window.get_window_handle() as HWND;
        if !host.window.is_open()
            || unsafe { IsWindow(hwnd) } == 0
            || unsafe { GetWindowThreadProcessId(hwnd, ptr::null_mut()) }
                != unsafe { current_thread_id() }
        {
            return Err(-1);
        }
        Ok(hwnd)
    })
}

pub fn geometry(id: u64) -> Result<WindowGeometry, i32> {
    let hwnd = handles(id)?;
    if unsafe { IsWindow(hwnd) } == 0 {
        return Err(-1);
    }
    let scale = dpi(hwnd)?;
    let mut client: RECT = unsafe { std::mem::zeroed() };
    let mut origin = POINT { x: 0, y: 0 };
    let monitor = unsafe { MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST) };
    let mut info: MONITORINFO = unsafe { std::mem::zeroed() };
    info.cbSize = std::mem::size_of::<MONITORINFO>() as u32;
    if monitor.is_null()
        || unsafe { GetClientRect(hwnd, &mut client) } == 0
        || unsafe { ClientToScreen(hwnd, &mut origin) } == 0
        || unsafe { GetMonitorInfoW(monitor, &mut info) } == 0
    {
        return Err(-1);
    }
    Ok(WindowGeometry {
        version: 1,
        reserved: 0,
        client_x: f64::from(origin.x) / scale,
        client_y: f64::from(origin.y) / scale,
        client_width: f64::from(client.right - client.left) / scale,
        client_height: f64::from(client.bottom - client.top) / scale,
        work_x: f64::from(info.rcWork.left) / scale,
        work_y: f64::from(info.rcWork.top) / scale,
        work_width: f64::from(info.rcWork.right - info.rcWork.left) / scale,
        work_height: f64::from(info.rcWork.bottom - info.rcWork.top) / scale,
        scale,
    })
}

fn register_class() -> Result<(HINSTANCE, Vec<u16>), i32> {
    let instance = unsafe { module_handle(ptr::null()) };
    if instance.is_null() {
        return Err(-1);
    }
    let name = wide("RPF.Native.Popup.V1");
    let class = WNDCLASSW {
        style: CS_HREDRAW | CS_VREDRAW,
        lpfnWndProc: Some(window_proc),
        cbClsExtra: 0,
        cbWndExtra: 0,
        hInstance: instance,
        hIcon: ptr::null_mut(),
        hCursor: unsafe { LoadCursorW(ptr::null_mut(), IDC_ARROW) },
        hbrBackground: ptr::null_mut(),
        lpszMenuName: ptr::null(),
        lpszClassName: name.as_ptr(),
    };
    if unsafe { RegisterClassW(&class) } == 0 && unsafe { last_error() } != 1410 {
        return Err(-1);
    }
    Ok((instance, name))
}

pub fn create(owner: u64, title: &str, configuration: PopupConfiguration) -> Result<u64, i32> {
    let owner_hwnd = handles(owner)?;
    let scale = dpi(owner_hwnd)?;
    let (x, y, width, height) = validate(configuration, scale)?;
    let (instance, class) = register_class()?;
    let mut callback = Box::new(Callback {
        state: Rc::new(RefCell::new(State {
            input: EventQueue::default(),
            mouse: (-1.0, -1.0),
            left: false,
            open: true,
            activate: configuration.activate == 1,
            tracking_leave: false,
            width,
            height,
            frame: Vec::new(),
            painted: false,
            high_surrogate: None,
            modifiers: [false; 8],
        })),
    });
    let title = wide(title);
    let extended = WS_EX_TOOLWINDOW
        | if configuration.activate == 0 {
            WS_EX_NOACTIVATE
        } else {
            0
        };
    // Create without WS_VISIBLE. Initial bounds, owner and activation policy are
    // fixed before the first map; there is no transient centered active window.
    let hwnd = unsafe {
        CreateWindowExW(
            extended,
            class.as_ptr(),
            title.as_ptr(),
            WS_POPUP,
            x,
            y,
            width as i32,
            height as i32,
            owner_hwnd,
            ptr::null_mut(),
            instance,
            (&mut *callback as *mut Callback).cast(),
        )
    };
    if hwnd.is_null() {
        return Err(-1);
    }
    let popup = Popup { hwnd, callback };
    if dpi(hwnd).is_err() {
        return Err(UNSUPPORTED);
    }
    let flags = SWP_SHOWWINDOW
        | if configuration.activate == 0 {
            SWP_NOACTIVATE
        } else {
            0
        };
    if unsafe { SetWindowPos(hwnd, HWND_TOPMOST, x, y, width as i32, height as i32, flags) } == 0 {
        return Err(-1);
    }
    if configuration.activate == 1
        && unsafe { SetFocus(hwnd) }.is_null()
        && unsafe { GetFocus() } != hwnd
    {
        return Err(-1);
    }
    let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
    POPUPS.with(|popups| popups.borrow_mut().insert(id, popup));
    Ok(id)
}

pub fn configure(id: u64, configuration: PopupConfiguration) -> i32 {
    POPUPS.with(|popups| {
        let popups = popups.borrow();
        let Some(popup) = popups.get(&id) else {
            return -1;
        };
        if !popup.callback.state.borrow().open {
            return -1;
        }
        let scale = match dpi(popup.hwnd) {
            Ok(scale) => scale,
            Err(status) => return status,
        };
        let (x, y, width, height) = match validate(configuration, scale) {
            Ok(bounds) => bounds,
            Err(status) => return status,
        };
        let mut style = unsafe { GetWindowLongPtrW(popup.hwnd, GWL_EXSTYLE) } as u32;
        if configuration.activate == 1 {
            style &= !WS_EX_NOACTIVATE;
        } else {
            style |= WS_EX_NOACTIVATE;
        }
        unsafe {
            set_error(0);
        }
        if unsafe { SetWindowLongPtrW(popup.hwnd, GWL_EXSTYLE, style as isize) } == 0
            && unsafe { last_error() } != 0
        {
            return -1;
        }
        popup.callback.state.borrow_mut().activate = configuration.activate == 1;
        let flags = SWP_SHOWWINDOW
            | SWP_FRAMECHANGED
            | if configuration.activate == 0 {
                SWP_NOACTIVATE
            } else {
                0
            };
        if unsafe {
            SetWindowPos(
                popup.hwnd,
                HWND_TOPMOST,
                x,
                y,
                width as i32,
                height as i32,
                flags,
            )
        } == 0
        {
            return -1;
        }
        if configuration.activate == 1
            && unsafe { SetFocus(popup.hwnd) }.is_null()
            && unsafe { GetFocus() } != popup.hwnd
        {
            return -1;
        }
        0
    })
}

pub fn active(id: u64) -> Option<bool> {
    POPUPS.with(|popups| {
        popups.borrow().get(&id).map(|popup| {
            popup.callback.state.borrow().open && unsafe { GetForegroundWindow() } == popup.hwnd
        })
    })
}
pub fn close(id: u64) -> bool {
    // Remove first, then destroy without a live map borrow; callbacks use only Rc state.
    let popup = POPUPS.with(|popups| popups.borrow_mut().remove(&id));
    popup.is_some()
}
pub fn topmost(id: u64, topmost: bool) -> Option<i32> {
    POPUPS.with(|popups| {
        popups.borrow().get(&id).map(|popup| {
            if !popup.callback.state.borrow().open {
                return -1;
            }
            if unsafe {
                SetWindowPos(
                    popup.hwnd,
                    if topmost {
                        HWND_TOPMOST
                    } else {
                        HWND_NOTOPMOST
                    },
                    0,
                    0,
                    0,
                    0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE,
                )
            } == 0
            {
                -1
            } else {
                0
            }
        })
    })
}

fn pump(hwnd: HWND) {
    let mut message: MSG = unsafe { std::mem::zeroed() };
    while unsafe { PeekMessageW(&mut message, hwnd, 0, 0, PM_REMOVE) } != 0 {
        unsafe {
            TranslateMessage(&message);
            DispatchMessageW(&message);
        }
    }
}

pub fn poll(id: u64) -> Option<WindowState> {
    POPUPS.with(|popups| {
        popups.borrow().get(&id).map(|popup| {
            pump(popup.hwnd);
            let state = popup.callback.state.borrow();
            WindowState {
                width: state.width,
                height: state.height,
                mouse_x: state.mouse.0,
                mouse_y: state.mouse.1,
                left_button: u32::from(state.left),
                open: u32::from(state.open),
            }
        })
    })
}
pub fn next_event(id: u64, category: u32) -> Option<Result<Option<WindowEvent>, i32>> {
    POPUPS.with(|popups| {
        popups
            .borrow()
            .get(&id)
            .map(|popup| popup.callback.state.borrow_mut().input.next(category))
    })
}

pub fn present(id: u64, pixels: &[u32], width: u32, height: u32) -> Option<i32> {
    POPUPS.with(|popups| {
        popups.borrow().get(&id).map(|popup| {
            {
                let mut state = popup.callback.state.borrow_mut();
                if !state.open || width != state.width || height != state.height {
                    return -1;
                }
                state.frame.clear();
                state.frame.extend_from_slice(pixels);
                state.painted = false;
            }
            if unsafe { InvalidateRect(popup.hwnd, ptr::null(), 0) } == 0 {
                return -1;
            }
            unsafe {
                UpdateWindow(popup.hwnd);
            }
            if popup.callback.state.borrow().painted {
                0
            } else {
                -1
            }
        })
    })
}

fn paint(dc: HDC, state: &State) -> bool {
    if state.frame.len() != state.width as usize * state.height as usize || dc.is_null() {
        return false;
    }
    let mut info: BITMAPINFO = unsafe { std::mem::zeroed() };
    info.bmiHeader.biSize = std::mem::size_of::<BITMAPINFOHEADER>() as u32;
    info.bmiHeader.biWidth = state.width as i32;
    info.bmiHeader.biHeight = -(state.height as i32);
    info.bmiHeader.biPlanes = 1;
    info.bmiHeader.biBitCount = 32;
    info.bmiHeader.biCompression = BI_RGB;
    let result = unsafe {
        StretchDIBits(
            dc,
            0,
            0,
            state.width as i32,
            state.height as i32,
            0,
            0,
            state.width as i32,
            state.height as i32,
            state.frame.as_ptr().cast(),
            &info,
            DIB_RGB_COLORS,
            SRCCOPY,
        )
    };
    result != 0 && result != -1
}

fn physical_key(virtual_key: u32, flags: LPARAM) -> u32 {
    match virtual_key {
        0x08 => 1,
        0x09 => 2,
        0x0d => 3,
        0x1b => 4,
        0x20 => 5,
        0x2e => 6,
        0x25 => 7,
        0x27 => 8,
        0x26 => 9,
        0x28 => 10,
        0x24 => 11,
        0x23 => 12,
        0x41..=0x5a => virtual_key - 0x41 + 13,
        0x30..=0x39 => virtual_key - 0x30 + 39,
        0x10 => {
            if unsafe { MapVirtualKeyW(((flags >> 16) & 0xff) as u32, MAPVK_VSC_TO_VK_EX) }
                == VK_RSHIFT as u32
            {
                50
            } else {
                49
            }
        }
        0x11 => {
            if flags & 0x0100_0000 != 0 {
                52
            } else {
                51
            }
        }
        0x12 => {
            if flags & 0x0100_0000 != 0 {
                54
            } else {
                53
            }
        }
        0xa0 => 49,
        0xa1 => 50,
        0xa2 => 51,
        0xa3 => 52,
        0xa4 => 53,
        0xa5 => 54,
        0x5b => 55,
        0x5c => 56,
        _ => 0,
    }
}

fn keyboard_modifiers(state: &State) -> u32 {
    let mut value = 0;
    for (virtual_key, start, flag) in [(VK_SHIFT, 0, 4), (VK_CONTROL, 2, 2), (VK_MENU, 4, 1)] {
        if unsafe { GetKeyState(virtual_key) } < 0
            || state.modifiers[start]
            || state.modifiers[start + 1]
        {
            value |= flag;
        }
    }
    if unsafe { GetKeyState(VK_LWIN) } < 0
        || unsafe { GetKeyState(VK_RWIN) } < 0
        || state.modifiers[6]
        || state.modifiers[7]
    {
        value |= 8;
    }
    value
}

fn queue_scalar(state: &mut State, scalar: u32) {
    if char::from_u32(scalar).is_some_and(|scalar| !scalar.is_control()) {
        state.input.push(
            crate::InputEvent {
                version: 1,
                kind: 3,
                key: 0,
                scalar,
                modifiers: keyboard_modifiers(state),
                repeat: 0,
            }
            .into(),
        );
    }
}

unsafe extern "system" fn window_proc(
    hwnd: HWND,
    message: UINT,
    wparam: WPARAM,
    lparam: LPARAM,
) -> LRESULT {
    if message == WM_NCCREATE {
        if lparam == 0 {
            return 0;
        }
        let creation = unsafe { &*(lparam as *const CREATESTRUCTW) };
        if creation.lpCreateParams.is_null() {
            return 0;
        }
        unsafe {
            set_error(0);
        }
        if unsafe { SetWindowLongPtrW(hwnd, GWLP_USERDATA, creation.lpCreateParams as isize) } == 0
            && unsafe { last_error() } != 0
        {
            return 0;
        }
        return 1;
    }
    let callback = unsafe { GetWindowLongPtrW(hwnd, GWLP_USERDATA) } as *const Callback;
    if callback.is_null() {
        return unsafe { DefWindowProcW(hwnd, message, wparam, lparam) };
    }
    let state = unsafe { &*callback }.state.clone();
    match message {
        WM_NCDESTROY => {
            state.borrow_mut().open = false;
            unsafe {
                SetWindowLongPtrW(hwnd, GWLP_USERDATA, 0);
            }
        }
        WM_CLOSE => {
            unsafe {
                DestroyWindow(hwnd);
            }
            return 0;
        }
        WM_MOUSEACTIVATE => {
            return if state.borrow().activate {
                MA_ACTIVATE as isize
            } else {
                MA_NOACTIVATE as isize
            };
        }
        WM_ERASEBKGND => {
            return 1;
        }
        WM_PAINT => {
            let mut request: PAINTSTRUCT = unsafe { std::mem::zeroed() };
            let dc = unsafe { BeginPaint(hwnd, &mut request) };
            let painted = paint(dc, &state.borrow());
            state.borrow_mut().painted = painted;
            unsafe {
                EndPaint(hwnd, &request);
            }
            return 0;
        }
        WM_SIZE => {
            let mut client: RECT = unsafe { std::mem::zeroed() };
            if unsafe { GetClientRect(hwnd, &mut client) } != 0 {
                let mut state = state.borrow_mut();
                state.width = (client.right - client.left).max(1) as u32;
                state.height = (client.bottom - client.top).max(1) as u32;
            }
        }
        WM_DPICHANGED => {
            if lparam == 0 {
                return 0;
            }
            let bounds = unsafe { &*(lparam as *const RECT) };
            let flags = if state.borrow().activate {
                0
            } else {
                SWP_NOACTIVATE
            };
            unsafe {
                SetWindowPos(
                    hwnd,
                    ptr::null_mut(),
                    bounds.left,
                    bounds.top,
                    bounds.right - bounds.left,
                    bounds.bottom - bounds.top,
                    flags | SWP_NOZORDER,
                );
            }
            return 0;
        }
        WM_MOUSEMOVE => {
            let track = {
                let mut state = state.borrow_mut();
                state.mouse = (
                    (lparam as u16 as i16) as f32,
                    ((lparam >> 16) as u16 as i16) as f32,
                );
                let position = state.mouse;
                state.input.push(
                    crate::PointerEvent {
                        kind: 3,
                        x: position.0,
                        y: position.1,
                        button: 0,
                    }
                    .into(),
                );
                let track = !state.tracking_leave;
                state.tracking_leave = true;
                track
            };
            if track {
                let mut request = TRACKMOUSEEVENT {
                    cbSize: std::mem::size_of::<TRACKMOUSEEVENT>() as u32,
                    dwFlags: TME_LEAVE,
                    hwndTrack: hwnd,
                    dwHoverTime: 0,
                };
                unsafe {
                    TrackMouseEvent(&mut request);
                }
            }
            return 0;
        }
        WM_MOUSELEAVE => {
            let mut state = state.borrow_mut();
            state.tracking_leave = false;
            state.input.push(
                crate::PointerEvent {
                    kind: 6,
                    x: -1.0,
                    y: -1.0,
                    button: 0,
                }
                .into(),
            );
            return 0;
        }
        WM_LBUTTONDOWN | WM_LBUTTONUP | WM_RBUTTONDOWN | WM_RBUTTONUP | WM_MBUTTONDOWN
        | WM_MBUTTONUP => {
            let pressed = matches!(message, WM_LBUTTONDOWN | WM_RBUTTONDOWN | WM_MBUTTONDOWN);
            let button = match message {
                WM_LBUTTONDOWN | WM_LBUTTONUP => 1,
                WM_RBUTTONDOWN | WM_RBUTTONUP => 2,
                _ => 3,
            };
            {
                let mut state = state.borrow_mut();
                state.mouse = (
                    (lparam as u16 as i16) as f32,
                    ((lparam >> 16) as u16 as i16) as f32,
                );
                if button == 1 {
                    state.left = pressed;
                }
                let position = state.mouse;
                state.input.push(
                    crate::PointerEvent {
                        kind: if pressed { 4 } else { 5 },
                        x: position.0,
                        y: position.1,
                        button,
                    }
                    .into(),
                );
            }
            if pressed {
                unsafe {
                    SetCapture(hwnd);
                }
            } else if unsafe { GetCapture() } == hwnd {
                unsafe {
                    ReleaseCapture();
                }
            }
            return 0;
        }
        WM_CAPTURECHANGED | WM_CANCELMODE => {
            let mut state = state.borrow_mut();
            if state.left {
                state.left = false;
                state.input.push(
                    crate::PointerEvent {
                        kind: 7,
                        x: -1.0,
                        y: -1.0,
                        button: 0,
                    }
                    .into(),
                );
            }
        }
        WM_MOUSEWHEEL | WM_MOUSEHWHEEL => {
            let mut position = POINT {
                x: (lparam as u16 as i16) as i32,
                y: ((lparam >> 16) as u16 as i16) as i32,
            };
            if unsafe { ScreenToClient(hwnd, &mut position) } != 0 {
                let mut state = state.borrow_mut();
                let delta = ((wparam >> 16) as u16 as i16) as i32;
                let modifiers = keyboard_modifiers(&state);
                state.input.push(
                    crate::WheelEvent {
                        version: 1,
                        x: position.x as f32,
                        y: position.y as f32,
                        horizontal: if message == WM_MOUSEHWHEEL { delta } else { 0 },
                        vertical: if message == WM_MOUSEWHEEL { delta } else { 0 },
                        modifiers,
                    }
                    .into(),
                );
            }
            return 0;
        }
        WM_KEYDOWN | WM_KEYUP | WM_SYSKEYDOWN | WM_SYSKEYUP => {
            let identity = physical_key(wparam as u32, lparam);
            let pressed = matches!(message, WM_KEYDOWN | WM_SYSKEYDOWN);
            let mut state = state.borrow_mut();
            if (49..=56).contains(&identity) {
                state.modifiers[(identity - 49) as usize] = pressed;
            }
            if identity != 0 {
                let modifiers = keyboard_modifiers(&state);
                state.input.push(
                    crate::InputEvent {
                        version: 1,
                        kind: if pressed { 1 } else { 2 },
                        key: identity,
                        scalar: 0,
                        modifiers,
                        repeat: u32::from(pressed && lparam & 0x4000_0000 != 0),
                    }
                    .into(),
                );
            }
            return 0;
        }
        WM_CHAR | WM_SYSCHAR => {
            let scalar = wparam as u32;
            let mut state = state.borrow_mut();
            if (0xd800..=0xdbff).contains(&scalar) {
                state.high_surrogate = Some(scalar);
            } else if (0xdc00..=0xdfff).contains(&scalar) {
                if let Some(high) = state.high_surrogate.take() {
                    queue_scalar(
                        &mut state,
                        0x10000 + ((high - 0xd800) << 10) + scalar - 0xdc00,
                    );
                }
            } else {
                state.high_surrogate = None;
                queue_scalar(&mut state, scalar);
            }
            return 0;
        }
        0x0109 => {
            if wparam == 0xffff {
                return 1;
            }
            queue_scalar(&mut state.borrow_mut(), wparam as u32);
            return 0;
        }
        WM_KILLFOCUS => {
            let mut state = state.borrow_mut();
            state.modifiers = [false; 8];
            state.high_surrogate = None;
        }
        _ => {}
    }
    unsafe { DefWindowProcW(hwnd, message, wparam, lparam) }
}

#[cfg(test)]
mod tests {
    use super::*;
    static DISPLAY_TEST_LOCK: std::sync::Mutex<()> = std::sync::Mutex::new(());

    #[test]
    fn win32_popup_preserves_focus_places_presents_captures_and_invalidates() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        let _lock = DISPLAY_TEST_LOCK.lock().expect("display test lock");
        let title = b"Win32 popup owner";
        let owner =
            unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 320, 240) };
        assert_ne!(owner, 0);
        let owner_hwnd = handles(owner).expect("owner handle");
        unsafe {
            SetActiveWindow(owner_hwnd);
            SetFocus(owner_hwnd);
        }
        let packet = PopupConfiguration {
            version: 1,
            activate: 0,
            x: 30.25,
            y: 40.25,
            width: 80.25,
            height: 30.25,
            reserved: 0,
        };
        let id = create(owner, "native popup", packet).expect("popup creation");
        let hwnd = handles(id).expect("popup handle");
        assert_eq!(unsafe { GetFocus() }, owner_hwnd);
        assert_eq!(
            unsafe { GetWindowLongPtrW(hwnd, GWL_STYLE) } as u32 & WS_CAPTION,
            0
        );
        assert_ne!(
            unsafe { GetWindowLongPtrW(hwnd, GWL_EXSTYLE) } as u32 & WS_EX_NOACTIVATE,
            0
        );
        let current = geometry(id).expect("screen geometry");
        let expected = validate(packet, current.scale).expect("pixel bounds");
        assert!(current.work_width > 0.0 && current.work_height > 0.0);
        assert_eq!(
            (current.client_x * current.scale).round() as i32,
            expected.0
        );
        let pixels = vec![0x0012_3456; expected.2 as usize * expected.3 as usize];
        assert_eq!(present(id, &pixels, expected.2, expected.3), Some(0));
        let dc = unsafe { GetDC(hwnd) };
        assert_eq!(unsafe { GetPixel(dc, 0, 0) }, 0x0056_3412);
        unsafe {
            ReleaseDC(hwnd, dc);
            SendMessageW(hwnd, WM_LBUTTONDOWN, MK_LBUTTON, (5 << 16) | 5);
        }
        assert_eq!(unsafe { GetCapture() }, hwnd);
        unsafe {
            SendMessageW(hwnd, WM_MOUSEMOVE, MK_LBUTTON, (5 << 16) | 120);
            SendMessageW(hwnd, WM_LBUTTONUP, 0, (5 << 16) | 120);
        }
        assert_eq!(unsafe { GetFocus() }, owner_hwnd);
        let _ = poll(id).expect("popup poll");
        let mut pointer = Vec::new();
        while let Some(event) = next_event(id, 2).expect("queue").expect("packet") {
            pointer.push((event.kind, event.x));
        }
        assert!(pointer.contains(&(4, 5.0)));
        assert!(pointer.contains(&(3, 120.0)));
        assert!(pointer.contains(&(5, 120.0)));
        unsafe {
            SendMessageW(hwnd, WM_LBUTTONDOWN, MK_LBUTTON, (5 << 16) | 5);
            ReleaseCapture();
        }
        let _ = poll(id).expect("cancel poll");
        let mut canceled = false;
        while let Some(event) = next_event(id, 2)
            .expect("cancel queue")
            .expect("cancel packet")
        {
            canceled |= event.kind == 7;
        }
        assert!(canceled);
        let moved = PopupConfiguration {
            x: 50.5,
            y: 60.25,
            ..packet
        };
        assert_eq!(configure(id, moved), 0);
        let current = geometry(id).expect("moved geometry");
        assert_eq!(
            (current.client_x * current.scale).round() as i32,
            (moved.x * current.scale).round() as i32
        );
        assert_eq!(
            std::thread::spawn(move || super::super::rpf_window_supports_popup(id))
                .join()
                .expect("foreign thread"),
            -1
        );
        assert!(close(id));
        assert!(geometry(id).is_err());
        assert_eq!(crate::rpf_window_close(owner), 0);
    }

    #[test]
    fn win32_popup_activated_key_text_and_unicode_packets() {
        if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
            return;
        }
        let _lock = DISPLAY_TEST_LOCK.lock().expect("display test lock");
        let title = b"Win32 active popup owner";
        let owner =
            unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 320, 240) };
        assert_ne!(owner, 0);
        let packet = PopupConfiguration {
            version: 1,
            activate: 1,
            x: 30.0,
            y: 40.0,
            width: 80.0,
            height: 30.0,
            reserved: 0,
        };
        let id = create(owner, "active popup", packet).expect("active popup creation");
        let hwnd = handles(id).expect("popup handle");
        assert_eq!(unsafe { GetFocus() }, hwnd);
        unsafe {
            SendMessageW(hwnd, WM_KEYDOWN, VK_LSHIFT as usize, 1);
            SendMessageW(hwnd, WM_KEYDOWN, 0x41, 1);
            SendMessageW(hwnd, WM_CHAR, 'A' as usize, 1);
            SendMessageW(hwnd, WM_KEYUP, 0x41, 1);
            SendMessageW(hwnd, WM_KEYUP, VK_LSHIFT as usize, 1);
            SendMessageW(hwnd, WM_CHAR, 0xd83d, 1);
            SendMessageW(hwnd, WM_CHAR, 0xde42, 1);
        }
        let mut physical = Vec::new();
        let mut text = Vec::new();
        while let Some(event) = next_event(id, 1)
            .expect("keyboard queue")
            .expect("keyboard packet")
        {
            if event.kind == 3 {
                text.push(event.scalar);
            } else {
                physical.push((event.key, event.kind, event.modifiers));
            }
        }
        assert_eq!(physical, [(49, 1, 4), (13, 1, 4), (13, 2, 4), (49, 2, 0)]);
        assert_eq!(text, ['A' as u32, '🙂' as u32]);
        assert_eq!(crate::rpf_window_close(owner), 0);
        assert_eq!(poll(id).expect("owned popup state").open, 0);
        assert!(geometry(id).is_err());
        assert!(close(id));
    }
}
