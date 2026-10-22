//! Unix framebuffer host composed from winit dispatch and a softbuffer surface.
//! Linux shares one OS event loop; caller-owned handles remain thread-affine.
//! macOS keeps its event loop on the process main thread.
#[cfg(target_os = "linux")]
#[path = "unix_window_linux.rs"]
mod linux_worker;
use crate::{
    InputEvent, PointerEvent, WheelEvent,
    events::EventQueueRef,
    wheel::{WheelUnit, normalize_wheel_delta},
};
#[cfg(not(target_os = "linux"))]
pub(crate) use LocalWindow as Window;
#[cfg(target_os = "linux")]
pub(crate) use linux_worker::{
    Window, active_wayland_popup, clear_wayland_clipboard, close_wayland_popup,
    close_wayland_popup_owner, configure_wayland_popup, create_nested_wayland_popup,
    create_wayland_popup, get_wayland_clipboard, next_wayland_popup_event, poll_wayland_popup,
    present_wayland_popup, set_wayland_clipboard, system_scale,
};
use minifb::{MouseButton, MouseMode, WindowOptions};
use raw_window_handle::{
    DisplayHandle, HandleError, HasDisplayHandle, HasWindowHandle, WindowHandle,
};
use std::{
    cell::RefCell,
    collections::{HashMap, HashSet},
    num::NonZeroU32,
    rc::{Rc, Weak},
    time::Duration,
};
use winit::{
    application::ApplicationHandler,
    dpi::PhysicalSize,
    event::{ElementState, Ime, MouseScrollDelta, WindowEvent},
    event_loop::{ActiveEventLoop, EventLoop},
    keyboard::{KeyCode, PhysicalKey},
    platform::pump_events::EventLoopExtPumpEvents,
    window::{Window as NativeWindow, WindowAttributes, WindowId, WindowLevel},
};

struct State {
    events: Option<EventQueueRef>,
    mouse: Option<(f32, f32)>,
    buttons: [bool; 3],
    modifiers: u32,
    held: HashSet<u32>,
    wheel: (f64, f64),
    focused: bool,
    open: bool,
    ime_composing: bool,
    rendering: Weak<RefCell<Rendering>>,
}

impl State {
    fn new() -> Self {
        Self {
            events: None,
            mouse: None,
            buttons: [false; 3],
            modifiers: 0,
            held: HashSet::new(),
            wheel: (0.0, 0.0),
            focused: false,
            open: true,
            ime_composing: false,
            rendering: Weak::new(),
        }
    }

    fn push(&self, event: crate::events::WindowEvent) {
        if let Some(queue) = &self.events {
            queue.borrow_mut().push(event);
        }
    }

    fn pointer(&self, kind: i32, button: u32) {
        let (x, y) = self.mouse.unwrap_or((-1.0, -1.0));
        self.push(PointerEvent { kind, x, y, button }.into());
    }

    fn text(&self, text: &str) {
        for scalar in text.chars().filter(|value| !value.is_control()) {
            self.push(
                InputEvent {
                    version: 1,
                    kind: 3,
                    key: 0,
                    scalar: scalar as u32,
                    modifiers: self.modifiers,
                    repeat: 0,
                }
                .into(),
            );
        }
    }

    fn cancel(&mut self) {
        // A leave packet clears managed capture, avoiding a stuck drag on focus loss.
        self.pointer(6, 0);
        self.buttons = [false; 3];
    }

