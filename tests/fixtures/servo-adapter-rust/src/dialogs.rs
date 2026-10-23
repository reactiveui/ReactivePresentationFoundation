// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use super::{boundary, engine_status, extension, fail, session};
pub(super) type Enable = unsafe extern "C" fn(u64, u32) -> i32;
pub(super) type Next = unsafe extern "C" fn(u64, *mut u64, *mut u8, usize, *mut usize) -> i32;
pub(super) type Respond = unsafe extern "C" fn(u64, u64, u32, *const u8, usize) -> i32;
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_dialog_enable(handle: u64, enabled: u32) -> i32 {
    boundary(|| {
        session(handle, |s| {
            if enabled > 1 {
                return Err(fail(-1, "Invalid dialog policy"));
            }
            let call = extension(s.api.dialog_enable, "rpf_servo_engine_dialog_enable")?;
            extension(s.api.dialog_next, "rpf_servo_engine_dialog_next")?;
            extension(s.api.dialog_respond, "rpf_servo_engine_dialog_respond")?;
            engine_status(unsafe { call(handle, enabled) }, "dialog policy")?;
            Ok(0)
        })
    })
}
/// # Safety
/// Output pointers and buffer must address writable storage.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_dialog_next(
    handle: u64,
    request: *mut u64,
    buffer: *mut u8,
    capacity: usize,
    required: *mut usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.dialog_next, "rpf_servo_engine_dialog_next")?;
            let result = unsafe { call(handle, request, buffer, capacity, required) };
            if result == -7 {
                return Ok(-7);
            }
            engine_status(result, "read dialog")?;
            Ok(result)
        })
    })
}
/// # Safety
/// Text must address length readable UTF-8 bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_dialog_respond(
    handle: u64,
    request: u64,
    accepted: u32,
    text: *const u8,
    length: usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.dialog_respond, "rpf_servo_engine_dialog_respond")?;
            engine_status(
                unsafe { call(handle, request, accepted, text, length) },
                "respond dialog",
            )?;
            Ok(0)
        })
    })
}
