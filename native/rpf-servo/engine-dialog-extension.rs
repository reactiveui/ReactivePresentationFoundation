// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Owned public Servo simple-dialog responders, isolated from normal notices.
use servo_api::{EmbedderControl, EmbedderControlId, SimpleDialog};
use std::cell::RefCell;
use std::collections::VecDeque;
use std::panic::{AssertUnwindSafe, catch_unwind};
const LIMIT: usize = 1024 * 1024;
struct Pending {
    request: u64,
    control: EmbedderControlId,
    dialog: SimpleDialog,
    bytes: Vec<u8>,
}
#[derive(Default)]
pub(super) struct DialogOwner {
    state: RefCell<State>,
}
#[derive(Default)]
struct State {
    enabled: bool,
    next: u64,
    pending: VecDeque<Pending>,
}
impl DialogOwner {
    pub(super) fn show(&self, control: EmbedderControl) {
        let id = control.id();
        let EmbedderControl::SimpleDialog(dialog) = control else {
            return;
        };
        let mut state = self.state.borrow_mut();
        if !state.enabled || state.pending.len() >= 16 || state.next == u64::MAX {
            return;
        }
        let (kind, message, default) = match &dialog {
            SimpleDialog::Alert(value) => (1, value.message(), ""),
            SimpleDialog::Confirm(value) => (2, value.message(), ""),
            SimpleDialog::Prompt(value) => (3, value.message(), value.current_value()),
        };
        if message.len() > LIMIT || default.len() > LIMIT {
            return;
        }
        let bytes = serde_json::json!({"kind":kind,"message":message,"defaultValue":default})
            .to_string()
            .into_bytes();
        if bytes.len() > LIMIT {
            return;
        }
        state.next += 1;
        let request = state.next;
        state.pending.push_back(Pending {
            request,
            control: id,
            dialog,
            bytes,
        });
    }
    pub(super) fn hide(&self, id: EmbedderControlId) {
        let removed = {
            let mut state = self.state.borrow_mut();
            let index = state.pending.iter().position(|item| item.control == id);
            index.and_then(|index| state.pending.remove(index))
        };
        drop(removed);
    }
    pub(super) fn clear(&self) {
        let pending = std::mem::take(&mut self.state.borrow_mut().pending);
        drop(pending);
    }
}
fn boundary(action: impl FnOnce() -> i32) -> i32 {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or(-11)
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_engine_dialog_enable(token: u64, enabled: u32) -> i32 {
    boundary(|| {
        if enabled > 1 {
            return -1;
        }
        let Some(owner) = super::rpf_navigation_extension::dialog_owner_for_token(token) else {
            return -3;
        };
        owner.state.borrow_mut().enabled = enabled == 1;
        if enabled == 0 {
            owner.clear();
        }
        0
    })
}
/// # Safety
/// Output pointers must be writable and buffer must address capacity bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_dialog_next(
    token: u64,
    request: *mut u64,
    buffer: *mut u8,
    capacity: usize,
    required: *mut usize,
) -> i32 {
    boundary(|| {
        if request.is_null() || required.is_null() || (buffer.is_null() && capacity != 0) {
            return -1;
        }
        let Some(owner) = super::rpf_navigation_extension::dialog_owner_for_token(token) else {
            return -3;
        };
        let state = owner.state.borrow();
        unsafe {
            request.write_unaligned(0);
            required.write_unaligned(0);
        }
        let Some(item) = state.pending.front() else {
            return 0;
        };
        unsafe {
            request.write_unaligned(item.request);
            required.write_unaligned(item.bytes.len());
        }
        if capacity < item.bytes.len() {
            return -7;
        }
        unsafe {
            std::ptr::copy_nonoverlapping(item.bytes.as_ptr(), buffer, item.bytes.len());
        }
        1
    })
}
/// # Safety
/// Text must address length readable UTF-8 bytes; embedded NUL is supported.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_dialog_respond(
    token: u64,
    request: u64,
    accepted: u32,
    text: *const u8,
    length: usize,
) -> i32 {
    boundary(|| {
        if accepted > 1 || length > LIMIT || (text.is_null() && length != 0) {
            return -1;
        }
        let bytes = if length == 0 {
            &[][..]
        } else {
            unsafe { std::slice::from_raw_parts(text, length) }
        };
        let Ok(text) = std::str::from_utf8(bytes) else {
            return -1;
        };
        let Some(owner) = super::rpf_navigation_extension::dialog_owner_for_token(token) else {
            return -3;
        };
        let mut state = owner.state.borrow_mut();
        if !state
            .pending
            .front()
            .is_some_and(|item| item.request == request)
        {
            return -6;
        }
        let Some(item) = state.pending.pop_front() else {
            return -6;
        };
        drop(state);
        match item.dialog {
            SimpleDialog::Alert(dialog) => dialog.confirm(),
            SimpleDialog::Confirm(dialog) => {
                if accepted == 1 {
                    dialog.confirm();
                } else {
                    dialog.dismiss();
                }
            }
            SimpleDialog::Prompt(mut dialog) => {
                if accepted == 1 {
                    dialog.set_current_value(text);
                    dialog.confirm();
                } else {
                    dialog.dismiss();
                }
            }
        }
        0
    })
}
