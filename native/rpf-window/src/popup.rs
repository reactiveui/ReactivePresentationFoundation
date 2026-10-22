//! Versioned screen geometry and dedicated native popup surfaces.
//! Ordinary minifb windows keep their existing creation and event behavior.
#[cfg(target_os = "linux")]
use super::NEXT_HANDLE;
#[cfg(not(target_os = "windows"))]
use super::{WINDOWS, WindowState, events::WindowEvent};
#[cfg(target_os = "linux")]
use std::sync::atomic::Ordering;

pub const UNSUPPORTED: i32 = -4;

#[cfg(target_os = "macos")]
pub(crate) fn system_scale() -> Result<f64, i32> {
    platform::system_scale()
}

#[repr(C)]
#[derive(Clone, Copy)]
pub struct PopupConfiguration {
    pub version: u32,
    pub activate: u32,
    pub x: f64,
    pub y: f64,
    pub width: f64,
    pub height: f64,
    pub reserved: u64,
}

#[repr(C)]
#[derive(Clone, Copy)]
pub struct WindowGeometry {
    pub version: u32,
    pub reserved: u32,
    pub client_x: f64,
    pub client_y: f64,
    pub client_width: f64,
    pub client_height: f64,
    pub work_x: f64,
    pub work_y: f64,
    pub work_width: f64,
    pub work_height: f64,
    pub scale: f64,
}

pub fn validate(
    configuration: PopupConfiguration,
    scale: f64,
) -> Result<(i32, i32, u32, u32), i32> {
    if configuration.version != 1 || configuration.reserved != 0 || configuration.activate > 1 {
        return Err(-2);
    }
    if !scale.is_finite() || scale <= 0.0 || scale > 16.0 {
        return Err(-1);
    }
    let coordinates = [configuration.x * scale, configuration.y * scale];
    let dimensions = [configuration.width * scale, configuration.height * scale];
    if coordinates
        .iter()
        .any(|value| !value.is_finite() || *value < i32::MIN as f64 || *value > i32::MAX as f64)
        || dimensions
            .iter()
            .any(|value| !value.is_finite() || *value <= 0.0 || value.ceil() > 8192.0)
    {
        return Err(-1);
    }
    let width = dimensions[0].ceil() as u32;
    let height = dimensions[1].ceil() as u32;
    if u64::from(width) * u64::from(height) > 16_777_216 {
        return Err(-1);
    }
    Ok((
        coordinates[0].round() as i32,
        coordinates[1].round() as i32,
        width,
        height,
    ))
}

/// Reports absolute-placement support for this thread's owner backend.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_window_supports_popup(owner: u64) -> i32 {
    if super::rpf_window_is_main_thread() == 0 {
        return -1;
    }
    #[cfg(target_os = "linux")]
    {
        platform::capability(owner)
    }
    #[cfg(not(target_os = "linux"))]
    {
        let result = geometry(owner);
        if result.is_ok() {
            #[cfg(any(target_os = "windows", target_os = "macos"))]
            return 1;
            #[cfg(not(any(target_os = "windows", target_os = "macos")))]
            return 0;
        }
        match result {
            Err(UNSUPPORTED) => 0,
            _ => -1,
        }
    }
}

/// Creates a native popup using the owner's actual backend. Failed calls do not write the handle.
///
/// # Safety
/// `configuration` and `handle` must address aligned readable/writable packets;
/// a nonzero title length requires that many readable bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_create_popup(
    owner: u64,
    title: *const u8,
    length: u32,
    version: u32,
    size: u32,
    configuration: *const PopupConfiguration,
    handle: *mut u64,
) -> i32 {
    if version != 1 || size as usize != std::mem::size_of::<PopupConfiguration>() {
        return -2;
    }
    if configuration.is_null()
        || !configuration.is_aligned()
        || handle.is_null()
        || !handle.is_aligned()
        || (title.is_null() && length != 0)
        || length > 4096
        || super::rpf_window_is_main_thread() == 0
    {
        return -1;
    }
    let configuration = unsafe { configuration.read() };
    if let Err(status) = validate(configuration, 1.0) {
        return status;
    }
    let title = if length == 0 {
        &[][..]
    } else {
        unsafe { std::slice::from_raw_parts(title, length as usize) }
    };
    let Ok(title) = std::str::from_utf8(title) else {
        return -1;
    };
    if title.contains('\0') {
        return -1;
    }
    match platform::create(owner, title, configuration) {
        Ok(id) => {
            unsafe {
                handle.write(id);
            }
            0
        }
        Err(status) => status,
    }
}

/// Updates a dedicated popup; regular window styles cannot be changed through this export.
///
/// # Safety
/// `configuration` must point to an aligned readable PopupConfiguration.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_configure_popup(
    id: u64,
    version: u32,
    size: u32,
    configuration: *const PopupConfiguration,
) -> i32 {
    if version != 1 || size as usize != std::mem::size_of::<PopupConfiguration>() {
        return -2;
    }
    if configuration.is_null()
        || !configuration.is_aligned()
        || super::rpf_window_is_main_thread() == 0
    {
        return -1;
    }
    let configuration = unsafe { configuration.read() };
    if let Err(status) = validate(configuration, 1.0) {
        return status;
    }
    platform::configure(id, configuration)
}

/// Reads geometry. Version one requires absolute coordinates; version two also
/// returns status 1 for local Wayland popup geometry from the latest poll.
///
/// # Safety
/// `output` must point to aligned writable storage for one WindowGeometry.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_window_geometry(
    id: u64,
    version: u32,
    size: u32,
    output: *mut WindowGeometry,
) -> i32 {
    if !(1..=2).contains(&version) || size as usize != std::mem::size_of::<WindowGeometry>() {
        return -2;
    }
    if output.is_null() || !output.is_aligned() {
        return -1;
    }
    // The main-thread predicate is unconditionally 1 outside macOS.
    #[cfg(target_os = "macos")]
    if super::rpf_window_is_main_thread() == 0 {
        return -1;
    }
    #[cfg(target_os = "linux")]
    if version == 2
        && let Some(value) = platform::local_geometry(id)
    {
        unsafe {
            output.write(value);
        }
        return 1;
    }
    match geometry(id) {
        Ok(mut value) => {
            value.version = version;
            unsafe {
                output.write(value);
            }
            0
        }
        Err(status) => status,
    }
}

fn geometry(id: u64) -> Result<WindowGeometry, i32> {
    platform::geometry(id)
}

pub use platform::{active, close, next_event, poll, present, topmost};

#[cfg(target_os = "linux")]
pub fn close_owned(owner: u64) -> bool {
    platform::close_owned(owner)
}

#[cfg(not(target_os = "linux"))]
pub fn close_owned(_: u64) -> bool {
    true
}

#[cfg(target_os = "windows")]
pub fn pointer_inside(window: &crate::Window) -> Option<bool> {
    #[cfg(any(target_os = "linux", target_os = "macos"))]
    {
        platform::pointer_inside(window)
    }
    #[cfg(target_os = "windows")]
    {
        use winapi::um::winuser::{GetClientRect, GetCursorPos, ScreenToClient};
        let hwnd = window.get_window_handle() as winapi::shared::windef::HWND;
        let mut point = winapi::shared::windef::POINT { x: 0, y: 0 };
        let mut rect: winapi::shared::windef::RECT = unsafe { std::mem::zeroed() };
        if unsafe { GetCursorPos(&mut point) } == 0
            || unsafe { ScreenToClient(hwnd, &mut point) } == 0
            || unsafe { GetClientRect(hwnd, &mut rect) } == 0
        {
            return None;
        }
        Some(
            point.x >= rect.left
                && point.y >= rect.top
                && point.x < rect.right
                && point.y < rect.bottom,
        )
    }
    #[cfg(not(any(target_os = "linux", target_os = "windows", target_os = "macos")))]
    {
        let _ = window;
        None
    }
}

#[cfg(target_os = "linux")]
mod platform {
    use super::*;
    use crate::events::EventQueue;
    use raw_window_handle::{HasDisplayHandle, HasWindowHandle, RawDisplayHandle, RawWindowHandle};
    use std::{
        cell::RefCell,
        collections::HashMap,
        ffi::{CStr, CString},
        ptr,
    };
    use x11_dl::{xlib, xrandr};

    thread_local! { static POPUPS: RefCell<HashMap<u64, Popup>> = RefCell::new(HashMap::new()); }
    struct WaylandPopup {
        owner: u64,
        pixels: Vec<u32>,
        geometry: Option<WindowGeometry>,
    }

    thread_local! { static WAYLAND_POPUPS: RefCell<HashMap<u64, WaylandPopup>> = RefCell::new(HashMap::new()); }

    pub(super) fn local_geometry(id: u64) -> Option<WindowGeometry> {
        WAYLAND_POPUPS
            .with(|popups| popups.borrow().get(&id).and_then(|popup| popup.geometry))
            .or_else(|| {
                WINDOWS.with(|windows| {
                    let windows = windows.borrow();
                    let window = &windows.get(&id)?.window;
                    match (
                        window.display_handle().ok()?.as_raw(),
                        window.window_handle().ok()?.as_raw(),
                    ) {
                        (RawDisplayHandle::Wayland(_), RawWindowHandle::Wayland(_)) => {
                            let scale = window.scale_factor()?;
                            let (width, height) = window.get_size();
                            Some(WindowGeometry {
                                version: 2,
                                reserved: 0,
                                client_x: 0.0,
                                client_y: 0.0,
                                client_width: width as f64 / scale,
                                client_height: height as f64 / scale,
                                work_x: 0.0,
                                work_y: 0.0,
                                work_width: 0.0,
                                work_height: 0.0,
                                scale,
                            })
                        }
                        _ => None,
                    }
                })
            })
    }