    fn dispatch(&mut self, event: WindowEvent) {
        match event {
            WindowEvent::CursorMoved { position, .. } => {
                self.mouse = Some((position.x as f32, position.y as f32));
                self.pointer(3, 0);
            }
            WindowEvent::CursorLeft { .. } => self.pointer(6, 0),
            WindowEvent::MouseInput { state, button, .. } => {
                let index = match button {
                    winit::event::MouseButton::Left => 0,
                    winit::event::MouseButton::Right => 1,
                    winit::event::MouseButton::Middle => 2,
                    _ => return,
                };
                let down = state == ElementState::Pressed;
                self.buttons[index] = down;
                self.pointer(if down { 4 } else { 5 }, index as u32 + 1);
            }
            WindowEvent::MouseWheel { delta, .. } => {
                // winit normalizes positive vertical values toward the user on all backends.
                let (unit, x, y) = match delta {
                    MouseScrollDelta::LineDelta(x, y) => {
                        (WheelUnit::Lines, f64::from(x), f64::from(y))
                    }
                    MouseScrollDelta::PixelDelta(value) => (WheelUnit::Pixels, value.x, value.y),
                };
                let Some(((horizontal, vertical), remainder)) =
                    normalize_wheel_delta(unit, x, y, self.wheel)
                else {
                    return;
                };
                self.wheel = remainder;
                if horizontal != 0 || vertical != 0 {
                    let (x, y) = self.mouse.unwrap_or((-1.0, -1.0));
                    self.push(
                        WheelEvent {
                            version: 1,
                            x,
                            y,
                            horizontal,
                            vertical,
                            modifiers: self.modifiers,
                        }
                        .into(),
                    );
                }
            }
            WindowEvent::ModifiersChanged(value) => {
                let value = value.state();
                self.modifiers = u32::from(value.alt_key())
                    | (u32::from(value.control_key()) << 1)
                    | (u32::from(value.shift_key()) << 2)
                    | (u32::from(value.super_key()) << 3);
            }
            WindowEvent::KeyboardInput { event, .. } => {
                let down = event.state == ElementState::Pressed;
                let code = match event.physical_key {
                    PhysicalKey::Code(value) => key_code(value),
                    _ => 0,
                };
                // Modifier key packets include their own transition, even when the
                // separate ModifiersChanged notification arrives after the key.
                let flag = match code {
                    49 | 50 => 4,
                    51 | 52 => 2,
                    53 | 54 => 1,
                    55 | 56 => 8,
                    _ => 0,
                };
                if down {
                    self.held.insert(code);
                } else {
                    self.held.remove(&code);
                }
                if flag != 0 {
                    let first = if code % 2 == 0 { code - 1 } else { code };
                    if self.held.contains(&first) || self.held.contains(&(first + 1)) {
                        self.modifiers |= flag;
                    } else {
                        self.modifiers &= !flag;
                    }
                }
                if code != 0 {
                    self.push(
                        InputEvent {
                            version: 1,
                            kind: if down { 1 } else { 2 },
                            key: code,
                            scalar: 0,
                            modifiers: self.modifiers,
                            repeat: u32::from(event.repeat),
                        }
                        .into(),
                    );
                }
                // IME commits have their own ordered event; never double-deliver
                // their text through the ordinary key event's text field.
                if down
                    && !self.ime_composing
                    && let Some(text) = event.text
                {
                    self.text(&text);
                }
            }
            WindowEvent::Ime(Ime::Preedit(text, _)) => self.ime_composing = !text.is_empty(),
            WindowEvent::Ime(Ime::Disabled) => self.ime_composing = false,
            WindowEvent::Ime(Ime::Commit(text)) => {
                self.text(&text);
                self.ime_composing = false;
            }
            WindowEvent::Focused(focused) => {
                self.focused = focused;
                if !focused {
                    self.cancel();
                    self.modifiers = 0;
                    self.held.clear();
                    self.ime_composing = false;
                }
            }
            WindowEvent::CloseRequested | WindowEvent::Destroyed => {
                self.cancel();
                self.open = false;
            }
            WindowEvent::RedrawRequested => {
                // AppKit requires drawing to finish before its drawRect callback
                // returns; repaint the last managed CPU frame synchronously.
                if let Some(rendering) = self.rendering.upgrade() {
                    let _ = rendering.borrow_mut().present();
                }
            }
            _ => {}
        }
    }
}

