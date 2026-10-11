// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.

//! RPF's rendering, script, and input C ABI for the external Servo C API crate.
use servo_api::{JSValue, WebView};
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::ptr;

fn boundary(action: impl FnOnce() -> i32) -> i32 {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or(-11)
}

type FrameCallback = unsafe extern "C" fn(*const u8, u32, u32, i32, *mut std::ffi::c_void);

/// Reads the view's painted back buffer without waiting for document screenshot readiness.
/// # Safety
/// View must be live on its owning thread. The callback must copy borrowed RGBA
/// pixels before returning and must not reenter engine APIs.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_capture_live(
    view: *mut WebView,
    callback: Option<FrameCallback>,
    token: *mut std::ffi::c_void,
) -> i32 {
    boundary(|| {
        if view.is_null() || token.is_null() {
            return -1;
        }
        let Some(callback) = callback else {
            return -1;
        };
        let context = unsafe { &*view }.rendering_context();
        let size = context.size();
        if !(1..=4096).contains(&size.width) || !(1..=4096).contains(&size.height) {
            return -1;
        }
        if context.make_current().is_err() {
            return -6;
        }
        let rectangle = servo_api::DeviceIntRect::from_origin_and_size(
            servo_api::DeviceIntPoint::zero(),
            context.size2d().to_i32(),
        );
        let Some(image) = context.read_to_image(rectangle) else {
            return -8;
        };
        if image.width() != size.width || image.height() != size.height {
            return -8;
        }
        // Read before present: software presentation swaps away the painted buffer.
        unsafe { callback(image.as_raw().as_ptr(), size.width, size.height, 0, token) };
        0
    })
}

type ScriptCallback = unsafe extern "C" fn(u64, i32, u32, u32, f64, *const u8, usize);
const SCRIPT_LIMIT: usize = 1024 * 1024;

fn script_completion(
    callback: ScriptCallback,
    request: u64,
    status: i32,
    kind: u32,
    boolean: u32,
    number: f64,
    text: &str,
) {
    let (status, text) = if text.len() > SCRIPT_LIMIT {
        (3, "JavaScript result exceeds 1 MiB")
    } else {
        (status, text)
    };
    // The bytes are borrowed only until the foreign callback returns.
    unsafe {
        callback(
            request,
            status,
            kind,
            boolean,
            number,
            text.as_ptr(),
            text.len(),
        )
    };
}

/// Submits a length-delimited UTF-8 script and reports primitive values without JSON conversion.
/// # Safety
/// View must identify a live WebView on its owning thread; script must address
/// length readable bytes. The callback must remain callable until completion.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_evaluate(
    view: *mut WebView,
    script: *const u8,
    length: usize,
    request: u64,
    callback: Option<ScriptCallback>,
) -> i32 {
    boundary(|| {
        if view.is_null()
            || request == 0
            || length > SCRIPT_LIMIT
            || (script.is_null() && length != 0)
        {
            return -1;
        }
        let Some(callback) = callback else {
            return -1;
        };
        let bytes = if length == 0 {
            &[][..]
        } else {
            unsafe { std::slice::from_raw_parts(script, length) }
        };
        let Ok(script) = std::str::from_utf8(bytes) else {
            return -1;
        };
        // Servo copies the owned script into its public asynchronous API. The
        // closure retains only a callback function and opaque numeric token.
        unsafe { &*view }.evaluate_javascript(script.to_owned(), move |result| {
            let completion = catch_unwind(AssertUnwindSafe(|| match result {
                Ok(JSValue::Undefined) => script_completion(callback, request, 0, 0, 0, 0.0, ""),
                Ok(JSValue::Null) => script_completion(callback, request, 0, 1, 0, 0.0, ""),
                Ok(JSValue::Boolean(value)) => {
                    script_completion(callback, request, 0, 2, u32::from(value), 0.0, "")
                }
                Ok(JSValue::Number(value)) => {
                    script_completion(callback, request, 0, 3, 0, value, "")
                }
                Ok(JSValue::String(value)) => {
                    script_completion(callback, request, 0, 4, 0, 0.0, &value)
                }
                Ok(value) => {
                    let name = match value {
                        JSValue::Element(_) => "Element",
                        JSValue::ShadowRoot(_) => "ShadowRoot",
                        JSValue::Frame(_) => "Frame",
                        JSValue::Window(_) => "Window",
                        JSValue::Array(_) => "Array",
                        JSValue::Object(_) => "Object",
                        _ => "Unknown",
                    };
                    script_completion(
                        callback,
                        request,
                        2,
                        0,
                        0,
                        0.0,
                        &format!("Unsupported JavaScript result: {name}"),
                    );
                }
                Err(error) => {
                    script_completion(callback, request, 1, 0, 0, 0.0, &format!("{error:?}"))
                }
            }));
            if completion.is_err() {
                // Diagnostic handling also stays behind an unwind boundary.
                let _ = catch_unwind(AssertUnwindSafe(|| {
                    script_completion(
                        callback,
                        request,
                        1,
                        0,
                        0,
                        0.0,
                        "JavaScript completion panicked",
                    )
                }));
            }
        });
        0
    })
}

