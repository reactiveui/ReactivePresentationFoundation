// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use super::{Handle, Result, allocate_handle, boundary, extension, fail, session, session_any};
use std::collections::{HashMap, VecDeque};
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::sync::{Arc, Mutex, OnceLock, Weak};

const LIMIT: usize = 1024 * 1024;
type Completion = unsafe extern "C" fn(u64, i32, u32, u32, f64, *const u8, usize);
pub(super) type Evaluate =
    unsafe extern "C" fn(Handle, *const u8, usize, u64, Option<Completion>) -> i32;
#[repr(C)]
#[derive(Clone, Copy)]
pub struct ScriptResult {
    version: u32,
    kind: u32,
    request: u64,
    status: i32,
    boolean: u32,
    number: f64,
    byte_length: u64,
}
struct Completed {
    packet: ScriptResult,
    bytes: Vec<u8>,
}
#[derive(Default)]
pub(super) struct ScriptMailbox {
    closed: bool,
    requests: HashMap<u64, u64>,
    results: VecDeque<Completed>,
}
struct Registration {
    mailbox: Weak<Mutex<ScriptMailbox>>,
    request: u64,
}
static TOKENS: OnceLock<Mutex<HashMap<u64, Registration>>> = OnceLock::new();
fn registry() -> &'static Mutex<HashMap<u64, Registration>> {
    TOKENS.get_or_init(|| Mutex::new(HashMap::new()))
}
fn lock(mailbox: &Mutex<ScriptMailbox>) -> Result<std::sync::MutexGuard<'_, ScriptMailbox>> {
    mailbox
        .lock()
        .map_err(|_| fail(-11, "Script mailbox is poisoned"))
}
pub(super) fn close(mailbox: &Arc<Mutex<ScriptMailbox>>) {
    // Recover poisoned storage solely to retire tokens during destruction.
    let tokens = {
        let mut state = mailbox.lock().unwrap_or_else(|error| error.into_inner());
        state.closed = true;
        state.results.clear();
        std::mem::take(&mut state.requests)
    };
    let mut registry = registry().lock().unwrap_or_else(|error| error.into_inner());
    for token in tokens.into_values() {
        registry.remove(&token);
    }
}
unsafe extern "C" fn complete(
    token: u64,
    status: i32,
    kind: u32,
    boolean: u32,
    number: f64,
    text: *const u8,
    length: usize,
) {
    let _ = catch_unwind(AssertUnwindSafe(|| {
        let registration = registry()
            .lock()
            .unwrap_or_else(|error| error.into_inner())
            .remove(&token);
        let Some(registration) = registration else {
            return;
        };
        let Some(mailbox) = registration.mailbox.upgrade() else {
            return;
        };
        let mut state = mailbox.lock().unwrap_or_else(|error| error.into_inner());
        if state.closed || state.requests.get(&registration.request) != Some(&token) {
            return;
        }
        let valid = (0..=3).contains(&status) && (status != 0 || (kind <= 4 && boolean <= 1));
        let (status, kind, bytes) = if length > LIMIT {
            (3, 0, b"JavaScript result exceeds 1 MiB".to_vec())
        } else if !valid || (length != 0 && text.is_null()) {
            (1, 0, b"Invalid engine JavaScript completion".to_vec())
        } else {
            let bytes = if length == 0 {
                Vec::new()
            } else {
                unsafe { std::slice::from_raw_parts(text, length) }.to_vec()
            };
            if std::str::from_utf8(&bytes).is_err() {
                (1, 0, b"Engine JavaScript completion is not UTF-8".to_vec())
            } else {
                (status, kind, bytes)
            }
        };
        state.results.push_back(Completed {
            packet: ScriptResult {
                version: 1,
                kind,
                request: registration.request,
                status,
                boolean,
                number,
                byte_length: bytes.len() as u64,
            },
            bytes,
        });
    }));
}
fn abandon(mailbox: &Mutex<ScriptMailbox>, request: u64) -> Result<()> {
    let token = {
        let mut state = lock(mailbox)?;
        state
            .results
            .retain(|result| result.packet.request != request);
        state.requests.remove(&request)
    };
    if let Some(token) = token {
        registry()
            .lock()
            .map_err(|_| fail(-11, "Script registry is poisoned"))?
            .remove(&token);
    }
    Ok(())
}
/// # Safety
/// Script must address length readable bytes for this call; embedded NUL is supported.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_evaluate(
    handle: u64,
    request: u64,
    script: *const u8,
    length: usize,
) -> i32 {
    boundary(|| {
        session(handle, |session| {
            if request == 0 || length > LIMIT || (script.is_null() && length != 0) {
                return Err(fail(-1, "Script request, pointer or length is invalid"));
            }
            let bytes = if length == 0 {
                &[][..]
            } else {
                unsafe { std::slice::from_raw_parts(script, length) }
            };
            std::str::from_utf8(bytes).map_err(|_| fail(-1, "Script must be valid UTF-8"))?;
            let evaluate = extension(session.api.evaluate, "rpf_servo_engine_evaluate")?;
            let token = allocate_handle()?;
            {
                let mut state = lock(&session.scripts)?;
                if state.requests.contains_key(&request) {
                    return Err(fail(-1, "Duplicate script request"));
                }
                if state.requests.len() >= 64 {
                    return Err(fail(-10, "Script request limit reached"));
                }
                state.requests.insert(request, token);
            }
            let registration = Registration {
                mailbox: Arc::downgrade(&session.scripts),
                request,
            };
            let registered = match registry().lock() {
                Ok(mut registry) => {
                    registry.insert(token, registration);
                    true
                }
                Err(_) => false,
            };
            if !registered {
                lock(&session.scripts)?.requests.remove(&request);
                return Err(fail(-11, "Script registry is poisoned"));
            }
            let status =
                unsafe { evaluate(session.view.pointer, script, length, token, Some(complete)) };
            if status != 0 {
                abandon(&session.scripts, request)?;
                return Err(fail(
                    status,
                    "Servo JavaScript evaluation submission failed",
                ));
            }
            Ok(0)
        })
    })
}
/// # Safety
/// Output must address writable storage for one ScriptResult.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_next_script(
    handle: u64,
    version: u32,
    size: u32,
    output: *mut ScriptResult,
) -> i32 {
    boundary(|| {
        session_any(handle, |session| {
            if version != 1
                || size != std::mem::size_of::<ScriptResult>() as u32
                || output.is_null()
            {
                return Err(fail(-1, "Script packet ABI or output is invalid"));
            }
            let state = lock(&session.scripts)?;
            let Some(result) = state.results.front() else {
                return Ok(0);
            };
            unsafe { output.write_unaligned(result.packet) };
            Ok(1)
        })
    })
}
/// # Safety
/// Written must address a usize; output must address capacity writable bytes when non-null.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_copy_script(
    handle: u64,
    request: u64,
    output: *mut u8,
    capacity: usize,
    written: *mut usize,
) -> i32 {
    boundary(|| {
        session_any(handle, |session| {
            if written.is_null()
                || (output.is_null() && capacity != 0)
                || capacity > isize::MAX as usize
            {
                return Err(fail(-1, "Script output pointers or capacity are invalid"));
            }
            unsafe { written.write_unaligned(0) };
            let mut state = lock(&session.scripts)?;
            let Some(result) = state.results.front() else {
                return Ok(0);
            };
            if result.packet.request != request {
                return Err(fail(-1, "Script request does not match front result"));
            }
            unsafe { written.write_unaligned(result.bytes.len()) };
            if capacity < result.bytes.len() {
                return Err(fail(-7, "Script buffer is too small"));
            }
            if !result.bytes.is_empty() {
                unsafe {
                    std::ptr::copy_nonoverlapping(result.bytes.as_ptr(), output, result.bytes.len())
                };
            }
            state.results.pop_front();
            state.requests.remove(&request);
            Ok(1)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_abandon_script(handle: u64, request: u64) -> i32 {
    boundary(|| {
        session_any(handle, |session| {
            abandon(&session.scripts, request)?;
            Ok(0)
        })
    })
}
