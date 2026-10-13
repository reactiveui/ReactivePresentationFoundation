// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.

//! Independently authored optional module for the external Servo v0.7.0 capi crate.
use servo_api::{JSValue, WebView};
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::ptr;

fn boundary(action: impl FnOnce() -> i32) -> i32 {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or(-11)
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
