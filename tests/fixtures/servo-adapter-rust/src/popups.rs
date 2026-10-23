// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Optional auxiliary WebView adoption without reconstructing its navigation.
use super::{
    Delegate, Handle, INBOXES, Inbox, OWNERS, Owned, SESSIONS, Session, allocate_handle, boundary,
    engine_status, extension, fail, frame_callback, load_callback, scripting, session, session_any,
};
use std::cell::RefCell;
use std::collections::HashMap;
use std::ptr;
use std::rc::Rc;
use std::sync::{Arc, Mutex};
use std::thread;

pub(super) type Enable = unsafe extern "C" fn(u64, u32) -> i32;
pub(super) type Take = unsafe extern "C" fn(u64, u64, u32, u32, Delegate, *mut Handle) -> i32;
pub(super) type Pending = unsafe extern "C" fn(u64) -> i32;
pub(super) type IsClosed = unsafe extern "C" fn(u64) -> i32;

/// Enables or disables subsequent auxiliary-view requests for this owner.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_popup_enable(handle: u64, enabled: u32) -> i32 {
    boundary(|| {
        if enabled > 1 {
            return Err(fail(-1, "Invalid popup policy"));
        }
        session(handle, |parent| {
            let enable = extension(parent.api.popup_enable, "rpf_servo_engine_popup_enable")?;
            extension(parent.api.popup_take, "rpf_servo_engine_popup_take")?;
            extension(parent.api.is_closed, "rpf_servo_engine_is_closed")?;
            engine_status(unsafe { enable(handle, enabled) }, "popup policy")?;
            Ok(0)
        })
    })
}

/// Transfers the oldest accepted auxiliary view into an independent handle.
/// # Safety
/// Output must address a writable u64 on the owning thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_popup_take(
    handle: u64,
    width: u32,
    height: u32,
    out_handle: *mut u64,
) -> i32 {
    boundary(|| {
        if out_handle.is_null() {
            return Err(fail(-1, "Popup output handle pointer is null"));
        }
        unsafe { out_handle.write_unaligned(0) };
        if !(1..=4096).contains(&width) || !(1..=4096).contains(&height) {
            return Err(fail(-1, "Viewport dimensions must be between 1 and 4096"));
        }
        // Release the sessions borrow before engine callbacks or child insertion.
        let adoption = session_any(handle, |parent| {
            let take = extension(parent.api.popup_take, "rpf_servo_engine_popup_take")?;
            extension(parent.api.is_closed, "rpf_servo_engine_is_closed")?;
            if let Some(pending) = parent.api.popup_pending {
                let available = unsafe { pending(handle) };
                engine_status(available, "popup availability")?;
                match available {
                    0 => return Ok(None),
                    1 => {}
                    _ => return Err(fail(-8, "Invalid Servo popup availability result")),
                }
            }
            Ok(Some((parent.api, parent.runtime.clone(), take)))
        })?;
        let Some((api, runtime, take)) = adoption else {
            return Ok(0);
        };
        let id = allocate_handle()?;
        if id > usize::MAX as u64 {
            return Err(fail(-8, "Callback identifiers exhausted"));
        }
        let inbox = Rc::new(RefCell::new(Inbox::default()));
        let mut child = Box::new(Session {
            scripts: Arc::new(Mutex::new(scripting::ScriptMailbox::default())),
            id,
            api,
            runtime,
            view: Owned {
                pointer: ptr::null_mut(),
                free: api.view_free,
            },
            inbox: inbox.clone(),
            pending_url: None,
            pending_headers: None,
            pending_navigation: None,
        });
        // Adoption can synchronously replay load/frame callbacks. Session::drop
        // keeps this mailbox registered until any transferred view is freed.
        INBOXES.with(|inboxes| inboxes.borrow_mut().insert(id, Rc::downgrade(&inbox)));
        let status = unsafe {
            take(
                handle,
                id,
                width,
                height,
                Delegate {
                    user_data: id as usize as Handle,
                    load: Some(load_callback),
                    frame: Some(frame_callback),
                },
                &mut child.view.pointer,
            )
        };
        engine_status(status, "popup adoption")?;
        match status {
            0 if child.view.pointer.is_null() => return Ok(0),
            1 if !child.view.pointer.is_null() => {}
            _ => return Err(fail(-8, "Invalid Servo popup adoption result")),
        }
        child.inbox.borrow_mut().check()?;
        OWNERS
            .get_or_init(|| Mutex::new(HashMap::new()))
            .lock()
            .map_err(|_| fail(-11, "Handle registry is poisoned"))?
            .insert(id, thread::current().id());
        SESSIONS.with(|sessions| sessions.borrow_mut().insert(id, child));
        unsafe { out_handle.write_unaligned(id) };
        Ok(1)
    })
}

/// Reports native closure while retaining the handle until explicit disposal.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_is_closed(handle: u64) -> i32 {
    boundary(|| {
        session_any(handle, |session| {
            extension(session.api.is_closed, "rpf_servo_engine_is_closed")?;
            Ok(i32::from(session.refresh_closed()?))
        })
    })
}