fn key_code(key: KeyCode) -> u32 {
    match key {
        KeyCode::Backspace => 1,
        KeyCode::Tab => 2,
        KeyCode::Enter | KeyCode::NumpadEnter => 3,
        KeyCode::Escape => 4,
        KeyCode::Space => 5,
        KeyCode::Delete => 6,
        KeyCode::ArrowLeft => 7,
        KeyCode::ArrowRight => 8,
        KeyCode::ArrowUp => 9,
        KeyCode::ArrowDown => 10,
        KeyCode::Home => 11,
        KeyCode::End => 12,
        KeyCode::KeyA => 13,
        KeyCode::KeyB => 14,
        KeyCode::KeyC => 15,
        KeyCode::KeyD => 16,
        KeyCode::KeyE => 17,
        KeyCode::KeyF => 18,
        KeyCode::KeyG => 19,
        KeyCode::KeyH => 20,
        KeyCode::KeyI => 21,
        KeyCode::KeyJ => 22,
        KeyCode::KeyK => 23,
        KeyCode::KeyL => 24,
        KeyCode::KeyM => 25,
        KeyCode::KeyN => 26,
        KeyCode::KeyO => 27,
        KeyCode::KeyP => 28,
        KeyCode::KeyQ => 29,
        KeyCode::KeyR => 30,
        KeyCode::KeyS => 31,
        KeyCode::KeyT => 32,
        KeyCode::KeyU => 33,
        KeyCode::KeyV => 34,
        KeyCode::KeyW => 35,
        KeyCode::KeyX => 36,
        KeyCode::KeyY => 37,
        KeyCode::KeyZ => 38,
        KeyCode::Digit0 => 39,
        KeyCode::Digit1 => 40,
        KeyCode::Digit2 => 41,
        KeyCode::Digit3 => 42,
        KeyCode::Digit4 => 43,
        KeyCode::Digit5 => 44,
        KeyCode::Digit6 => 45,
        KeyCode::Digit7 => 46,
        KeyCode::Digit8 => 47,
        KeyCode::Digit9 => 48,
        KeyCode::ShiftLeft => 49,
        KeyCode::ShiftRight => 50,
        KeyCode::ControlLeft => 51,
        KeyCode::ControlRight => 52,
        KeyCode::AltLeft => 53,
        KeyCode::AltRight => 54,
        KeyCode::SuperLeft => 55,
        KeyCode::SuperRight => 56,
        _ => 0,
    }
}

struct Creation {
    attributes: WindowAttributes,
    state: Rc<RefCell<State>>,
    result: Option<Result<Rc<NativeWindow>, String>>,
}
#[derive(Default)]
struct Handler {
    windows: HashMap<WindowId, Weak<RefCell<State>>>,
    creation: Option<Creation>,
    #[cfg(target_os = "linux")]
    system_scale: Option<f64>,
}

impl Handler {
    #[cfg(target_os = "linux")]
    fn sample_system_scale(&mut self, event_loop: &ActiveEventLoop) {
        if self.system_scale.is_some() {
            return;
        }
        // Wayland has no primary monitor, so use the first compositor monitor.
        let scale = event_loop
            .primary_monitor()
            .or_else(|| event_loop.available_monitors().next())
            .map(|monitor| monitor.scale_factor());
        self.system_scale = scale.filter(|scale| super::valid_system_scale(*scale));
    }

    fn create_pending(&mut self, event_loop: &ActiveEventLoop) {
        if let Some(creation) = self.creation.as_mut()
            && creation.result.is_none()
        {
            creation.result = Some(
                event_loop
                    .create_window(creation.attributes.clone())
                    .map(|window| {
                        window.set_ime_allowed(true);
                        let window = Rc::new(window);
                        self.windows
                            .insert(window.id(), Rc::downgrade(&creation.state));
                        window
                    })
                    .map_err(|error| error.to_string()),
            );
        }
    }
}

