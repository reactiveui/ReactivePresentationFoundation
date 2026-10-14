// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use super::{Delegate, Handle, Session, boundary, engine_status, extension, fail, session, string};
use std::ffi::CString;
pub(super) type Create = unsafe extern "C" fn(Handle, u32, u32, u64, Delegate) -> Handle;
pub(super) type Next =
    unsafe extern "C" fn(u64, *mut u32, *mut u64, *mut u8, usize, *mut usize) -> i32;
pub(super) type Respond = unsafe extern "C" fn(u64, u64, u32) -> i32;
pub(super) type Enable = unsafe extern "C" fn(u64) -> i32;
pub(super) type LoadHeaders =
    unsafe extern "C" fn(Handle, *const u8, usize, *const u8, usize) -> i32;
pub(super) type LoadRequest =
    unsafe extern "C" fn(Handle, *const u8, usize, *const u8, usize, *const u8, usize) -> i32;
pub(super) type ReloadNavigation = unsafe extern "C" fn(Handle, u32) -> i32;
pub(super) type LoadTargetNavigation = unsafe extern "C" fn(
    Handle,
    *const u8,
    usize,
    *const u8,
    usize,
    *const u8,
    usize,
    *const u8,
    usize,
    u32,
    u64,
) -> i32;
pub(super) struct PendingRequest {
    url: CString,
    headers: Vec<u8>,
    body: Vec<u8>,
    target: Option<CString>,
    body_present: bool,
    request_id: u64,
}
pub(super) fn submit_request(s: &mut Session, request: PendingRequest) -> super::Result<()> {
    if let Some(target) = request.target.as_ref() {
        let call = extension(
            s.api.load_target_navigation,
            "rpf_servo_engine_load_target_navigation",
        )?;
        return engine_status(
            unsafe {
                call(
                    s.view.pointer,
                    request.url.as_bytes().as_ptr(),
                    request.url.as_bytes().len(),
                    target.as_bytes().as_ptr(),
                    target.as_bytes().len(),
                    request.headers.as_ptr(),
                    request.headers.len(),
                    request.body.as_ptr(),
                    request.body.len(),
                    u32::from(request.body_present),
                    request.request_id,
                )
            },
            "target navigation",
        );
    }
    let call = extension(s.api.load_request, "rpf_servo_engine_load_request")?;
    engine_status(
        unsafe {
            call(
                s.view.pointer,
                request.url.as_bytes().as_ptr(),
                request.url.as_bytes().len(),
                request.headers.as_ptr(),
                request.headers.len(),
                request.body.as_ptr(),
                request.body.len(),
            )
        },
        "POST navigation",
    )
}
/// # Safety
/// All buffers must remain readable during this owner-thread call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_load_request(
    handle: u64,
    url: *const u8,
    length: usize,
    headers: *const u8,
    headers_length: usize,
    body: *const u8,
    body_length: usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let url = unsafe { string(url, length)? };
            if headers_length > 1024 * 1024
                || body_length > isize::MAX as usize
                || (headers.is_null() && headers_length != 0)
                || (body.is_null() && body_length != 0)
            {
                return Err(fail(-1, "Invalid navigation buffers"));
            }
            let header_bytes = if headers_length == 0 {
                &[][..]
            } else {
                unsafe { std::slice::from_raw_parts(headers, headers_length) }
            };
            let body_bytes = if body_length == 0 {
                &[][..]
            } else {
                unsafe { std::slice::from_raw_parts(body, body_length) }
            };
            extension(s.api.load_request, "rpf_servo_engine_load_request")?;
            let request = PendingRequest {
                url,
                headers: header_bytes.to_vec(),
                body: body_bytes.to_vec(),
                target: None,
                body_present: true,
                request_id: 0,
            };
            s.pending_url = None;
            s.pending_headers = None;
            if !s.inbox.borrow().initial_ready {
                s.pending_navigation = Some(request);
                return Ok(0);
            }
            s.pending_navigation = None;
            submit_request(s, request)?;
            Ok(0)
        })
    })
}
/// Submits an owned request to a native browsing context in this view.
/// # Safety
/// All input buffers must remain readable during this owner-thread call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_load_target_navigation(
    handle: u64,
    url: *const u8,
    url_length: usize,
    target: *const u8,
    target_length: usize,
    headers: *const u8,
    headers_length: usize,
    body: *const u8,
    body_length: usize,
    body_present: u32,
    request_id: u64,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let url = unsafe { string(url, url_length)? };
            let target = unsafe { string(target, target_length)? };
            if request_id == 0
                || body_present > 1
                || (body_present == 0 && body_length != 0)
                || headers_length > 1024 * 1024
                || body_length > isize::MAX as usize
                || (headers.is_null() && headers_length != 0)
                || (body.is_null() && body_length != 0)
            {
                return Err(fail(
                    -1,
                    "Invalid target navigation buffers or request identifier",
                ));
            }
            extension(
                s.api.load_target_navigation,
                "rpf_servo_engine_load_target_navigation",
            )?;
            let headers = if headers_length == 0 {
                Vec::new()
            } else {
                unsafe { std::slice::from_raw_parts(headers, headers_length) }.to_vec()
            };
            let body = if body_length == 0 {
                Vec::new()
            } else {
                unsafe { std::slice::from_raw_parts(body, body_length) }.to_vec()
            };
            let request = PendingRequest {
                url,
                headers,
                body,
                target: Some(target),
                body_present: body_present != 0,
                request_id,
            };
            s.pending_url = None;
            s.pending_headers = None;
            if !s.inbox.borrow().initial_ready {
                s.pending_navigation = Some(request);
                return Ok(0);
            }
            s.pending_navigation = None;
            submit_request(s, request)?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_reload_no_cache(handle: u64) -> i32 {
    boundary(|| {
        session(handle, |s| {
            if let Some(call) = s.api.reload_navigation {
                engine_status(unsafe { call(s.view.pointer, 1) }, "cache bypass reload")?;
                return Ok(0);
            }
            let call = extension(s.api.reload_no_cache, "rpf_servo_engine_reload_no_cache")?;
            engine_status(unsafe { call(s.view.pointer) }, "cache bypass reload")?;
            Ok(0)
        })
    })
}
/// # Safety
/// Buffers must be readable during this owner-thread call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_load_headers(
    handle: u64,
    url: *const u8,
    length: usize,
    headers: *const u8,
    headers_length: usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let url = unsafe { string(url, length)? };
            s.pending_navigation = None;
            if headers_length > 1024 * 1024 || (headers.is_null() && headers_length != 0) {
                return Err(fail(-1, "Invalid header buffer"));
            }
            let bytes = if headers_length == 0 {
                &[][..]
            } else {
                unsafe { std::slice::from_raw_parts(headers, headers_length) }
            };
            let call = extension(s.api.load_headers, "rpf_servo_engine_load_headers")?;
            if !s.inbox.borrow().initial_ready {
                s.pending_url = Some(url);
                s.pending_headers = Some(bytes.to_vec());
                return Ok(0);
            }
            s.pending_url = None;
            s.pending_headers = None;
            engine_status(
                unsafe {
                    call(
                        s.view.pointer,
                        url.as_bytes().as_ptr(),
                        url.as_bytes().len(),
                        bytes.as_ptr(),
                        bytes.len(),
                    )
                },
                "header navigation",
            )?;
            Ok(0)
        })
    })
}
/// # Safety
/// Output buffers must remain writable during this call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_navigation_next(
    handle: u64,
    kind: *mut u32,
    id: *mut u64,
    buffer: *mut u8,
    capacity: usize,
    required: *mut usize,
) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(s.api.navigation_next, "rpf_servo_engine_navigation_next")?;
            engine_status(
                unsafe { call(handle, kind, id, buffer, capacity, required) },
                "navigation event",
            )?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_navigation_respond(handle: u64, id: u64, allow: u32) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(
                s.api.navigation_respond,
                "rpf_servo_engine_navigation_respond",
            )?;
            engine_status(unsafe { call(handle, id, allow) }, "navigation response")?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_navigation_enable(handle: u64) -> i32 {
    boundary(|| {
        session(handle, |s| {
            let call = extension(
                s.api.navigation_enable,
                "rpf_servo_engine_navigation_enable",
            )?;
            engine_status(unsafe { call(handle) }, "navigation policy enable")?;
            Ok(0)
        })
    })
}
