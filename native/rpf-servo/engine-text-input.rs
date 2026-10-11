// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use crate::rpf_engine_extension::KeyboardInput;
use servo_api::{Code, InputEvent, Key, KeyboardEvent, KeyState, Location, Modifiers, WebView};
use std::panic::{AssertUnwindSafe, catch_unwind};

unsafe fn text<'a>(pointer: *const u8, length: usize) -> Option<&'a str> {
    if length > 65536 || (length > 0 && pointer.is_null()) { return None; }
    let bytes = if length == 0 { &[] } else { unsafe { std::slice::from_raw_parts(pointer, length) } };
    std::str::from_utf8(bytes).ok()
}

/// # Safety
/// The view, packet and borrowed buffers must remain live on the owner thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_external_keyboard(view: *mut WebView, packet: *const KeyboardInput, stroke: u64) -> i32 {
    catch_unwind(AssertUnwindSafe(|| {
        if view.is_null() || packet.is_null() || stroke == 0 { return -1; }
        let packet = unsafe { &*packet };
        if packet.down > 1 || packet.repeat > 1 || packet.composing > 1 || packet.reserved != 0 || packet.modifiers & !15 != 0 { return -1; }
        let Some(key) = (unsafe { text(packet.key, packet.key_length) }) else { return -1; };
        let Some(code) = (unsafe { text(packet.code, packet.code_length) }) else { return -1; };
        let (Ok(key), Ok(code)) = (key.parse::<Key>(), code.parse::<Code>()) else { return -1; };
        let location = match packet.location { 0 => Location::Standard, 1 => Location::Left, 2 => Location::Right, 3 => Location::Numpad, _ => return -1 };
        let mut modifiers = Modifiers::empty();
        for (mask, flag) in [(1, Modifiers::SHIFT), (2, Modifiers::CONTROL), (4, Modifiers::ALT), (8, Modifiers::META)] {
            if packet.modifiers & mask != 0 { modifiers.insert(flag); }
        }
        let event = KeyboardEvent::new_without_event(if packet.down == 1 { KeyState::Down } else { KeyState::Up }, key, code, location, modifiers, packet.repeat != 0, packet.composing != 0);
        unsafe { &*view }.notify_input_event(InputEvent::RpfKeyboard(event, stroke));
        0
    })).unwrap_or(-1)
}

/// # Safety
/// The view and borrowed UTF-8 buffer must remain live on the owner thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_commit_text(view: *mut WebView, stroke: u64, pointer: *const u8, length: usize) -> i32 {
    catch_unwind(AssertUnwindSafe(|| {
        if view.is_null() { return -1; }
        let Some(text) = (unsafe { text(pointer, length) }) else { return -1; };
        unsafe { &*view }.notify_input_event(InputEvent::RpfCommittedText(text.to_owned(), stroke));
        0
    })).unwrap_or(-1)
}

/// # Safety
/// The view must remain live on its owner thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_clear_text(view: *mut WebView) -> i32 {
    catch_unwind(AssertUnwindSafe(|| {
        if view.is_null() { return -1; }
        unsafe { &*view }.notify_input_event(InputEvent::RpfClearText);
        0
    })).unwrap_or(-1)
}