// Probe transport availability before winit consumes its process-wide one-loop
// allowance. A headless DPI query must not spend that allowance on a failed build.
#[cfg(target_os = "linux")]
fn check_system_display_connection() -> Result<(), String> {
    if std::env::var_os("DISPLAY").is_some_and(|value| !value.is_empty()) {
        let xlib = x11_dl::xlib::Xlib::open().map_err(|error| error.to_string())?;
        // The Linux worker initialized Xlib threading before accepting commands.
        let display = unsafe { (xlib.XOpenDisplay)(std::ptr::null()) };
        if display.is_null() {
            return Err("X11 system display is unavailable".to_owned());
        }
        unsafe { (xlib.XCloseDisplay)(display) };
        return Ok(());
    }
    // An inherited Wayland descriptor belongs to the actual event loop. Do not
    // consume or close it while probing; winit validates it when taking ownership.
    if std::env::var_os("WAYLAND_SOCKET").is_some() {
        return Ok(());
    }
    let name = std::env::var_os("WAYLAND_DISPLAY")
        .map(std::path::PathBuf::from)
        .ok_or_else(|| "Wayland system display is unavailable".to_owned())?;
    let path = if name.is_absolute() {
        name
    } else {
        let directory = std::env::var_os("XDG_RUNTIME_DIR")
            .map(std::path::PathBuf::from)
            .filter(|path| path.is_absolute())
            .ok_or_else(|| "Wayland runtime directory is unavailable".to_owned())?;
        directory.join(name)
    };
    // Closing a temporary transport does not claim the application's inherited
    // descriptor or initialize a second Wayland event loop.
    std::os::unix::net::UnixStream::connect(path)
        .map(drop)
        .map_err(|error| error.to_string())
}

impl ApplicationHandler for Handler {
    fn resumed(&mut self, event_loop: &ActiveEventLoop) {
        #[cfg(target_os = "linux")]
        self.sample_system_scale(event_loop);
        self.create_pending(event_loop);
    }
    fn about_to_wait(&mut self, event_loop: &ActiveEventLoop) {
        #[cfg(target_os = "linux")]
        self.sample_system_scale(event_loop);
        self.windows.retain(|_, state| state.strong_count() != 0);
        self.create_pending(event_loop);
    }
    fn window_event(&mut self, _: &ActiveEventLoop, id: WindowId, event: WindowEvent) {
        if let Some(state) = self.windows.get(&id).and_then(Weak::upgrade) {
            state.borrow_mut().dispatch(event);
        }
    }
}

struct Runtime {
    event_loop: EventLoop<()>,
    handler: Handler,
}
impl Runtime {
    fn new() -> Result<Self, String> {
        let mut builder = EventLoop::builder();
        #[cfg(target_os = "linux")]
        {
            winit::platform::x11::EventLoopBuilderExtX11::with_any_thread(&mut builder, true);
            winit::platform::wayland::EventLoopBuilderExtWayland::with_any_thread(
                &mut builder,
                true,
            );
            // The existing geometry/popup ABI uses Xlib screen coordinates.
            // Prefer X11 when available, including WSLg's XWayland display.
            if std::env::var_os("DISPLAY").is_some_and(|value| !value.is_empty()) {
                winit::platform::x11::EventLoopBuilderExtX11::with_x11(&mut builder);
            }
        }
        let event_loop = builder.build().map_err(|error| error.to_string())?;
        Ok(Self {
            event_loop,
            handler: Handler::default(),
        })
    }
    fn pump(&mut self) {
        self.event_loop
            .pump_app_events(Some(Duration::ZERO), &mut self.handler);
    }
}
thread_local! { static RUNTIME: RefCell<Option<Runtime>> = const { RefCell::new(None) }; }

pub(crate) struct LocalWindow {
    rendering: Rc<RefCell<Rendering>>,
    native: Rc<NativeWindow>,
    state: Rc<RefCell<State>>,
}

struct Rendering {
    // Surface/context strongly own handles; their destruction precedes the window.
    surface: softbuffer::Surface<Rc<NativeWindow>, Rc<NativeWindow>>,
    _context: softbuffer::Context<Rc<NativeWindow>>,
    native: Rc<NativeWindow>,
    pixels: Vec<u32>,
    size: (u32, u32),
}

impl Rendering {
    fn present(&mut self) -> Result<(), String> {
        let Some(width) = NonZeroU32::new(self.size.0) else {
            return Ok(());
        };
        let Some(height) = NonZeroU32::new(self.size.1) else {
            return Ok(());
        };
        self.surface
            .resize(width, height)
            .map_err(|error| error.to_string())?;
        let mut buffer = self
            .surface
            .buffer_mut()
            .map_err(|error| error.to_string())?;
        buffer.copy_from_slice(&self.pixels);
        self.native.pre_present_notify();
        buffer.present().map_err(|error| error.to_string())
    }
}