    fn cache_geometry(popup: &mut WaylandPopup, state: WindowState, scale: i32) -> WindowState {
        popup.geometry = Some(WindowGeometry {
            version: 2,
            reserved: 0,
            client_x: 0.0,
            client_y: 0.0,
            client_width: f64::from(state.width) / f64::from(scale),
            client_height: f64::from(state.height) / f64::from(scale),
            work_x: 0.0,
            work_y: 0.0,
            work_width: 0.0,
            work_height: 0.0,
            scale: f64::from(scale),
        });
        state
    }

    pub fn capability(id: u64) -> i32 {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return 2;
        }
        if POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return 1;
        }
        WINDOWS.with(|windows| {
            let windows = windows.borrow();
            let Some(host) = windows.get(&id) else {
                return -1;
            };
            match (
                host.window.display_handle().map(|handle| handle.as_raw()),
                host.window.window_handle().map(|handle| handle.as_raw()),
            ) {
                (Ok(RawDisplayHandle::Xlib(_)), Ok(RawWindowHandle::Xlib(_))) => 1,
                (Ok(RawDisplayHandle::Wayland(_)), Ok(RawWindowHandle::Wayland(_))) => 2,
                _ => 0,
            }
        })
    }

    struct Popup {
        xlib: xlib::Xlib,
        display: *mut xlib::Display,
        window: xlib::Window,
        gc: xlib::GC,
        scale: f64,
        width: u32,
        height: u32,
        input: EventQueue,
        held: std::collections::HashSet<u32>,
        held_modifiers: HashMap<u32, u32>,
        input_method: xlib::XIM,
        input_context: xlib::XIC,
        mouse: (f32, f32),
        left: bool,
        open: bool,
    }

    impl Drop for Popup {
        fn drop(&mut self) {
            unsafe {
                if !self.input_context.is_null() {
                    (self.xlib.XDestroyIC)(self.input_context);
                }
                if !self.input_method.is_null() {
                    (self.xlib.XCloseIM)(self.input_method);
                }
                (self.xlib.XFreeGC)(self.display, self.gc);
                if self.open {
                    (self.xlib.XDestroyWindow)(self.display, self.window);
                }
                (self.xlib.XCloseDisplay)(self.display);
            }
        }
    }

    fn regular_handles(id: u64) -> Result<(*mut xlib::Display, xlib::Window), i32> {
        WINDOWS.with(|windows| {
            let windows = windows.borrow();
            let host = windows.get(&id).ok_or(-1)?;
            if !host.window.is_open() {
                return Err(-1);
            }
            match (
                host.window
                    .display_handle()
                    .map_err(|_| UNSUPPORTED)?
                    .as_raw(),
                host.window
                    .window_handle()
                    .map_err(|_| UNSUPPORTED)?
                    .as_raw(),
            ) {
                (RawDisplayHandle::Xlib(display), RawWindowHandle::Xlib(window)) => {
                    Ok((display.display.ok_or(-1)?.as_ptr().cast(), window.window))
                }
                _ => Err(UNSUPPORTED),
            }
        })
    }

    fn handles(id: u64) -> Result<(*mut xlib::Display, xlib::Window), i32> {
        if let Some(result) = POPUPS.with(|popups| {
            popups.borrow_mut().get_mut(&id).map(|popup| {
                popup.pump();
                if popup.open {
                    Ok((popup.display, popup.window))
                } else {
                    Err(-1)
                }
            })
        }) {
            return result;
        }
        regular_handles(id)
    }

    fn scale(xlib: &xlib::Xlib, display: *mut xlib::Display) -> f64 {
        // X11 has one logical desktop scale. Respect Xft.dpi rather than physical
        // display millimeters, which are frequently unset or fabricated by servers.
        let resources = unsafe { (xlib.XResourceManagerString)(display) };
        if !resources.is_null() {
            let resources = unsafe { CStr::from_ptr(resources) }.to_string_lossy();
            for line in resources.lines() {
                if let Some((key, value)) = line.split_once(':')
                    && key.trim().eq_ignore_ascii_case("Xft.dpi")
                    && let Ok(dpi) = value.trim().parse::<f64>()
                    && dpi.is_finite()
                    && (48.0..=1536.0).contains(&dpi)
                {
                    return dpi / 96.0;
                }
            }
        }
        1.0
    }

    unsafe fn property(
        xlib: &xlib::Xlib,
        display: *mut xlib::Display,
        window: xlib::Window,
        name: &CStr,
    ) -> Vec<std::os::raw::c_ulong> {
        let atom = unsafe { (xlib.XInternAtom)(display, name.as_ptr(), xlib::True) };
        if atom == 0 {
            return Vec::new();
        }
        let mut actual = 0;
        let mut format = 0;
        let mut count = 0;
        let mut remaining = 0;
        let mut data = ptr::null_mut();
        let status = unsafe {
            (xlib.XGetWindowProperty)(
                display,
                window,
                atom,
                0,
                4096,
                xlib::False,
                xlib::XA_CARDINAL,
                &mut actual,
                &mut format,
                &mut count,
                &mut remaining,
                &mut data,
            )
        };
        let result = if status == xlib::Success as i32
            && actual == xlib::XA_CARDINAL
            && format == 32
            && !data.is_null()
            && count <= 4096
        {
            unsafe {
                std::slice::from_raw_parts(data.cast::<std::os::raw::c_ulong>(), count as usize)
            }
            .to_vec()
        } else {
            Vec::new()
        };
        if !data.is_null() {
            unsafe {
                (xlib.XFree)(data.cast());
            }
        }
        result
    }

    pub fn geometry(id: u64) -> Result<WindowGeometry, i32> {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return Err(UNSUPPORTED);
        }
        let (display, window) = handles(id)?;
        let xlib = xlib::Xlib::open().map_err(|_| UNSUPPORTED)?;
        let mut attributes: xlib::XWindowAttributes = unsafe { std::mem::zeroed() };
        let mut x = 0;
        let mut y = 0;
        let mut child = 0;
        let root = unsafe { (xlib.XDefaultRootWindow)(display) };
        if unsafe { (xlib.XGetWindowAttributes)(display, window, &mut attributes) } == 0
            || unsafe {
                (xlib.XTranslateCoordinates)(
                    display, window, root, 0, 0, &mut x, &mut y, &mut child,
                )
            } == 0
        {
            return Err(-1);
        }
        let screen = unsafe { (xlib.XDefaultScreen)(display) };
        let mut work = (
            0.0,
            0.0,
            unsafe { (xlib.XDisplayWidth)(display, screen) } as f64,
            unsafe { (xlib.XDisplayHeight)(display, screen) } as f64,
        );
        // Pick the monitor containing the client origin, then intersect the current
        // desktop's EWMH work area so panels/taskbars reduce available placement.
        if let Ok(randr) = xrandr::Xrandr::open() {
            let mut count = 0;
            let mut major = 0;
            let mut minor = 0;
            let supported = unsafe { (randr.XRRQueryVersion)(display, &mut major, &mut minor) }
                != 0
                && (major > 1 || (major == 1 && minor >= 5));
            let monitors = if supported {
                unsafe { (randr.XRRGetMonitors)(display, root, xlib::True, &mut count) }
            } else {
                ptr::null_mut()
            };
            if !monitors.is_null() {
                if (0..=256).contains(&count) {
                    for monitor in unsafe { std::slice::from_raw_parts(monitors, count as usize) } {
                        if x >= monitor.x
                            && y >= monitor.y
                            && i64::from(x) < i64::from(monitor.x) + i64::from(monitor.width)
                            && i64::from(y) < i64::from(monitor.y) + i64::from(monitor.height)
                        {
                            work = (
                                monitor.x as f64,
                                monitor.y as f64,
                                monitor.width as f64,
                                monitor.height as f64,
                            );
                            break;
                        }
                    }
                }
                unsafe {
                    (randr.XRRFreeMonitors)(monitors);
                }
            }
        }
        let desktop = unsafe { property(&xlib, display, root, c"_NET_CURRENT_DESKTOP") }
            .first()
            .copied()
            .unwrap_or(0);
        let areas = unsafe { property(&xlib, display, root, c"_NET_WORKAREA") };
        if let Ok(offset) = usize::try_from(desktop.saturating_mul(4))
            && let Some(area) = areas.get(offset..offset.saturating_add(4))
        {
            let left = work.0.max(area[0] as u32 as i32 as f64);
            let top = work.1.max(area[1] as u32 as i32 as f64);
            let right = (work.0 + work.2).min(area[0] as u32 as i32 as f64 + area[2] as f64);
            let bottom = (work.1 + work.3).min(area[1] as u32 as i32 as f64 + area[3] as f64);
            if right > left && bottom > top {
                work = (left, top, right - left, bottom - top);
            }
        }
        let scale = scale(&xlib, display);
        Ok(WindowGeometry {
            version: 1,
            reserved: 0,
            client_x: x as f64 / scale,
            client_y: y as f64 / scale,
            client_width: attributes.width as f64 / scale,
            client_height: attributes.height as f64 / scale,
            work_x: work.0 / scale,
            work_y: work.1 / scale,
            work_width: work.2 / scale,
            work_height: work.3 / scale,
            scale,
        })
    }

    pub fn create(owner: u64, title: &str, configuration: PopupConfiguration) -> Result<u64, i32> {
        if configuration.activate != 0
            && (WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&owner))
                || capability(owner) == 2)
        {
            return Err(UNSUPPORTED);
        }
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&owner)) {
            let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
            crate::unix_window::create_nested_wayland_popup(owner, id, configuration)
                .map_err(|_| -1)?;
            WAYLAND_POPUPS.with(|popups| {
                popups.borrow_mut().insert(
                    id,
                    WaylandPopup {
                        owner,
                        pixels: Vec::new(),
                        geometry: None,
                    },
                );
            });
            return Ok(id);
        }
        let wayland = WINDOWS.with(|windows| {
            let windows = windows.borrow();
            let host = windows.get(&owner)?;
            let display = host.window.display_handle().ok()?.as_raw();
            let window = host.window.window_handle().ok()?.as_raw();
            matches!(
                (display, window),
                (RawDisplayHandle::Wayland(_), RawWindowHandle::Wayland(_))
            )
            .then(|| {
                let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
                crate::unix_window::create_wayland_popup(&host.window, id, configuration)
                    .map(|()| id)
            })
        });
        if let Some(result) = wayland {
            let id = result.map_err(|_| -1)?;
            WAYLAND_POPUPS.with(|popups| {
                popups.borrow_mut().insert(
                    id,
                    WaylandPopup {
                        owner,
                        pixels: Vec::new(),
                        geometry: None,
                    },
                );
            });
            return Ok(id);
        }

        let (owner_display, owner_window) = handles(owner)?;
        let xlib = xlib::Xlib::open().map_err(|_| UNSUPPORTED)?;
        create_x11(owner_display, owner_window, title, configuration, xlib)
    }

    // Own the loaded table for the entire popup lifetime. Keeping the native
    // operations together also lets integration tests inject allocation failures
    // while exercising the real X server and the unchanged cleanup paths.
    fn create_x11(
        owner_display: *mut xlib::Display,
        owner_window: xlib::Window,
        title: &str,
        configuration: PopupConfiguration,
        xlib: xlib::Xlib,
    ) -> Result<u64, i32> {
        let display = unsafe { (xlib.XOpenDisplay)((xlib.XDisplayString)(owner_display)) };
        if display.is_null() {
            return Err(-1);
        }
        let scale = scale(&xlib, display);
        let (x, y, width, height) = match validate(configuration, scale) {
            Ok(value) => value,
            Err(status) => {
                unsafe {
                    (xlib.XCloseDisplay)(display);
                }
                return Err(status);
            }
        };
        let screen = unsafe { (xlib.XDefaultScreen)(display) };
        let root = unsafe { (xlib.XRootWindow)(display, screen) };
        let mut attributes: xlib::XSetWindowAttributes = unsafe { std::mem::zeroed() };
        attributes.override_redirect = xlib::True;
        attributes.event_mask = xlib::KeyPressMask
            | xlib::KeyReleaseMask
            | xlib::PointerMotionMask
            | xlib::ButtonPressMask
            | xlib::ButtonReleaseMask
            | xlib::StructureNotifyMask
            | xlib::ExposureMask
            | xlib::FocusChangeMask
            | xlib::LeaveWindowMask;
        let window = unsafe {
            (xlib.XCreateWindow)(
                display,
                root,
                x,
                y,
                width,
                height,
                0,
                (xlib.XDefaultDepth)(display, screen),
                xlib::InputOutput as u32,
                (xlib.XDefaultVisual)(display, screen),
                xlib::CWOverrideRedirect | xlib::CWEventMask,
                &mut attributes,
            )
        };
        if window == 0 {
            unsafe {
                (xlib.XCloseDisplay)(display);
            }
            return Err(-1);
        }
        let gc = unsafe { (xlib.XCreateGC)(display, window, 0, ptr::null_mut()) };
        if gc.is_null() {
            unsafe {
                (xlib.XDestroyWindow)(display, window);
                (xlib.XCloseDisplay)(display);
            }
            return Err(-1);
        }
        let mut popup = Popup {
            xlib,
            display,
            window,
            gc,
            scale,
            width,
            height,
            input: EventQueue::default(),
            held: std::collections::HashSet::new(),
            held_modifiers: HashMap::new(),
            input_method: ptr::null_mut(),
            input_context: ptr::null_mut(),
            mouse: (-1.0, -1.0),
            left: false,
            open: true,
        };
        let title = CString::new(title).map_err(|_| -1)?;
        unsafe {
            popup.input_method =
                (popup.xlib.XOpenIM)(display, ptr::null_mut(), ptr::null_mut(), ptr::null_mut());
            if !popup.input_method.is_null() {
                popup.input_context = (popup.xlib.XCreateIC)(
                    popup.input_method,
                    c"inputStyle".as_ptr(),
                    (xlib::XIMPreeditNothing | xlib::XIMStatusNothing) as std::os::raw::c_ulong,
                    c"clientWindow".as_ptr(),
                    window,
                    c"focusWindow".as_ptr(),
                    window,
                    ptr::null::<std::os::raw::c_char>(),
                );
            }
            if configuration.activate == 1 && popup.input_context.is_null() {
                return Err(UNSUPPORTED);
            }
            (popup.xlib.XStoreName)(display, window, title.as_ptr());
            (popup.xlib.XSetTransientForHint)(display, window, owner_window);
            let mut hints: xlib::XWMHints = std::mem::zeroed();
            hints.flags = xlib::InputHint;
            hints.input = configuration.activate as i32;
            (popup.xlib.XSetWMHints)(display, window, &mut hints);
            (popup.xlib.XMapRaised)(display, window);
            if configuration.activate == 1 {
                (popup.xlib.XSetInputFocus)(
                    display,
                    window,
                    xlib::RevertToParent,
                    xlib::CurrentTime,
                );
            }
            (popup.xlib.XSync)(display, xlib::False);
        }
        popup.pump();
        let id = NEXT_HANDLE.fetch_add(1, Ordering::Relaxed);
        POPUPS.with(|popups| popups.borrow_mut().insert(id, popup));
        Ok(id)
    }

    fn modifiers(state: u32) -> u32 {
        (if state & xlib::Mod1Mask != 0 { 1 } else { 0 })
            | (if state & xlib::ControlMask != 0 { 2 } else { 0 })
            | (if state & xlib::ShiftMask != 0 { 4 } else { 0 })
            | (if state & xlib::Mod4Mask != 0 { 8 } else { 0 })
    }

    fn key_identity(symbol: std::os::raw::c_ulong) -> u32 {
        match symbol {
            0xff08 => 1,
            0xff09 => 2,
            0xff0d | 0xff8d => 3,
            0xff1b => 4,
            0x20 => 5,
            0xffff => 6,
            0xff51 => 7,
            0xff53 => 8,
            0xff52 => 9,
            0xff54 => 10,
            0xff50 => 11,
            0xff57 => 12,
            0x61..=0x7a => (symbol - 0x61) as u32 + 13,
            0x41..=0x5a => (symbol - 0x41) as u32 + 13,
            0x30..=0x39 => (symbol - 0x30) as u32 + 39,
            0xffe1 => 49,
            0xffe2 => 50,
            0xffe3 => 51,
            0xffe4 => 52,
            0xffe9 => 53,
            0xffea => 54,
            0xffeb => 55,
            0xffec => 56,
            _ => 0,
        }
    }

    impl Popup {
        fn pump(&mut self) {
            // Each surface owns its connection; pumping cannot consume another host's input.
            while unsafe { (self.xlib.XPending)(self.display) } > 0 {
                let mut event: xlib::XEvent = unsafe { std::mem::zeroed() };
                unsafe {
                    (self.xlib.XNextEvent)(self.display, &mut event);
                }
                if unsafe { (self.xlib.XFilterEvent)(&mut event, self.window) } != 0 {
                    continue;
                }
                match event.get_type() {
                    xlib::KeyPress | xlib::KeyRelease => {
                        let mut key = unsafe { event.key };
                        let pressed = event.get_type() == xlib::KeyPress;
                        // X11 autorepeat is a release/press pair with the same timestamp.
                        if !pressed && unsafe { (self.xlib.XPending)(self.display) } > 0 {
                            let mut next: xlib::XEvent = unsafe { std::mem::zeroed() };
                            unsafe {
                                (self.xlib.XPeekEvent)(self.display, &mut next);
                            }
                            if next.get_type() == xlib::KeyPress {
                                let next = unsafe { next.key };
                                if next.keycode == key.keycode && next.time == key.time {
                                    continue;
                                }
                            }
                        }
                        let symbol = unsafe { (self.xlib.XLookupKeysym)(&mut key, 0) };
                        let identity = key_identity(symbol);
                        let repeat = if pressed {
                            !self.held.insert(key.keycode)
                        } else {
                            self.held.remove(&key.keycode);
                            false
                        };
                        let modifier = match identity {
                            49 | 50 => 4,
                            51 | 52 => 2,
                            53 | 54 => 1,
                            55 | 56 => 8,
                            _ => 0,
                        };
                        let mut modifiers = modifiers(key.state);
                        if modifier != 0 {
                            if pressed {
                                self.held_modifiers.insert(key.keycode, modifier);
                                modifiers |= modifier;
                            } else {
                                self.held_modifiers.remove(&key.keycode);
                                if !self.held_modifiers.values().any(|held| *held == modifier) {
                                    modifiers &= !modifier;
                                }
                            }
                        }
                        if identity != 0 {
                            self.input.push(
                                crate::InputEvent {
                                    version: 1,
                                    kind: if pressed { 1 } else { 2 },
                                    key: identity,
                                    scalar: 0,
                                    modifiers,
                                    repeat: u32::from(repeat),
                                }
                                .into(),
                            );
                        }
                        if pressed && !self.input_context.is_null() {
                            let mut bytes = [0_i8; 4096];
                            let mut symbol = 0;
                            let mut status = 0;
                            let count = unsafe {
                                (self.xlib.Xutf8LookupString)(
                                    self.input_context,
                                    &mut key,
                                    bytes.as_mut_ptr(),
                                    bytes.len() as i32,
                                    &mut symbol,
                                    &mut status,
                                )
                            };
                            if count > 0
                                && count <= bytes.len() as i32
                                && status != xlib::XBufferOverflow
                            {
                                let bytes = unsafe {
                                    std::slice::from_raw_parts(
                                        bytes.as_ptr().cast::<u8>(),
                                        count as usize,
                                    )
                                };
                                if let Ok(text) = std::str::from_utf8(bytes) {
                                    for scalar in text.chars().filter(|scalar| !scalar.is_control())
                                    {
                                        self.input.push(
                                            crate::InputEvent {
                                                version: 1,
                                                kind: 3,
                                                key: 0,
                                                scalar: scalar as u32,
                                                modifiers,
                                                repeat: 0,
                                            }
                                            .into(),
                                        );
                                    }
                                }
                            }
                        }
                    }
                    xlib::FocusIn => {
                        if !self.input_context.is_null() {
                            unsafe {
                                (self.xlib.XSetICFocus)(self.input_context);
                            }
                        }
                    }
                    xlib::FocusOut => {
                        self.held.clear();
                        self.held_modifiers.clear();
                        if !self.input_context.is_null() {
                            unsafe {
                                (self.xlib.XUnsetICFocus)(self.input_context);
                            }
                        }
                    }
                    xlib::MappingNotify => {
                        let mut mapping = unsafe { event.mapping };
                        unsafe {
                            (self.xlib.XRefreshKeyboardMapping)(&mut mapping);
                        }
                    }
                    xlib::MotionNotify => {
                        let motion = unsafe { event.motion };
                        self.mouse = (motion.x as f32, motion.y as f32);
                        self.input.push(
                            crate::PointerEvent {
                                kind: 3,
                                x: self.mouse.0,
                                y: self.mouse.1,
                                button: 0,
                            }
                            .into(),
                        );
                    }
                    xlib::ButtonPress | xlib::ButtonRelease => {
                        let button = unsafe { event.button };
                        self.mouse = (button.x as f32, button.y as f32);
                        let pressed = event.get_type() == xlib::ButtonPress;
                        if (4..=7).contains(&button.button) {
                            if pressed {
                                self.input.push(
                                    crate::WheelEvent {
                                        version: 1,
                                        x: self.mouse.0,
                                        y: self.mouse.1,
                                        horizontal: match button.button {
                                            6 => -120,
                                            7 => 120,
                                            _ => 0,
                                        },
                                        vertical: match button.button {
                                            4 => 120,
                                            5 => -120,
                                            _ => 0,
                                        },
                                        modifiers: (if button.state & xlib::ControlMask != 0 {
                                            2
                                        } else {
                                            0
                                        }) | (if button.state & xlib::ShiftMask != 0 {
                                            4
                                        } else {
                                            0
                                        }) | (if button.state & xlib::Mod1Mask != 0 {
                                            1
                                        } else {
                                            0
                                        }) | (if button.state & xlib::Mod4Mask != 0 {
                                            8
                                        } else {
                                            0
                                        }),
                                    }
                                    .into(),
                                );
                            }
                        } else {
                            let identity = match button.button {
                                1 => 1,
                                2 => 3,
                                3 => 2,
                                _ => 0,
                            };
                            if identity == 1 {
                                self.left = pressed;
                            }
                            if identity != 0 {
                                self.input.push(
                                    crate::PointerEvent {
                                        kind: if pressed { 4 } else { 5 },
                                        x: self.mouse.0,
                                        y: self.mouse.1,
                                        button: identity,
                                    }
                                    .into(),
                                );
                            }
                        }
                    }
                    xlib::ConfigureNotify => {
                        let event = unsafe { event.configure };
                        self.width = event.width.max(1) as u32;
                        self.height = event.height.max(1) as u32;
                    }
                    xlib::LeaveNotify => {
                        self.mouse = (-1.0, -1.0);
                        self.input.push(
                            crate::PointerEvent {
                                kind: 6,
                                x: -1.0,
                                y: -1.0,
                                button: 0,
                            }
                            .into(),
                        );
                    }
                    xlib::DestroyNotify => {
                        self.open = false;
                    }
                    _ => {}
                }
            }
        }
    }

    pub fn configure(id: u64, configuration: PopupConfiguration) -> i32 {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            if configuration.activate != 0 {
                return UNSUPPORTED;
            }
            return crate::unix_window::configure_wayland_popup(id, configuration)
                .map(|()| 0)
                .unwrap_or(-1);
        }
        POPUPS.with(|popups| {
            let mut popups = popups.borrow_mut();
            let Some(popup) = popups.get_mut(&id) else {
                return -1;
            };
            if !popup.open {
                return -1;
            }
            if configuration.activate == 1 && popup.input_context.is_null() {
                return UNSUPPORTED;
            }
            let (x, y, width, height) = match validate(configuration, popup.scale) {
                Ok(value) => value,
                Err(status) => return status,
            };
            unsafe {
                (popup.xlib.XMoveResizeWindow)(popup.display, popup.window, x, y, width, height);
                if configuration.activate == 1 {
                    (popup.xlib.XSetInputFocus)(
                        popup.display,
                        popup.window,
                        xlib::RevertToParent,
                        xlib::CurrentTime,
                    );
                }
                (popup.xlib.XSync)(popup.display, xlib::False);
            }
            popup.width = width;
            popup.height = height;
            0
        })
    }

    pub fn active(id: u64) -> Option<bool> {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return Some(crate::unix_window::active_wayland_popup(id).unwrap_or(false));
        }
        POPUPS.with(|popups| {
            popups.borrow().get(&id).map(|popup| {
                let mut focus = 0;
                let mut revert = 0;
                unsafe {
                    (popup.xlib.XGetInputFocus)(popup.display, &mut focus, &mut revert);
                }
                popup.open && focus == popup.window
            })
        })
    }

    pub fn close(id: u64) -> bool {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            let Ok(removed) = crate::unix_window::close_wayland_popup(id) else {
                return false;
            };
            if removed.is_empty() {
                return false;
            }
            WAYLAND_POPUPS.with(|popups| {
                let mut popups = popups.borrow_mut();
                for popup in removed {
                    popups.remove(&popup);
                }
            });
            return true;
        }
        POPUPS.with(|popups| popups.borrow_mut().remove(&id).is_some())
    }

    pub fn close_owned(owner: u64) -> bool {
        let owns_popup = WAYLAND_POPUPS.with(|popups| {
            let popups = popups.borrow();
            popups.keys().any(|id| {
                let mut current = *id;
                while let Some(popup) = popups.get(&current) {
                    if popup.owner == owner {
                        return true;
                    }
                    current = popup.owner;
                }
                false
            })
        });
        if !owns_popup {
            return true;
        }
        let Ok(removed) = crate::unix_window::close_wayland_popup_owner(owner) else {
            return false;
        };
        WAYLAND_POPUPS.with(|popups| {
            let mut popups = popups.borrow_mut();
            for popup in removed {
                popups.remove(&popup);
            }
        });
        true
    }

    pub fn topmost(id: u64, _topmost: bool) -> Option<i32> {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return Some(0);
        }
        POPUPS.with(|popups| {
            popups.borrow().get(&id).map(|popup| {
                if !popup.open {
                    return -1;
                }
                unsafe {
                    (popup.xlib.XRaiseWindow)(popup.display, popup.window);
                    (popup.xlib.XFlush)(popup.display);
                }
                0
            })
        })
    }

    pub fn poll(id: u64) -> Option<WindowState> {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return Some(
                crate::unix_window::poll_wayland_popup(id)
                    .map(|(state, scale)| {
                        WAYLAND_POPUPS.with(|popups| {
                            cache_geometry(
                                popups.borrow_mut().get_mut(&id).expect("registered popup"),
                                state,
                                scale,
                            )
                        })
                    })
                    .unwrap_or(WindowState {
                        width: 0,
                        height: 0,
                        mouse_x: -1.0,
                        mouse_y: -1.0,
                        left_button: 0,
                        open: 0,
                    }),
            );
        }
        POPUPS.with(|popups| {
            popups.borrow_mut().get_mut(&id).map(|popup| {
                popup.pump();
                WindowState {
                    width: popup.width,
                    height: popup.height,
                    mouse_x: popup.mouse.0,
                    mouse_y: popup.mouse.1,
                    left_button: u32::from(popup.left),
                    open: u32::from(popup.open),
                }
            })
        })
    }

    pub fn next_event(id: u64, category: u32) -> Option<Result<Option<WindowEvent>, i32>> {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return Some(
                crate::unix_window::next_wayland_popup_event(id, category).unwrap_or(Err(-1)),
            );
        }
        POPUPS.with(|popups| {
            popups
                .borrow_mut()
                .get_mut(&id)
                .map(|popup| popup.input.next(category))
        })
    }

    pub fn present(id: u64, pixels: &[u32], width: u32, height: u32) -> Option<i32> {
        if WAYLAND_POPUPS.with(|popups| popups.borrow().contains_key(&id)) {
            return Some(WAYLAND_POPUPS.with(|popups| {
                let mut popups = popups.borrow_mut();
                let Some(popup) = popups.get_mut(&id) else {
                    return -1;
                };
                popup.pixels.resize(pixels.len(), 0);
                popup.pixels.copy_from_slice(pixels);
                let submitted = std::mem::take(&mut popup.pixels);
                let (result, returned) =
                    crate::unix_window::present_wayland_popup(id, submitted, width, height);
                popup.pixels = returned;
                result.map(|()| 0).unwrap_or(-1)
            }));
        }
        POPUPS.with(|popups| {
            popups.borrow_mut().get_mut(&id).map(|popup| {
                if !popup.open || width != popup.width || height != popup.height {
                    return -1;
                }
                let screen = unsafe { (popup.xlib.XDefaultScreen)(popup.display) };
                let image = unsafe {
                    (popup.xlib.XCreateImage)(
                        popup.display,
                        (popup.xlib.XDefaultVisual)(popup.display, screen),
                        (popup.xlib.XDefaultDepth)(popup.display, screen) as u32,
                        xlib::ZPixmap,
                        0,
                        pixels.as_ptr().cast_mut().cast(),
                        width,
                        height,
                        32,
                        (width * 4) as i32,
                    )
                };
                if image.is_null() {
                    return -1;
                }
                // Only the standard 32-bit TrueColor format matches the framebuffer contract.
                let supported = unsafe {
                    (*image).byte_order
                        == if cfg!(target_endian = "little") {
                            xlib::LSBFirst
                        } else {
                            xlib::MSBFirst
                        }
                        && (*image).bits_per_pixel == 32
                        && (*image).red_mask == 0xff0000
                        && (*image).green_mask == 0xff00
                        && (*image).blue_mask == 0xff
                };
                if supported {
                    unsafe {
                        (popup.xlib.XPutImage)(
                            popup.display,
                            popup.window,
                            popup.gc,
                            image,
                            0,
                            0,
                            0,
                            0,
                            width,
                            height,
                        );
                    }
                }
                // XDestroyImage owns image.data; detach the borrowed managed framebuffer first.
                unsafe {
                    (*image).data = ptr::null_mut();
                    (popup.xlib.XDestroyImage)(image);
                    (popup.xlib.XFlush)(popup.display);
                }
                popup.pump();
                if supported { 0 } else { UNSUPPORTED }
            })
        })
    }

    #[cfg(test)]
    mod integration_tests {
        use super::*;
        static DISPLAY_TEST_LOCK: std::sync::Mutex<()> = std::sync::Mutex::new(());

        #[derive(Clone, Copy, Debug, PartialEq)]
        enum AllocationFailure {
            Display,
            Window,
            GraphicsContext,
            InputMethod,
        }

        struct AllocationProbe {
            real: xlib::Xlib,
            failure: Option<AllocationFailure>,
            calls: Vec<&'static str>,
            closed_displays: Vec<*mut xlib::Display>,
            destroyed_windows: Vec<xlib::Window>,
        }

        thread_local! {
            static ALLOCATION_PROBE: std::cell::RefCell<Option<AllocationProbe>> = const {
                std::cell::RefCell::new(None)
            };
        }

        impl AllocationProbe {
            fn fails(&mut self, failure: AllocationFailure, call: &'static str) -> bool {
                self.calls.push(call);
                if self.failure == Some(failure) {
                    self.failure = None;
                    true
                } else {
                    false
                }
            }
        }

        struct AllocationProbeGuard;

        impl Drop for AllocationProbeGuard {
            fn drop(&mut self) {
                ALLOCATION_PROBE.with(|probe| *probe.borrow_mut() = None);
            }
        }

        unsafe extern "C" fn probe_open_display(
            name: *const std::os::raw::c_char,
        ) -> *mut xlib::Display {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                if probe.fails(AllocationFailure::Display, "open display") {
                    ptr::null_mut()
                } else {
                    unsafe { (probe.real.XOpenDisplay)(name) }
                }
            })
        }

        unsafe extern "C" fn probe_create_window(
            display: *mut xlib::Display,
            parent: xlib::Window,
            x: i32,
            y: i32,
            width: u32,
            height: u32,
            border: u32,
            depth: i32,
            class: u32,
            visual: *mut xlib::Visual,
            mask: std::os::raw::c_ulong,
            attributes: *mut xlib::XSetWindowAttributes,
        ) -> xlib::Window {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                if probe.fails(AllocationFailure::Window, "create window") {
                    0
                } else {
                    unsafe {
                        (probe.real.XCreateWindow)(
                            display, parent, x, y, width, height, border, depth, class, visual,
                            mask, attributes,
                        )
                    }
                }
            })
        }

        unsafe extern "C" fn probe_create_gc(
            display: *mut xlib::Display,
            drawable: xlib::Drawable,
            mask: std::os::raw::c_ulong,
            values: *mut xlib::XGCValues,
        ) -> xlib::GC {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                if probe.fails(AllocationFailure::GraphicsContext, "create gc") {
                    ptr::null_mut()
                } else {
                    unsafe { (probe.real.XCreateGC)(display, drawable, mask, values) }
                }
            })
        }

        unsafe extern "C" fn probe_open_im(
            display: *mut xlib::Display,
            database: xlib::XrmDatabase,
            name: *mut std::os::raw::c_char,
            class: *mut std::os::raw::c_char,
        ) -> xlib::XIM {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                if probe.fails(AllocationFailure::InputMethod, "open im") {
                    ptr::null_mut()
                } else {
                    unsafe { (probe.real.XOpenIM)(display, database, name, class) }
                }
            })
        }

        unsafe extern "C" fn probe_free_gc(display: *mut xlib::Display, gc: xlib::GC) -> i32 {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                probe.calls.push("free gc");
                unsafe { (probe.real.XFreeGC)(display, gc) }
            })
        }

        unsafe extern "C" fn probe_destroy_window(
            display: *mut xlib::Display,
            window: xlib::Window,
        ) -> i32 {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                probe.calls.push("destroy window");
                probe.destroyed_windows.push(window);
                unsafe { (probe.real.XDestroyWindow)(display, window) }
            })
        }

        unsafe extern "C" fn probe_close_display(display: *mut xlib::Display) -> i32 {
            ALLOCATION_PROBE.with(|probe| {
                let mut probe = probe.borrow_mut();
                let probe = probe.as_mut().unwrap();
                probe.calls.push("close display");
                probe.closed_displays.push(display);
                unsafe { (probe.real.XCloseDisplay)(display) }
            })
        }

        fn allocation_probe(
            failure: Option<AllocationFailure>,
        ) -> (xlib::Xlib, AllocationProbeGuard) {
            let mut xlib = xlib::Xlib::open().expect("Xlib");
            ALLOCATION_PROBE.with(|probe| {
                assert!(probe.borrow().is_none());
                *probe.borrow_mut() = Some(AllocationProbe {
                    real: xlib::Xlib::open().expect("real Xlib cleanup table"),
                    failure,
                    calls: Vec::new(),
                    closed_displays: Vec::new(),
                    destroyed_windows: Vec::new(),
                });
            });
            xlib.XOpenDisplay = probe_open_display;
            xlib.XCreateWindow = probe_create_window;
            xlib.XCreateGC = probe_create_gc;
            xlib.XOpenIM = probe_open_im;
            xlib.XFreeGC = probe_free_gc;
            xlib.XDestroyWindow = probe_destroy_window;
            xlib.XCloseDisplay = probe_close_display;
            (xlib, AllocationProbeGuard)
        }

        struct ResourceManagerGuard<'a> {
            xlib: &'a xlib::Xlib,
            display: *mut xlib::Display,
            root: xlib::Window,
            atom: xlib::Atom,
            saved: Option<Vec<u8>>,
        }

        impl Drop for ResourceManagerGuard<'_> {
            fn drop(&mut self) {
                unsafe {
                    if let Some(saved) = &self.saved {
                        (self.xlib.XChangeProperty)(
                            self.display,
                            self.root,
                            self.atom,
                            xlib::XA_STRING,
                            8,
                            xlib::PropModeReplace,
                            saved.as_ptr(),
                            saved.len() as i32,
                        );
                    } else {
                        (self.xlib.XDeleteProperty)(self.display, self.root, self.atom);
                    }
                    (self.xlib.XSync)(self.display, xlib::False);
                }
            }
        }

        fn set_test_dpi<'a>(
            xlib: &'a xlib::Xlib,
            display: *mut xlib::Display,
        ) -> ResourceManagerGuard<'a> {
            let root = unsafe { (xlib.XDefaultRootWindow)(display) };
            let atom =
                unsafe { (xlib.XInternAtom)(display, c"RESOURCE_MANAGER".as_ptr(), xlib::False) };
            let mut actual_type = 0;
            let mut format = 0;
            let mut count = 0;
            let mut remaining = 0;
            let mut data = ptr::null_mut();
            assert_eq!(
                unsafe {
                    (xlib.XGetWindowProperty)(
                        display,
                        root,
                        atom,
                        0,
                        1_048_576,
                        xlib::False,
                        xlib::AnyPropertyType as std::os::raw::c_ulong,
                        &mut actual_type,
                        &mut format,
                        &mut count,
                        &mut remaining,
                        &mut data,
                    )
                },
                0
            );
            assert_eq!(remaining, 0);
            let saved = if actual_type == 0 {
                None
            } else {
                assert_eq!(actual_type, xlib::XA_STRING);
                assert_eq!(format, 8);
                Some(if count == 0 {
                    Vec::new()
                } else {
                    unsafe { std::slice::from_raw_parts(data, count as usize) }.to_vec()
                })
            };
            if !data.is_null() {
                unsafe {
                    (xlib.XFree)(data.cast());
                }
            }
            let guard = ResourceManagerGuard {
                xlib,
                display,
                root,
                atom,
                saved,
            };
            let resources = b"Xft.dpi: 192\n";
            unsafe {
                (xlib.XChangeProperty)(
                    display,
                    root,
                    atom,
                    xlib::XA_STRING,
                    8,
                    xlib::PropModeReplace,
                    resources.as_ptr(),
                    resources.len() as i32,
                );
                (xlib.XSync)(display, xlib::False);
            }
            guard
        }

        #[test]
        fn x11_popup_allocation_failures_release_only_popup_resources() {
            if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
                return;
            }
            let _lock = DISPLAY_TEST_LOCK.lock().expect("display test lock");
            let title = b"allocation failure owner";
            let owner =
                unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 320, 240) };
            assert_ne!(owner, 0);
            let (owner_display, owner_window) = regular_handles(owner).expect("real X11 owner");
            let configuration = PopupConfiguration {
                version: 1,
                activate: 1,
                x: 20.0,
                y: 20.0,
                width: 100.0,
                height: 50.0,
                reserved: 0,
            };
            let cases: &[(Option<AllocationFailure>, &str, i32, &[&str])] = &[
                (
                    Some(AllocationFailure::Display),
                    "popup",
                    -1,
                    &["open display"],
                ),
                (
                    Some(AllocationFailure::Window),
                    "popup",
                    -1,
                    &["open display", "create window", "close display"],
                ),
                (
                    Some(AllocationFailure::GraphicsContext),
                    "popup",
                    -1,
                    &[
                        "open display",
                        "create window",
                        "create gc",
                        "destroy window",
                        "close display",
                    ],
                ),
                (
                    Some(AllocationFailure::InputMethod),
                    "popup",
                    UNSUPPORTED,
                    &[
                        "open display",
                        "create window",
                        "create gc",
                        "open im",
                        "free gc",
                        "destroy window",
                        "close display",
                    ],
                ),
                (
                    None,
                    "invalid\0title",
                    -1,
                    &[
                        "open display",
                        "create window",
                        "create gc",
                        "free gc",
                        "destroy window",
                        "close display",
                    ],
                ),
            ];
            for &(failure, title, status, expected_calls) in cases {
                let (xlib, _probe) = allocation_probe(failure);
                assert_eq!(
                    create_x11(owner_display, owner_window, title, configuration, xlib),
                    Err(status),
                    "{failure:?}",
                );
                ALLOCATION_PROBE.with(|probe| {
                    let probe = probe.borrow();
                    let probe = probe.as_ref().unwrap();
                    assert_eq!(probe.failure, None, "one-shot failure must be reached");
                    assert_eq!(probe.calls, expected_calls, "{failure:?}");
                    assert!(!probe.closed_displays.contains(&owner_display));
                    assert!(!probe.destroyed_windows.contains(&owner_window));
                });
                // Poll and query through the real owner connection after cleanup.
                let mut state: WindowState = unsafe { std::mem::zeroed() };
                assert_eq!(unsafe { crate::rpf_window_poll(owner, &mut state) }, 0);
                assert_eq!(state.open, 1);
                assert!(geometry(owner).is_ok());
            }
            // A packet accepted at ABI scale 1 can fail after reading the real
            // server's Xft DPI. No synthetic scale or invalid floating point input.
            let xlib = xlib::Xlib::open().expect("Xlib resource manager");
            let resources = set_test_dpi(&xlib, owner_display);
            let oversized = PopupConfiguration {
                width: 5000.0,
                ..configuration
            };
            assert!(validate(oversized, 1.0).is_ok());
            let (table, probe) = allocation_probe(None);
            assert_eq!(
                create_x11(
                    owner_display,
                    owner_window,
                    "scaled popup",
                    oversized,
                    table
                ),
                Err(-1)
            );
            ALLOCATION_PROBE.with(|probe| {
                let probe = probe.borrow();
                let probe = probe.as_ref().unwrap();
                assert_eq!(probe.calls, ["open display", "close display"]);
                assert!(!probe.closed_displays.contains(&owner_display));
                assert!(probe.destroyed_windows.is_empty());
            });
            drop(probe);
            drop(resources);
            let mut state: WindowState = unsafe { std::mem::zeroed() };
            assert_eq!(unsafe { crate::rpf_window_poll(owner, &mut state) }, 0);
            assert_eq!(state.open, 1);
            assert!(geometry(owner).is_ok());
            assert_eq!(crate::rpf_window_close(owner), 0);
        }

        #[test]
        fn local_geometry_tracks_polled_scale_without_advertising_screen_coordinates() {
            let id = u64::MAX - 1;
            assert!(local_geometry(id).is_none());
            WAYLAND_POPUPS.with(|popups| {
                popups.borrow_mut().insert(
                    id,
                    WaylandPopup {
                        owner: 0,
                        pixels: Vec::new(),
                        geometry: None,
                    },
                );
            });
            assert!(local_geometry(id).is_none());
            for scale in [2, 3, 1] {
                let state = WindowState {
                    width: 100 * scale as u32,
                    height: 40 * scale as u32,
                    mouse_x: 20.0 * scale as f32,
                    mouse_y: 10.0 * scale as f32,
                    left_button: 1,
                    open: 1,
                };
                let state = WAYLAND_POPUPS.with(|popups| {
                    cache_geometry(popups.borrow_mut().get_mut(&id).unwrap(), state, scale)
                });
                let mut packet = local_geometry(id).unwrap();
                assert_eq!(packet.scale, f64::from(scale));
                assert_eq!((packet.client_width, packet.client_height), (100.0, 40.0));
                assert_eq!(f64::from(state.mouse_x) / packet.scale, 20.0);
                assert_eq!(f64::from(state.mouse_y) / packet.scale, 10.0);
                assert_eq!((state.left_button, state.open), (1, 1));
                assert_eq!(
                    unsafe { super::super::rpf_window_geometry(id, 1, 80, &mut packet) },
                    UNSUPPORTED
                );
                assert_eq!(
                    unsafe { super::super::rpf_window_geometry(id, 2, 80, &mut packet) },
                    1
                );
                assert_eq!(packet.version, 2);
                assert_eq!(
                    (
                        packet.client_x,
                        packet.client_y,
                        packet.work_width,
                        packet.work_height
                    ),
                    (0.0, 0.0, 0.0, 0.0)
                );
            }
            WAYLAND_POPUPS.with(|popups| popups.borrow_mut().remove(&id));
            let mut packet: WindowGeometry = unsafe { std::mem::zeroed() };
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(id, 2, 80, &mut packet) },
                -1
            );
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(id, 3, 80, &mut packet) },
                -2
            );
        }

        unsafe fn send_key(
            xlib: &xlib::Xlib,
            display: *mut xlib::Display,
            window: xlib::Window,
            keycode: u32,
            pressed: bool,
            state: u32,
        ) {
            let mut key: xlib::XKeyEvent = unsafe { std::mem::zeroed() };
            key.type_ = if pressed {
                xlib::KeyPress
            } else {
                xlib::KeyRelease
            };
            key.display = display;
            key.window = window;
            key.root = unsafe { (xlib.XDefaultRootWindow)(display) };
            key.same_screen = xlib::True;
            key.keycode = keycode;
            key.state = state;
            let mut event = xlib::XEvent { key };
            assert_ne!(
                unsafe {
                    (xlib.XSendEvent)(
                        display,
                        window,
                        xlib::False,
                        if pressed {
                            xlib::KeyPressMask
                        } else {
                            xlib::KeyReleaseMask
                        },
                        &mut event,
                    )
                },
                0
            );
        }

        fn drain(id: u64) -> Vec<WindowEvent> {
            let _ = poll(id).expect("popup poll");
            let mut packets = Vec::new();
            while let Some(packet) = next_event(id, 0)
                .expect("popup queue")
                .expect("queue capacity")
            {
                packets.push(packet);
            }
            packets
        }

        #[test]
        fn wayland_popup_presents_repositions_nests_and_closes_as_a_subtree() {
            if std::env::var("RPF_NATIVE_WAYLAND_POPUP_INTEGRATION").as_deref() != Ok("1") {
                return;
            }
            let _lock = DISPLAY_TEST_LOCK.lock().expect("display test lock");
            let title = b"Wayland popup owner";
            let owner =
                unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 320, 240) };
            assert_ne!(owner, 0);
            assert_eq!(
                capability(owner),
                2,
                "the opt-in test requires pure Wayland"
            );
            let mut owner_geometry: WindowGeometry = unsafe { std::mem::zeroed() };
            assert!(local_geometry(owner).is_none());
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(owner, 2, 80, &mut owner_geometry) },
                UNSUPPORTED
            );
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(owner, 2, 80, ptr::null_mut()) },
                -1
            );
            let mut owner_state: WindowState = unsafe { std::mem::zeroed() };
            assert_eq!(
                unsafe { crate::rpf_window_poll(owner, &mut owner_state) },
                0
            );
            let expected_scale = std::env::var("RPF_NATIVE_WAYLAND_EXPECTED_SCALE")
                .ok()
                .map(|expected| expected.parse::<f64>().expect("expected scale"));
            // A Wayland toplevel is mapped by its first buffer commit. Its
            // initial scale can remain 1 until the compositor sends output
            // enter/configure events, so present and pump before checking the
            // configured output scale or creating an owned popup.
            let deadline = std::time::Instant::now() + std::time::Duration::from_secs(5);
            loop {
                let owner_frame =
                    vec![0x0017_2532; owner_state.width as usize * owner_state.height as usize];
                assert_eq!(
                    unsafe {
                        crate::rpf_window_present(
                            owner,
                            owner_frame.as_ptr(),
                            owner_frame.len() as u64,
                            owner_state.width,
                            owner_state.height,
                        )
                    },
                    0
                );
                assert_eq!(
                    unsafe { crate::rpf_window_poll(owner, &mut owner_state) },
                    0
                );
                assert_eq!(owner_state.open, 1);
                assert_eq!(
                    unsafe { super::super::rpf_window_geometry(owner, 2, 80, &mut owner_geometry) },
                    1
                );
                if expected_scale.is_none_or(|expected| owner_geometry.scale == expected) {
                    break;
                }
                assert!(
                    std::time::Instant::now() < deadline,
                    "mapped owner did not reach expected scale {:?}; last scale {}",
                    expected_scale,
                    owner_geometry.scale
                );
                std::thread::sleep(std::time::Duration::from_millis(10));
            }
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(owner, 1, 80, &mut owner_geometry) },
                UNSUPPORTED
            );
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(owner, 2, 80, &mut owner_geometry) },
                1
            );
            assert_eq!(owner_geometry.version, 2);
            assert_eq!(crate::rpf_window_is_main_thread(), 1);
            std::thread::spawn(move || {
                // Linux permits native calls on each thread, but window
                // identities belong to the thread that created them.
                assert_eq!(crate::rpf_window_is_main_thread(), 1);
                let mut output = owner_geometry;
                assert_eq!(
                    unsafe { super::super::rpf_window_geometry(owner, 2, 80, &mut output) },
                    -1
                );
                assert_eq!(output.version, owner_geometry.version);
                assert_eq!(output.reserved, owner_geometry.reserved);
                assert_eq!(output.client_x, owner_geometry.client_x);
                assert_eq!(output.client_y, owner_geometry.client_y);
                assert_eq!(output.client_width, owner_geometry.client_width);
                assert_eq!(output.client_height, owner_geometry.client_height);
                assert_eq!(output.work_x, owner_geometry.work_x);
                assert_eq!(output.work_y, owner_geometry.work_y);
                assert_eq!(output.work_width, owner_geometry.work_width);
                assert_eq!(output.work_height, owner_geometry.work_height);
                assert_eq!(output.scale, owner_geometry.scale);
            })
            .join()
            .expect("geometry worker");
            assert!(owner_geometry.scale > 0.0);
            if let Some(expected) = expected_scale {
                assert_eq!(owner_geometry.scale, expected);
            }
            assert_eq!(
                owner_geometry.client_width,
                f64::from(owner_state.width) / owner_geometry.scale
            );
            assert_eq!(
                owner_geometry.client_height,
                f64::from(owner_state.height) / owner_geometry.scale
            );
            assert_eq!(
                (
                    owner_geometry.client_x,
                    owner_geometry.client_y,
                    owner_geometry.work_x,
                    owner_geometry.work_y,
                    owner_geometry.work_width,
                    owner_geometry.work_height
                ),
                (0.0, 0.0, 0.0, 0.0, 0.0, 0.0)
            );
            let packet = PopupConfiguration {
                version: 1,
                activate: 0,
                x: 40.0,
                y: 50.0,
                width: 64.0,
                height: 32.0,
                reserved: 0,
            };
            let id = create(owner, "Wayland popup", packet).expect("xdg_popup creation");
            let activating_packet = PopupConfiguration {
                activate: 1,
                ..packet
            };
            assert_eq!(
                create(
                    owner,
                    "Unsupported activated Wayland popup",
                    activating_packet
                ),
                Err(UNSUPPORTED)
            );
            assert_eq!(
                create(
                    id,
                    "Unsupported activated nested Wayland popup",
                    activating_packet
                ),
                Err(UNSUPPORTED)
            );
            assert_eq!(
                unsafe { crate::rpf_window_poll(owner, &mut owner_state) },
                0
            );
            assert_eq!(owner_state.open, 1);
            assert!(matches!(geometry(id), Err(UNSUPPORTED)));
            assert_eq!(active(id), Some(true));
            let state = poll(id).expect("Wayland popup state");
            let metrics = local_geometry(id).expect("polled popup geometry");
            assert_eq!(
                (metrics.client_width, metrics.client_height, state.open),
                (64.0, 32.0, 1)
            );
            assert_eq!(f64::from(state.width), 64.0 * metrics.scale);
            let frame = vec![0x0043_b5cc; state.width as usize * state.height as usize];
            assert_eq!(present(id, &frame, state.width, state.height), Some(0));

            let moved = PopupConfiguration {
                x: 80.0,
                y: 70.0,
                ..packet
            };
            assert_eq!(configure(id, moved), 0);
            assert_eq!(poll(id).expect("repositioned popup").open, 1);

            let child_packet = PopupConfiguration {
                x: 8.0,
                y: 8.0,
                width: 24.0,
                height: 16.0,
                ..packet
            };
            let child = create(id, "Nested Wayland popup", child_packet)
                .expect("nested xdg_popup creation");
            let child_state = poll(child).expect("nested Wayland popup state");
            let child_frame =
                vec![0x0017_2532; child_state.width as usize * child_state.height as usize];
            assert_eq!(
                present(child, &child_frame, child_state.width, child_state.height),
                Some(0)
            );

            let moved_with_child = PopupConfiguration {
                x: 96.0,
                y: 84.0,
                ..packet
            };
            assert_eq!(configure(id, moved_with_child), 0);
            assert_eq!(poll(id).expect("rebuilt parent popup").open, 1);
            assert_eq!(poll(child).expect("rebuilt nested popup").open, 1);

            assert!(close(id));
            assert!(
                poll(child).is_none(),
                "closing a popup must invalidate its descendants"
            );
            assert_eq!(crate::rpf_window_close(owner), 0);
        }

        struct KeyboardMappingGuard<'a> {
            xlib: &'a xlib::Xlib,
            display: *mut xlib::Display,
            keycode: i32,
            symbols: Vec<std::os::raw::c_ulong>,
        }

        impl Drop for KeyboardMappingGuard<'_> {
            fn drop(&mut self) {
                unsafe {
                    (self.xlib.XChangeKeyboardMapping)(
                        self.display,
                        self.keycode,
                        self.symbols.len() as i32,
                        self.symbols.as_mut_ptr(),
                        1,
                    );
                    (self.xlib.XSync)(self.display, xlib::False);
                }
            }
        }

        #[test]
        fn x11_popup_activated_key_text_and_modifier_transitions() {
            if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
                return;
            }
            let _lock = DISPLAY_TEST_LOCK.lock().expect("display test lock");
            let title = b"activated popup owner";
            let owner =
                unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 320, 240) };
            assert_ne!(owner, 0);
            let configuration = PopupConfiguration {
                version: 1,
                activate: 1,
                x: 20.0,
                y: 20.0,
                width: 100.0,
                height: 50.0,
                reserved: 0,
            };
            let id = create(owner, "activated popup", configuration)
                .expect("activated popup with XIM text support");
            assert_eq!(active(id), Some(true));
            let (display, window) = handles(id).expect("popup handles");
            let xlib = xlib::Xlib::open().expect("Xlib");
            let shift = unsafe { (xlib.XKeysymToKeycode)(display, 0xffe1) };
            let letter = unsafe { (xlib.XKeysymToKeycode)(display, 0x61) };
            assert_ne!(shift, 0);
            assert_ne!(letter, 0);
            unsafe {
                send_key(&xlib, display, window, shift.into(), true, 0);
                send_key(&xlib, display, window, letter.into(), true, xlib::ShiftMask);
                send_key(
                    &xlib,
                    display,
                    window,
                    letter.into(),
                    false,
                    xlib::ShiftMask,
                );
                send_key(&xlib, display, window, shift.into(), false, xlib::ShiftMask);
                send_key(&xlib, display, window, letter.into(), true, 0);
                send_key(&xlib, display, window, letter.into(), false, 0);
                (xlib.XSync)(display, xlib::False);
            }
            let packets = drain(id);
            let keys: Vec<_> = packets
                .iter()
                .filter(|packet| packet.category == 1 && packet.kind != 3)
                .map(|packet| (packet.key, packet.kind, packet.modifiers))
                .collect();
            assert_eq!(
                keys,
                [
                    (49, 1, 4),
                    (13, 1, 4),
                    (13, 2, 4),
                    (49, 2, 0),
                    (13, 1, 0),
                    (13, 2, 0)
                ]
            );
            let text: Vec<_> = packets
                .iter()
                .filter(|packet| packet.category == 1 && packet.kind == 3)
                .map(|packet| packet.scalar)
                .collect();
            assert_eq!(text, ['A' as u32, 'a' as u32]);

            // Temporarily map one key to a Latin-1 Unicode keysym. This exercises
            // the real XIM UTF-8 conversion rather than constructing ABI text packets.
            let mut minimum = 0;
            let mut maximum = 0;
            unsafe {
                (xlib.XDisplayKeycodes)(display, &mut minimum, &mut maximum);
            }
            let mut symbol_count = 0;
            let saved =
                unsafe { (xlib.XGetKeyboardMapping)(display, maximum as u8, 1, &mut symbol_count) };
            assert!(!saved.is_null());
            assert!(symbol_count > 0);
            let symbols =
                unsafe { std::slice::from_raw_parts(saved, symbol_count as usize) }.to_vec();
            unsafe {
                (xlib.XFree)(saved.cast());
            }
            let _mapping = KeyboardMappingGuard {
                xlib: &xlib,
                display,
                keycode: maximum,
                symbols,
            };
            let mut replacement = vec![0; symbol_count as usize];
            replacement[0] = 0xe9;
            unsafe {
                (xlib.XChangeKeyboardMapping)(
                    display,
                    maximum,
                    symbol_count,
                    replacement.as_mut_ptr(),
                    1,
                );
                (xlib.XSync)(display, xlib::False);
            }
            let _ = drain(id);
            unsafe {
                send_key(&xlib, display, window, maximum as u32, true, 0);
                send_key(&xlib, display, window, maximum as u32, false, 0);
                (xlib.XSync)(display, xlib::False);
            }
            let packets = drain(id);
            assert!(
                packets.iter().any(|packet| packet.category == 1
                    && packet.kind == 3
                    && packet.scalar == 'é' as u32),
                "XIM must emit a valid Unicode scalar for the mapped key"
            );
            // Restore the mapping before the popup closes its display connection.
            drop(_mapping);
            assert!(close(id));
            assert_eq!(crate::rpf_window_close(owner), 0);
        }

        #[test]
        fn x11_popup_preserves_focus_places_presents_repositions_and_invalidates() {
            // Root validation runs this under Xvfb with the explicit opt-in. A
            // headless default cargo test must never silently require a display.
            if std::env::var("RPF_NATIVE_POPUP_INTEGRATION").as_deref() != Ok("1") {
                return;
            }
            let _lock = DISPLAY_TEST_LOCK.lock().expect("display test lock");
            let title = b"popup owner";
            let owner =
                unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 320, 240) };
            assert_ne!(owner, 0);
            let (display, window) = regular_handles(owner).expect("X11 owner");
            assert!(local_geometry(owner).is_none());
            let expected_geometry = geometry(owner).expect("absolute X11 owner geometry");
            let mut owner_geometry: WindowGeometry = unsafe { std::mem::zeroed() };
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(owner, 2, 80, &mut owner_geometry) },
                0
            );
            assert_eq!(owner_geometry.version, 2);
            assert_eq!(owner_geometry.client_x, expected_geometry.client_x);
            assert_eq!(owner_geometry.client_y, expected_geometry.client_y);
            assert_eq!(owner_geometry.client_width, expected_geometry.client_width);
            assert_eq!(
                owner_geometry.client_height,
                expected_geometry.client_height
            );
            assert_eq!(owner_geometry.scale, expected_geometry.scale);
            let xlib = xlib::Xlib::open().expect("Xlib");
            unsafe {
                (xlib.XSetInputFocus)(display, window, xlib::RevertToParent, xlib::CurrentTime);
                (xlib.XSync)(display, xlib::False);
            }
            let packet = PopupConfiguration {
                version: 1,
                activate: 0,
                x: 40.25,
                y: 50.5,
                width: 64.25,
                height: 32.25,
                reserved: 0,
            };
            let id = create(owner, "popup", packet).expect("popup creation");
            let current = geometry(id).expect("popup geometry");
            let mut version_two = current;
            assert_eq!(
                unsafe { super::super::rpf_window_geometry(id, 2, 80, &mut version_two) },
                0
            );
            assert_eq!(version_two.version, 2);
            assert_eq!(version_two.scale, current.scale);
            assert_eq!(
                (version_two.client_x, version_two.client_y),
                (current.client_x, current.client_y)
            );
            let expected = validate(packet, current.scale).expect("scaled rectangle");
            assert_eq!(
                (current.client_x * current.scale).round() as i32,
                expected.0
            );
            assert_eq!(
                (current.client_y * current.scale).round() as i32,
                expected.1
            );
            assert_eq!(
                (current.client_width * current.scale).round() as u32,
                expected.2
            );
            assert_eq!(
                (current.client_height * current.scale).round() as u32,
                expected.3
            );
            let mut focus = 0;
            let mut revert = 0;
            unsafe {
                (xlib.XGetInputFocus)(display, &mut focus, &mut revert);
            }
            assert_eq!(
                focus, window,
                "nonactivating creation must preserve the owner focus"
            );
            let (popup_display, popup_window) = handles(id).expect("popup handles");
            let mut attributes: xlib::XWindowAttributes = unsafe { std::mem::zeroed() };
            unsafe {
                (xlib.XGetWindowAttributes)(popup_display, popup_window, &mut attributes);
            }
            assert_eq!(attributes.override_redirect, xlib::True);
            assert_eq!(attributes.border_width, 0);
            let frame = vec![0x0012_3456; expected.2 as usize * expected.3 as usize];
            assert_eq!(present(id, &frame, expected.2, expected.3), Some(0));
            unsafe {
                (xlib.XSync)(popup_display, xlib::False);
            }
            let image = unsafe {
                (xlib.XGetImage)(popup_display, popup_window, 0, 0, 1, 1, !0, xlib::ZPixmap)
            };
            assert!(!image.is_null());
            assert_eq!(unsafe { (xlib.XGetPixel)(image, 0, 0) }, 0x0012_3456);
            unsafe {
                (xlib.XDestroyImage)(image);
            }
            let moved = PopupConfiguration {
                x: 100.5,
                y: 80.25,
                ..packet
            };
            assert_eq!(configure(id, moved), 0);
            let current = geometry(id).expect("repositioned geometry");
            assert_eq!(
                (current.client_x * current.scale).round() as i32,
                (moved.x * current.scale).round() as i32
            );
            // Regular windows must preserve real outside coordinates for an
            // ongoing captured drag instead of replacing them with a leave sentinel.
            let mut state: WindowState = unsafe { std::mem::zeroed() };
            unsafe {
                (xlib.XWarpPointer)(display, 0, window, 0, 0, 0, 0, 10, 10);
                (xlib.XSync)(display, xlib::False);
                assert_eq!(crate::rpf_window_poll(owner, &mut state), 0);
                (xlib.XWarpPointer)(display, 0, window, 0, 0, 0, 0, 330, 10);
                (xlib.XSync)(display, xlib::False);
                assert_eq!(crate::rpf_window_poll(owner, &mut state), 0);
            }
            let mut pointer_exit = false;
            let mut outside_motion = None;
            let mut event = WindowEvent::default();
            while unsafe { crate::rpf_window_next_event(owner, 1, 48, &mut event) } == 1 {
                if event.category == 2 && event.kind == 6 {
                    pointer_exit = true;
                }
                if event.category == 2 && event.kind == 3 {
                    outside_motion = Some((event.x, event.y));
                }
            }
            assert!(pointer_exit);
            assert_eq!(outside_motion, Some((330.0, 10.0)));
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
    }
}

