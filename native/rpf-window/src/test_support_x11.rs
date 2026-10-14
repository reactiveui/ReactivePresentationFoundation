//! Test-only native capture probe. Events enter through X11, never through EventQueue.
use crate::{WindowState, events::WindowEvent};
use raw_window_handle::{HasDisplayHandle, HasWindowHandle, RawDisplayHandle, RawWindowHandle};
use x11_dl::{xlib, xtest};

struct OwnedWindow(u64);
impl Drop for OwnedWindow {
    fn drop(&mut self) {
        crate::rpf_window_close(self.0);
    }
}

fn drain(id: u64) -> Result<Vec<WindowEvent>, i32> {
    let mut result = Vec::new();
    loop {
        let mut event = WindowEvent::default();
        match unsafe {
            crate::rpf_window_next_event(
                id,
                1,
                std::mem::size_of::<WindowEvent>() as u32,
                &mut event,
            )
        } {
            1 => result.push(event),
            0 => return Ok(result),
            status => return Err(status),
        }
    }
}

fn capture(pointer_before_text: bool) -> Result<Vec<WindowEvent>, i32> {
    if std::env::var("RPF_ISOLATED_X11_CAPTURE").as_deref() != Ok("1") {
        return Err(-4);
    }
    let title = format!(
        "RPF native capture {} {}",
        std::process::id(),
        crate::NEXT_HANDLE.load(std::sync::atomic::Ordering::Relaxed)
    );
    let id = unsafe { crate::rpf_window_create(title.as_ptr(), title.len() as u32, 160, 100) };
    if id == 0 {
        return Err(-4);
    }
    let owned = OwnedWindow(id);
    let (display, window) = crate::WINDOWS.with(|windows| {
        let windows = windows.borrow();
        let host = windows.get(&id).ok_or(-1)?;
        match (
            host.window.display_handle().map_err(|_| -4)?.as_raw(),
            host.window.window_handle().map_err(|_| -4)?.as_raw(),
        ) {
            (RawDisplayHandle::Xlib(display), RawWindowHandle::Xlib(window)) => Ok((
                display.display.ok_or(-4)?.as_ptr().cast::<xlib::Display>(),
                window.window,
            )),
            _ => Err(-4),
        }
    })?;
    let xlib = xlib::Xlib::open().map_err(|_| -4)?;
    // The window manager maps new clients asynchronously. Focus is legal only
    // after the owned client becomes viewable; this readiness precedes input.
    let deadline = std::time::Instant::now() + std::time::Duration::from_secs(2);
    loop {
        let mut attributes: xlib::XWindowAttributes = unsafe { std::mem::zeroed() };
        if unsafe { (xlib.XGetWindowAttributes)(display, window, &mut attributes) } == 0 {
            return Err(-1);
        }
        if attributes.map_state == xlib::IsViewable {
            break;
        }
        if std::time::Instant::now() >= deadline {
            return Err(-5);
        }
        std::thread::sleep(std::time::Duration::from_millis(10));
    }
    unsafe {
        (xlib.XSetInputFocus)(display, window, xlib::RevertToParent, xlib::CurrentTime);
        (xlib.XSync)(display, xlib::False);
    }
    let mut state = WindowState {
        width: 0,
        height: 0,
        mouse_x: 0.0,
        mouse_y: 0.0,
        left_button: 0,
        open: 0,
    };
    if unsafe { crate::rpf_window_poll(id, &mut state) } != 0 {
        return Err(-1);
    }
    drain(id)?;
    let root = unsafe { (xlib.XDefaultRootWindow)(display) };
    let keycode = unsafe { (xlib.XKeysymToKeycode)(display, 'x' as _) } as u32;
    if keycode == 0 {
        return Err(-4);
    }
    let xtest = xtest::Xf86vmode::open().map_err(|_| -4)?;
    let (mut x, mut y, mut child) = (0, 0, 0);
    if unsafe {
        (xlib.XTranslateCoordinates)(display, window, root, 20, 20, &mut x, &mut y, &mut child)
    } == 0 {
        return Err(-2);
    }
    if unsafe { (xtest.XTestFakeMotionEvent)(display, -1, x, y, 0) } == 0 {
        return Err(-2);
    }
    let pointer = || -> Result<(), i32> {
        for pressed in [true, false] {
            if unsafe { (xtest.XTestFakeButtonEvent)(display, 1, i32::from(pressed), 0) } == 0 {
                return Err(-2);
            }
        }
        Ok(())
    };
    let keyboard = || -> Result<(), i32> {
        for pressed in [true, false] {
            if unsafe { (xtest.XTestFakeKeyEvent)(display, keycode, i32::from(pressed), 0) } == 0 {
                return Err(-2);
            }
        }
        Ok(())
    };
    if pointer_before_text {
        pointer()?;
        keyboard()?;
    } else {
        keyboard()?;
        pointer()?;
    }
    unsafe {
        (xlib.XSync)(display, xlib::False);
    }
    // Exactly one pump after both transitions and text have reached the server.
    if unsafe { crate::rpf_window_poll(id, &mut state) } != 0 {
        return Err(-1);
    }
    let events = drain(id)?;
    drop(owned);
    Ok(events)
}

/// Sends a rapid native X11 click and native 'x' key in the requested order,
/// then captures one production pump. Returns -4 without a supported X11 display.
///
/// # Safety
/// `output` must address `capacity` aligned writable WindowEvents.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_test_capture_x11_input(
    pointer_before_text: u32,
    output: *mut WindowEvent,
    capacity: u32,
) -> i32 {
    if pointer_before_text > 1 || capacity > 8192 || (capacity != 0 && output.is_null()) {
        return -1;
    }
    match capture(pointer_before_text != 0) {
        Ok(events) => {
            if events.len() > capacity as usize {
                return -2;
            }
            for (index, event) in events.iter().enumerate() {
                unsafe {
                    output.add(index).write(*event);
                }
            }
            events.len() as i32
        }
        Err(status) => status,
    }
}