impl LocalWindow {
    #[cfg(target_os = "linux")]
    pub(super) fn system_scale() -> Result<f64, String> {
        RUNTIME.with(|runtime| {
            let mut runtime = runtime.borrow_mut();
            if runtime.is_none() {
                check_system_display_connection()?;
                *runtime = Some(Runtime::new()?);
            }
            let runtime = runtime.as_mut().ok_or("missing event loop")?;
            if runtime.handler.system_scale.is_none() {
                runtime.pump();
            }
            runtime
                .handler
                .system_scale
                .ok_or_else(|| "system display scale is unavailable".to_owned())
        })
    }

    #[cfg(target_os = "linux")]
    pub(super) fn pump_runtime() {
        RUNTIME.with(|runtime| {
            if let Some(runtime) = runtime.borrow_mut().as_mut() {
                runtime.pump();
            }
        });
    }

    #[cfg(target_os = "linux")]
    pub(super) fn wayland_display_toplevel_and_metrics(
        &self,
    ) -> Option<(usize, usize, (u32, u32), i32)> {
        use raw_window_handle::RawDisplayHandle;
        use winit::platform::wayland::WindowExtWayland;

        let RawDisplayHandle::Wayland(display) = self.display_handle().ok()?.as_raw() else {
            return None;
        };
        let physical = self.native.inner_size();
        let scale = self.native.scale_factor().round().clamp(1.0, 16.0) as i32;
        Some((
            display.display.as_ptr() as usize,
            self.native.xdg_toplevel()?.as_ptr() as usize,
            (
                physical.width.div_ceil(scale as u32),
                physical.height.div_ceil(scale as u32),
            ),
            scale,
        ))
    }

