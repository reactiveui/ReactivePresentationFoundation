// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.

//! Independently authored optional module for the external Servo v0.7.0 capi crate.
use servo_api::WebView;
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::ptr;

fn boundary(action: impl FnOnce() -> i32) -> i32 {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or(-11)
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