/// # Safety
/// The pointer must identify a live capi WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_resize(
    view: *mut WebView,
    width: u32,
    height: u32,
    scale: f32,
) -> i32 {
    boundary(|| {
        if view.is_null()
            || !(1..=4096).contains(&width)
            || !(1..=4096).contains(&height)
            || !scale.is_finite()
            || scale <= 0.0
        {
            return -1;
        }
        let view = unsafe { &*view };
        let mut factor = view.hidpi_scale_factor();
        factor.0 = scale;
        view.set_hidpi_scale_factor(factor);
        view.resize(dpi::PhysicalSize::new(width, height));
        0
    })
}

/// # Safety
/// The pointer must identify a live capi WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_history_flags(view: *mut WebView) -> i32 {
    boundary(|| {
        if view.is_null() {
            return -1;
        }
        let view = unsafe { &*view };
        i32::from(view.can_go_back()) | (i32::from(view.can_go_forward()) << 1)
    })
}

/// # Safety
/// The pointer must identify a live capi WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_traverse(view: *mut WebView, direction: i32) -> i32 {
    boundary(|| {
        if view.is_null() || !matches!(direction, -1 | 1) {
            return -1;
        }
        let view = unsafe { &*view };
        if direction == -1 {
            if !view.can_go_back() {
                return -8;
            }
            let _ = view.go_back(1);
        } else {
            if !view.can_go_forward() {
                return -8;
            }
            let _ = view.go_forward(1);
        }
        0
    })
}

/// # Safety
/// The pointer must identify a live capi WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_reload(view: *mut WebView) -> i32 {
    boundary(|| {
        if view.is_null() {
            return -1;
        }
        unsafe { &*view }.reload();
        0
    })
}

/// Returns the required UTF-8 byte length without a trailing NUL.
/// # Safety
/// The WebView must be live on its owning thread. A non-null output must address
/// capacity writable bytes and must not overlap engine memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_current_url(
    view: *mut WebView,
    output: *mut u8,
    capacity: usize,
) -> isize {
    catch_unwind(AssertUnwindSafe(|| {
        if view.is_null() || (output.is_null() && capacity != 0) || capacity > isize::MAX as usize {
            return -1;
        }
        let Some(url) = (unsafe { &*view }).url() else {
            return 0;
        };
        let bytes = url.as_str().as_bytes();
        let Ok(length) = isize::try_from(bytes.len()) else {
            return -1;
        };
        if !output.is_null() && capacity >= bytes.len() {
            unsafe { ptr::copy_nonoverlapping(bytes.as_ptr(), output, bytes.len()) };
        }
        length
    }))
    .unwrap_or(-1)
}

use servo_api::{
    Code, CompositionEvent, CompositionState, DevicePoint, ImeEvent, InputEvent, InputEventAndId, Key, KeyState,
    KeyboardEvent, Location, Modifiers, MouseButton, MouseButtonAction, MouseButtonEvent,
    MouseLeftViewportEvent, MouseMoveEvent, WebViewPoint, WheelDelta, WheelEvent, WheelMode,
};

#[repr(C)]
pub struct KeyboardInput {
    pub down: u32,
    pub modifiers: u32,
    pub location: u32,
    pub repeat: u32,
    pub composing: u32,
    pub reserved: u32,
    pub key: *const u8,
    pub key_length: usize,
    pub code: *const u8,
    pub code_length: usize,
}
fn input_point(x: f64, y: f64) -> Option<WebViewPoint> {
    if !x.is_finite()
        || !y.is_finite()
        || x.abs() > f64::from(f32::MAX)
        || y.abs() > f64::from(f32::MAX)
    {
        return None;
    }
    Some(WebViewPoint::Device(DevicePoint::new(x as f32, y as f32)))
}