    pub(crate) fn new(
        title: &str,
        width: usize,
        height: usize,
        options: WindowOptions,
    ) -> Result<Self, String> {
        let state = Rc::new(RefCell::new(State::new()));
        let native = RUNTIME.with(|runtime| {
            let mut runtime = runtime.borrow_mut();
            if runtime.is_none() {
                *runtime = Some(Runtime::new()?);
            }
            let runtime = runtime.as_mut().ok_or("missing event loop")?;
            runtime.handler.creation = Some(Creation {
                attributes: NativeWindow::default_attributes()
                    .with_title(title)
                    .with_inner_size(PhysicalSize::new(width as u32, height as u32))
                    .with_resizable(options.resize),
                state: state.clone(),
                result: None,
            });
            runtime.pump();
            runtime
                .handler
                .creation
                .take()
                .and_then(|creation| creation.result)
                .ok_or_else(|| "window creation was not dispatched".to_owned())?
        })?;
        let context =
            softbuffer::Context::new(native.clone()).map_err(|error| error.to_string())?;
        let surface = softbuffer::Surface::new(&context, native.clone())
            .map_err(|error| error.to_string())?;
        let rendering = Rc::new(RefCell::new(Rendering {
            surface,
            _context: context,
            native: native.clone(),
            pixels: Vec::new(),
            size: (0, 0),
        }));
        state.borrow_mut().rendering = Rc::downgrade(&rendering);
        Ok(Self {
            rendering,
            native,
            state,
        })
    }
    #[cfg(not(target_os = "linux"))]
    pub(crate) fn set_target_fps(&mut self, _: usize) {}
    pub(crate) fn bind_events(&mut self, queue: EventQueueRef) {
        self.state.borrow_mut().events = Some(queue);
    }
    pub(crate) fn update(&mut self) {
        Self::pump_runtime();
        #[cfg(target_os = "linux")]
        self.sample_outside_pointer();
    }
    #[cfg(target_os = "linux")]
    fn sample_outside_pointer(&self) {
        use raw_window_handle::{RawDisplayHandle, RawWindowHandle};
        let (Ok(display), Ok(window)) = (self.display_handle(), self.window_handle()) else {
            return;
        };
        let (RawDisplayHandle::Xlib(display), RawWindowHandle::Xlib(window)) =
            (display.as_raw(), window.as_raw())
        else {
            return;
        };
        let Some(display) = display.display else {
            return;
        };
        let Ok(xlib) = x11_dl::xlib::Xlib::open() else {
            return;
        };
        let (mut root, mut child, mut root_x, mut root_y, mut x, mut y, mut mask) =
            (0, 0, 0, 0, 0, 0, 0);
        // X11 does not send ordinary motion events outside the client without
        // an active grab. Preserve MouseMode::Pass samples without inventing a
        // button transition or removing the separately captured leave packet.
        if unsafe {
            (xlib.XQueryPointer)(
                display.as_ptr().cast(),
                window.window,
                &mut root,
                &mut child,
                &mut root_x,
                &mut root_y,
                &mut x,
                &mut y,
                &mut mask,
            )
        } == 0
        {
            return;
        }
        let size = self.native.inner_size();
        if x >= 0 && y >= 0 && (x as u32) < size.width && (y as u32) < size.height {
            return;
        }
        let position = (x as f32, y as f32);
        let mut state = self.state.borrow_mut();
        if state.mouse != Some(position) {
            state.mouse = Some(position);
            state.pointer(3, 0);
        }
    }
    #[cfg(not(target_os = "linux"))]
    pub(crate) fn update_with_buffer(
        &mut self,
        pixels: &[u32],
        width: usize,
        height: usize,
    ) -> Result<(), String> {
        self.update();
        let mut rendering = self.rendering.borrow_mut();
        rendering.pixels.resize(pixels.len(), 0);
        rendering.pixels.copy_from_slice(pixels);
        rendering.size = (width as u32, height as u32);
        rendering.present()
    }
    #[cfg(target_os = "linux")]
    pub(crate) fn update_with_owned_buffer(
        &mut self,
        mut pixels: Vec<u32>,
        width: usize,
        height: usize,
    ) -> (Result<(), String>, Vec<u32>) {
        if width == 0
            || height == 0
            || width > 8192
            || height > 8192
            || width.checked_mul(height) != Some(pixels.len())
        {
            return (Err("invalid framebuffer dimensions".to_owned()), pixels);
        }
        self.update();
        let mut rendering = self.rendering.borrow_mut();
        // Keep the submitted frame for redraws and send the previous retained
        // buffer back as caller scratch. Two warmed buffers circulate without
        // another full-frame allocation or an extra rendering-vector copy.
        std::mem::swap(&mut rendering.pixels, &mut pixels);
        rendering.size = (width as u32, height as u32);
        (rendering.present(), pixels)
    }
    #[cfg(target_os = "linux")]
    pub(crate) fn scale_factor(&self) -> f64 {
        self.native.scale_factor()
    }

    pub(crate) fn get_size(&self) -> (usize, usize) {
        let size = self.native.inner_size();
        (size.width as usize, size.height as usize)
    }
    pub(crate) fn get_mouse_pos(&self, _: MouseMode) -> Option<(f32, f32)> {
        self.state.borrow().mouse
    }
    pub(crate) fn get_mouse_down(&self, button: MouseButton) -> bool {
        let index = match button {
            MouseButton::Left => 0,
            MouseButton::Right => 1,
            MouseButton::Middle => 2,
            MouseButton::Back | MouseButton::Forward => return false,
        };
        self.state.borrow().buttons[index]
    }
    pub(crate) fn is_open(&self) -> bool {
        self.state.borrow().open
    }
    pub(crate) fn is_active(&self) -> bool {
        self.state.borrow().focused
    }
    pub(crate) fn topmost(&self, value: bool) {
        self.native.set_window_level(if value {
            WindowLevel::AlwaysOnTop
        } else {
            WindowLevel::Normal
        });
    }
}

impl HasWindowHandle for LocalWindow {
    fn window_handle(&self) -> Result<WindowHandle<'_>, HandleError> {
        self.native.window_handle()
    }
}
impl HasDisplayHandle for LocalWindow {
    fn display_handle(&self) -> Result<DisplayHandle<'_>, HandleError> {
        self.native.display_handle()
    }
}