#[cfg(target_os = "windows")]
#[path = "popup/windows.rs"]
mod platform;

#[cfg(target_os = "macos")]
#[path = "popup/macos.rs"]
mod platform;

#[cfg(not(any(target_os = "linux", target_os = "windows", target_os = "macos")))]
mod platform {
    use super::*;
    pub fn geometry(id: u64) -> Result<WindowGeometry, i32> {
        WINDOWS.with(|windows| {
            if windows.borrow().contains_key(&id) {
                Err(UNSUPPORTED)
            } else {
                Err(-1)
            }
        })
    }
    pub fn create(
        _owner: u64,
        _title: &str,
        _configuration: PopupConfiguration,
    ) -> Result<u64, i32> {
        Err(UNSUPPORTED)
    }
    pub fn configure(_id: u64, _configuration: PopupConfiguration) -> i32 {
        UNSUPPORTED
    }
    pub fn active(_id: u64) -> Option<bool> {
        None
    }
    pub fn close(_id: u64) -> bool {
        false
    }
    pub fn topmost(_id: u64, _topmost: bool) -> Option<i32> {
        None
    }
    pub fn poll(_id: u64) -> Option<WindowState> {
        None
    }
    pub fn next_event(_id: u64, _category: u32) -> Option<Result<Option<WindowEvent>, i32>> {
        None
    }
    pub fn present(_id: u64, _pixels: &[u32], _width: u32, _height: u32) -> Option<i32> {
        None
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    fn configuration() -> PopupConfiguration {
        PopupConfiguration {
            version: 1,
            activate: 0,
            x: -12.5,
            y: 25.25,
            width: 123.25,
            height: 20.1,
            reserved: 0,
        }
    }
    #[test]
    fn fixed_width_packets_and_fractional_pixel_conversion() {
        assert_eq!(std::mem::size_of::<PopupConfiguration>(), 48);
        assert_eq!(std::mem::size_of::<WindowGeometry>(), 80);
        assert_eq!(validate(configuration(), 2.0), Ok((-25, 51, 247, 41)));
    }
    #[test]
    fn rejects_invalid_packets_before_allocating() {
        for value in [
            f64::NAN,
            f64::INFINITY,
            f64::NEG_INFINITY,
            i32::MAX as f64 + 1.0,
        ] {
            let mut packet = configuration();
            packet.x = value;
            assert_eq!(validate(packet, 1.0), Err(-1));
        }
        for value in [0.0, -1.0, f64::NAN, 8192.1] {
            let mut packet = configuration();
            packet.width = value;
            assert_eq!(validate(packet, 1.0), Err(-1));
        }
        let mut packet = configuration();
        packet.reserved = 1;
        assert_eq!(validate(packet, 1.0), Err(-2));
        packet = configuration();
        packet.activate = 2;
        assert_eq!(validate(packet, 1.0), Err(-2));
        assert_eq!(validate(configuration(), 0.0), Err(-1));
    }

    #[test]
    fn abi_guards_preserve_destination_on_failure() {
        let mut handle = 1234;
        let packet = configuration();
        let mut output = WindowGeometry {
            version: 99,
            reserved: 0,
            client_x: 1.0,
            client_y: 2.0,
            client_width: 3.0,
            client_height: 4.0,
            work_x: 5.0,
            work_y: 6.0,
            work_width: 7.0,
            work_height: 8.0,
            scale: 9.0,
        };
        assert_eq!(
            unsafe {
                rpf_window_create_popup(u64::MAX, std::ptr::null(), 0, 2, 48, &packet, &mut handle)
            },
            -2
        );
        assert_eq!(handle, 1234);
        assert_eq!(
            unsafe { rpf_window_geometry(u64::MAX, 1, 79, &mut output) },
            -2
        );
        assert_eq!(output.version, 99);
        assert_eq!(
            unsafe { rpf_window_geometry(u64::MAX, 1, 80, &mut output) },
            -1
        );
        assert_eq!(output.version, 99);
        assert_eq!(
            unsafe { rpf_window_geometry(u64::MAX, 1, 80, std::ptr::null_mut()) },
            -1
        );
        #[repr(align(8))]
        struct AlignedGeometryBytes([u8; std::mem::size_of::<WindowGeometry>() + 1]);
        let mut storage = AlignedGeometryBytes([0xa5; std::mem::size_of::<WindowGeometry>() + 1]);
        let original = storage.0;
        let alignment = std::mem::align_of::<WindowGeometry>();
        let base = storage.0.as_mut_ptr();
        assert_eq!(base as usize % alignment, 0);
        let misaligned_output = base.wrapping_add(1).cast::<WindowGeometry>();
        assert!(!misaligned_output.is_null());
        assert_ne!(misaligned_output as usize % alignment, 0);
        assert_eq!(
            unsafe { rpf_window_geometry(u64::MAX, 1, 80, misaligned_output) },
            -1
        );
        assert_eq!(storage.0, original);
        assert_eq!(
            unsafe { rpf_window_configure_popup(u64::MAX, 1, 48, std::ptr::null()) },
            -1
        );
    }
}