thread_local! {
    static POINTER_DOWN_POINTS: std::cell::RefCell<std::collections::HashMap<servo_api::WebViewId, (WebViewPoint, std::collections::HashSet<i32>)>> = std::cell::RefCell::new(std::collections::HashMap::new());
}
pub(super) fn forget_pointer_state(view: servo_api::WebViewId) {
    POINTER_DOWN_POINTS.with(|points| points.borrow_mut().remove(&view));
}
unsafe fn input_text<'a>(text: *const u8, length: usize) -> Option<&'a str> {
    if length > 65536 || (length != 0 && text.is_null()) {
        return None;
    }
    let bytes = if length == 0 {
        &[]
    } else {
        unsafe { std::slice::from_raw_parts(text, length) }
    };
    std::str::from_utf8(bytes).ok()
}
/// # Safety
/// View must identify a live WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_focus(view: *mut WebView, focused: u32) -> i32 {
    boundary(|| {
        if view.is_null() || focused > 1 {
            return -1;
        }
        unsafe { &*view }.set_focused(focused != 0);
        0
    })
}
/// # Safety
/// View must identify a live WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_pointer(
    view: *mut WebView,
    action: u32,
    button: i32,
    x: f64,
    y: f64,
) -> i32 {
    unsafe { pointer_input(view, action, button, x, y, None) }
}
/// # Safety
/// View must identify a live WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_pointer_with_modifiers(
    view: *mut WebView, action: u32, button: i32, x: f64, y: f64, modifiers: u32,
) -> i32 {
    let Some(modifiers) = pointer_modifiers(modifiers) else { return -1; };
    unsafe { pointer_input(view, action, button, x, y, Some(modifiers)) }
}
fn pointer_modifiers(bits: u32) -> Option<Modifiers> {
    if bits & !15 != 0 { return None; }
    let mut modifiers = Modifiers::empty();
    for (bit, flag) in [(1, Modifiers::SHIFT), (2, Modifiers::CONTROL), (4, Modifiers::ALT), (8, Modifiers::META)] {
        if bits & bit != 0 { modifiers.insert(flag); }
    }
    Some(modifiers)
}
fn notify_pointer_input(view: &WebView, event: InputEvent, modifiers: Option<Modifiers>) {
    let mut envelope: InputEventAndId = event.into();
    envelope.rpf_modifiers = modifiers;
    view.notify_input_event(envelope);
}
unsafe fn pointer_input(view: *mut WebView, action: u32, button: i32, x: f64, y: f64, modifiers: Option<Modifiers>) -> i32 {
    boundary(|| {
        if view.is_null() {
            return -1;
        }
        let Some(point) = input_point(x, y) else {
            return -1;
        };
        let view = unsafe { &*view };
        let event = match action {
            0 => InputEvent::MouseMove(MouseMoveEvent::new(point)),
            1 | 2 => {
                let dom_button = match button {
                    0 => MouseButton::Primary,
                    1 => MouseButton::Auxiliary,
                    2 => MouseButton::Secondary,
                    3 => MouseButton::Back,
                    4 => MouseButton::Forward,
                    5..=65535 => MouseButton::Other(button as u16),
                    _ => return -1,
                };
                if action == 1 {
                    POINTER_DOWN_POINTS.with(|points| {
                        let mut points = points.borrow_mut();
                        let state = points.entry(view.id()).or_insert_with(|| (point, std::collections::HashSet::new()));
                        state.1.insert(button);
                    });
                }
                let action = if action == 1 {
                    MouseButtonAction::Down
                } else {
                    MouseButtonAction::Up
                };
                InputEvent::MouseButton(MouseButtonEvent::new(action, dom_button, point))
            }
            3 => InputEvent::MouseLeftViewport(MouseLeftViewportEvent::default()),
            4 => {
                let point = POINTER_DOWN_POINTS.with(|points| points.borrow_mut().remove(&view.id()).map(|state| state.0)).unwrap_or(point);
                InputEvent::RpfMouseCanceled(MouseMoveEvent::new(point))
            }
            _ => return -1,
        };
        if action == 2 {
            POINTER_DOWN_POINTS.with(|points| {
                let mut points = points.borrow_mut();
                if let Some(state) = points.get_mut(&view.id()) {
                    state.1.remove(&button);
                    if state.1.is_empty() { points.remove(&view.id()); }
                }
            });
        }
        notify_pointer_input(view, event, modifiers);
        0
    })
}
/// # Safety
/// View must identify a live WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_wheel(
    view: *mut WebView,
    x: f64,
    y: f64,
    dx: f64,
    dy: f64,
    mode: u32,
) -> i32 {
    unsafe { wheel_input(view, x, y, dx, dy, mode, None) }
}
/// # Safety
/// View must identify a live WebView on its owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_wheel_with_modifiers(
    view: *mut WebView, x: f64, y: f64, dx: f64, dy: f64, mode: u32, modifiers: u32,
) -> i32 {
    let Some(modifiers) = pointer_modifiers(modifiers) else { return -1; };
    unsafe { wheel_input(view, x, y, dx, dy, mode, Some(modifiers)) }
}
unsafe fn wheel_input(view: *mut WebView, x: f64, y: f64, dx: f64, dy: f64, mode: u32, modifiers: Option<Modifiers>) -> i32 {
    boundary(|| {
        if view.is_null() || !dx.is_finite() || !dy.is_finite() {
            return -1;
        }
        let Some(point) = input_point(x, y) else {
            return -1;
        };
        let mode = match mode {
            0 => WheelMode::DeltaPixel,
            1 => WheelMode::DeltaLine,
            2 => WheelMode::DeltaPage,
            _ => return -1,
        };
        notify_pointer_input(unsafe { &*view }, InputEvent::Wheel(WheelEvent::new(
            WheelDelta {
                // Servo accepts scroll motion; DOM wheel deltas use the opposite sign.
                x: -dx,
                y: -dy,
                z: 0.0,
                mode,
            },
            point,
            // The host supplies final deltas; do not let Servo rotate a vertical wheel into a horizontal one.
            Modifiers::empty(),
        )), modifiers);
        0
    })
}
/// # Safety
/// View must be live on its owner thread. Packet and its UTF-8 buffers are borrowed for this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_keyboard(
    view: *mut WebView,
    packet: *const KeyboardInput,
) -> i32 {
    boundary(|| {
        if view.is_null() || packet.is_null() {
            return -1;
        }
        let p = unsafe { &*packet };
        if p.down > 1
            || p.repeat > 1
            || p.composing > 1
            || p.reserved != 0
            || p.modifiers & !15 != 0
        {
            return -1;
        }
        let Some(key) = (unsafe { input_text(p.key, p.key_length) }) else {
            return -1;
        };
        let Some(code) = (unsafe { input_text(p.code, p.code_length) }) else {
            return -1;
        };
        let Ok(key) = key.parse::<Key>() else {
            return -1;
        };
        let Ok(code) = code.parse::<Code>() else {
            return -1;
        };
        let location = match p.location {
            0 => Location::Standard,
            1 => Location::Left,
            2 => Location::Right,
            3 => Location::Numpad,
            _ => return -1,
        };
        let mut modifiers = Modifiers::empty();
        for (bit, flag) in [
            (1, Modifiers::SHIFT),
            (2, Modifiers::CONTROL),
            (4, Modifiers::ALT),
            (8, Modifiers::META),
        ] {
            if p.modifiers & bit != 0 {
                modifiers.insert(flag);
            }
        }
        let state = if p.down == 1 {
            KeyState::Down
        } else {
            KeyState::Up
        };
        unsafe { &*view }.notify_input_event(InputEvent::Keyboard(
            KeyboardEvent::new_without_event(
                state,
                key,
                code,
                location,
                modifiers,
                p.repeat != 0,
                p.composing != 0,
            ),
        ));
        0
    })
}
/// # Safety
/// View must be live on its owner thread; text is borrowed readable UTF-8 for this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_composition(
    view: *mut WebView,
    state: u32,
    text: *const u8,
    length: usize,
) -> i32 {
    boundary(|| {
        if view.is_null() {
            return -1;
        }
        let Some(text) = (unsafe { input_text(text, length) }) else {
            return -1;
        };
        let event = match state {
            0..=2 => ImeEvent::Composition(CompositionEvent {
                state: match state {
                    0 => CompositionState::Start,
                    1 => CompositionState::Update,
                    _ => CompositionState::End,
                },
                data: text.to_owned(),
            }),
            3 if text.is_empty() => ImeEvent::Dismissed,
            _ => return -1,
        };
        unsafe { &*view }.notify_input_event(InputEvent::Ime(event));
        0
    })
}
