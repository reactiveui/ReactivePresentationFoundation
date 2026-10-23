// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use super::input::KeyboardInput;
use super::{Handle, boundary, engine_status, extension, session};

pub(super) type ExternalKeyboard = unsafe extern "C" fn(Handle, *const KeyboardInput, u64) -> i32;
pub(super) type CommitText = unsafe extern "C" fn(Handle, u64, *const u8, usize) -> i32;
pub(super) type ClearText = unsafe extern "C" fn(Handle) -> i32;

/// # Safety
/// The packet and its borrowed buffers must remain readable for the call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_external_keyboard(
    handle: u64,
    packet: *const KeyboardInput,
    stroke: u64,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(
                s.api.external_keyboard,
                "rpf_servo_engine_external_keyboard",
            )?;
            engine_status(
                unsafe { call(s.view.pointer, packet, stroke) },
                "external keyboard",
            )?;
            Ok(0)
        })
    })
}

/// # Safety
/// The UTF-8 buffer must remain readable for the call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_commit_text(
    handle: u64,
    stroke: u64,
    text: *const u8,
    length: usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.text_commit, "rpf_servo_engine_commit_text")?;
            engine_status(
                unsafe { call(s.view.pointer, stroke, text, length) },
                "committed text",
            )?;
            Ok(0)
        })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_clear_text(handle: u64) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.clear_text, "rpf_servo_engine_clear_text")?;
            engine_status(unsafe { call(s.view.pointer) }, "clear text")?;
            Ok(0)
        })
    })
}
