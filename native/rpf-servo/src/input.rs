// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use super::{Handle, boundary, engine_status, extension, fail, session};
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
pub(super) type Focus = unsafe extern "C" fn(Handle, u32) -> i32;
pub(super) type Pointer = unsafe extern "C" fn(Handle, u32, i32, f64, f64) -> i32;
pub(super) type Wheel = unsafe extern "C" fn(Handle, f64, f64, f64, f64, u32) -> i32;
pub(super) type Keyboard = unsafe extern "C" fn(Handle, *const KeyboardInput) -> i32;
pub(super) type Composition = unsafe extern "C" fn(Handle, u32, *const u8, usize) -> i32;
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_set_focus(handle: u64, focused: u32) -> i32 {
    boundary(|| {
        session(handle, |s| {
            if focused > 1 {
                return Err(fail(-1, "Invalid focus state"));
            }
            let call = extension(s.api.focus, "rpf_servo_engine_focus")?;
            if focused == 0
                && let Some(clear) = s.api.clear_text
            {
                engine_status(unsafe { clear(s.view.pointer) }, "clear text input")?;
            }
            engine_status(unsafe { call(s.view.pointer, focused) }, "focus")?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_pointer(handle: u64, action: u32, button: i32, x: f64, y: f64) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.pointer, "rpf_servo_engine_pointer")?;
            engine_status(
                unsafe { call(s.view.pointer, action, button, x, y) },
                "pointer",
            )?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_wheel(handle: u64, x: f64, y: f64, dx: f64, dy: f64, mode: u32) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.wheel, "rpf_servo_engine_wheel")?;
            engine_status(unsafe { call(s.view.pointer, x, y, dx, dy, mode) }, "wheel")?;
            Ok(0)
        })
    })
}
/// # Safety
/// Packet and its length-delimited UTF-8 buffers must remain readable for this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_keyboard(handle: u64, packet: *const KeyboardInput) -> i32 {
    boundary(|| {
        session(handle, |s| {
            if packet.is_null() {
                return Err(fail(-1, "Missing keyboard packet"));
            }
            let call = extension(s.api.keyboard, "rpf_servo_engine_keyboard")?;
            engine_status(unsafe { call(s.view.pointer, packet) }, "keyboard")?;
            Ok(0)
        })
    })
}
/// # Safety
/// Text must address length readable UTF-8 bytes for this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_composition(
    handle: u64,
    state: u32,
    text: *const u8,
    length: usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.composition, "rpf_servo_engine_composition")?;
            engine_status(
                unsafe { call(s.view.pointer, state, text, length) },
                "composition",
            )?;
            Ok(0)
        })
    })
}

pub(super) type PointerWithModifiers = unsafe extern "C" fn(Handle, u32, i32, f64, f64, u32) -> i32;
pub(super) type WheelWithModifiers =
    unsafe extern "C" fn(Handle, f64, f64, f64, f64, u32, u32) -> i32;
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_pointer_with_modifiers(
    handle: u64,
    action: u32,
    button: i32,
    x: f64,
    y: f64,
    modifiers: u32,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            if modifiers & !15 != 0 {
                return Err(fail(-1, "Invalid pointer modifiers"));
            }
            let call = extension(
                s.api.pointer_with_modifiers,
                "rpf_servo_engine_pointer_with_modifiers",
            )?;
            engine_status(
                unsafe { call(s.view.pointer, action, button, x, y, modifiers) },
                "pointer",
            )?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_wheel_with_modifiers(
    handle: u64,
    x: f64,
    y: f64,
    dx: f64,
    dy: f64,
    mode: u32,
    modifiers: u32,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            if modifiers & !15 != 0 {
                return Err(fail(-1, "Invalid wheel modifiers"));
            }
            let call = extension(
                s.api.wheel_with_modifiers,
                "rpf_servo_engine_wheel_with_modifiers",
            )?;
            engine_status(
                unsafe { call(s.view.pointer, x, y, dx, dy, mode, modifiers) },
                "wheel",
            )?;
            Ok(0)
        })
    })
}
