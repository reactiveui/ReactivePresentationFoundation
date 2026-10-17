//! Actual Win32 adapter; only syscall addresses differ in deterministic tests.
use super::windows_transaction::{self, ClipboardApi, Failure, Representation, Stage};
use std::{cell::RefCell, ffi::c_void};

pub(super) type Handle = *mut c_void;
type CreateWindow = unsafe extern "system" fn(u32, *const u16, *const u16, u32,
    i32, i32, i32, i32, Handle, Handle, Handle, Handle) -> Handle;

#[derive(Clone, Copy)]
pub(super) struct WinApi {
    pub register: unsafe extern "system" fn(*const u16) -> u32,
    pub create_window: CreateWindow,
    pub destroy_window: unsafe extern "system" fn(Handle) -> i32,
    pub last_error: unsafe extern "system" fn() -> u32,
    pub set_last_error: unsafe extern "system" fn(u32),
    pub open: unsafe extern "system" fn(Handle) -> i32,
    pub open_window: unsafe extern "system" fn() -> Handle,
    pub clipboard_owner: unsafe extern "system" fn() -> Handle,
    pub window_thread_process: unsafe extern "system" fn(Handle, *mut u32) -> u32,
    pub current_process_id: unsafe extern "system" fn() -> u32,
    pub current_thread_id: unsafe extern "system" fn() -> u32,
    pub process_session_id: unsafe extern "system" fn(u32, *mut u32) -> i32,
    pub sleep: unsafe extern "system" fn(u32),
    pub empty: unsafe extern "system" fn() -> i32,
    pub allocate: unsafe extern "system" fn(u32, usize) -> Handle,
    pub lock: unsafe extern "system" fn(Handle) -> Handle,
    pub unlock: unsafe extern "system" fn(Handle) -> i32,
    pub free: unsafe extern "system" fn(Handle) -> Handle,
    pub set: unsafe extern "system" fn(u32, Handle) -> Handle,
    pub close: unsafe extern "system" fn() -> i32,
    pub current_thread: unsafe extern "system" fn() -> Handle,
    pub impersonate: unsafe extern "system" fn(Handle) -> i32,
    pub revert: unsafe extern "system" fn() -> i32,
}

pub(super) struct Owner {
    api: WinApi,
    window: Handle,
}

impl Drop for Owner {
    fn drop(&mut self) { unsafe { (self.api.destroy_window)(self.window); } }
}

struct GlobalMemory {
    api: WinApi,
    handle: Handle,
}

impl Drop for GlobalMemory {
    fn drop(&mut self) { unsafe { (self.api.free)(self.handle); } }
}

pub(super) struct WindowsClipboard<'a> {
    owners: &'a RefCell<Option<Owner>>,
    api: WinApi,
    window: Handle,
    failed_openers: Vec<String>,
}

impl<'a> WindowsClipboard<'a> {
    pub fn new(owners: &'a RefCell<Option<Owner>>, api: WinApi) -> Self {
        Self { owners, api, window: std::ptr::null_mut(), failed_openers: Vec::new() }
    }

    fn result(&self, value: i32) -> Result<(), u32> {
        if value == 0 { Err(unsafe { (self.api.last_error)() }) } else { Ok(()) }
    }

    fn window_identity(&self, window: Handle) -> String {
        if window.is_null() { return "{hwnd=0x0,identity=unavailable}".to_owned(); }
        let mut process = 0;
        let thread = unsafe { (self.api.window_thread_process)(window, &mut process) };
        let error = if thread == 0 { Some(unsafe { (self.api.last_error)() }) } else { None };
        format!("{{hwnd={:#x},thread={thread},process={process},lookup_win32={error:?}}}", window as usize)
    }

    fn open_failure_diagnostic(&self) -> String {
        // Content owner and caller are sampled only after exhaustion. Opener identities
        // were captured immediately after each failed open, before the retry wait.
        // All observations are racy and do not establish the cause of an open failure.
        // A NULL opener is inconclusive: OpenClipboard(NULL) has no window to report.
        // Clipboard content ownership is distinct from holding the clipboard open.
        let content_owner = self.window_identity(unsafe { (self.api.clipboard_owner)() });
        let caller = self.window_identity(self.window);
        let process = unsafe { (self.api.current_process_id)() };
        let thread = unsafe { (self.api.current_thread_id)() };
        let mut session = 0;
        let session = self.result(unsafe { (self.api.process_session_id)(process, &mut session) }).map(|()| session);
        format!("caller_process={process}, caller_thread={thread}, caller_session={session:?}, caller={caller}, failed_openers=[{}], sampled_content_owner={content_owner}, open_attempts={}, requested_wait_ms={}",
            self.failed_openers.join("; "),
            windows_transaction::OPEN_RETRIES + 1, windows_transaction::OPEN_RETRIES as u64 * windows_transaction::RETRY_DELAY_MS)
    }
}

impl ClipboardApi for WindowsClipboard<'_> {
    fn register(&mut self, name: &str) -> Result<u32, u32> {
        let name_bytes: Vec<u16> = name.encode_utf16().chain(std::iter::once(0)).collect();
        match unsafe { (self.api.register)(name_bytes.as_ptr()) } {
            0 => {
                let error = unsafe { (self.api.last_error)() };
                eprintln!("Windows clipboard registration failed: name={name:?}, win32={error}");
                Err(error)
            }
            format => Ok(format),
        }
    }

    fn owner(&mut self) -> Result<(), u32> {
        let mut owner = self.owners.borrow_mut();
        self.window = match owner.as_ref() {
            Some(owner) => owner.window,
            None => {
                // STATIC is predefined. HWND_MESSAGE (-3) creates no visible UI.
                let class: Vec<u16> = "STATIC\0".encode_utf16().collect();
                let null = std::ptr::null_mut();
                let window = unsafe {
                    (self.api.create_window)(0, class.as_ptr(), std::ptr::null(), 0,
                        0, 0, 0, 0, -3_isize as Handle, null, null, null)
                };
                if window.is_null() { return Err(unsafe { (self.api.last_error)() }); }
                *owner = Some(Owner { api: self.api, window });
                window
            }
        };
        Ok(())
    }

    fn open(&mut self) -> Result<(), u32> {
        let result = self.result(unsafe { (self.api.open)(self.window) });
        if let Err(error) = result {
            // Save OpenClipboard's error before any diagnostic syscall can replace it.
            let opener = self.window_identity(unsafe { (self.api.open_window)() });
            if self.failed_openers.len() <= windows_transaction::OPEN_RETRIES {
                self.failed_openers.push(format!("win32={error},opener={opener}"));
            }
        }
        result
    }
    fn wait(&mut self, milliseconds: u64) { unsafe { (self.api.sleep)(milliseconds as u32); } }
    fn empty(&mut self) -> Result<(), u32> { self.result(unsafe { (self.api.empty)() }) }

    fn write(&mut self, format: u32, bytes: &[u8], html: bool) -> Result<(), u32> {
        let envelope;
        let bytes = if html {
            envelope = html_envelope(std::str::from_utf8(bytes).map_err(|_| 13_u32)?);
            envelope.as_bytes()
        } else { bytes };
        // GMEM_MOVEABLE | GMEM_ZEROINIT, as required for SetClipboardData.
        let handle = unsafe { (self.api.allocate)(0x42, bytes.len()) };
        if handle.is_null() { return Err(unsafe { (self.api.last_error)() }); }
        let memory = GlobalMemory { api: self.api, handle };
        let pointer = unsafe { (self.api.lock)(handle) };
        if pointer.is_null() { return Err(unsafe { (self.api.last_error)() }); }
        let unlock_result = unsafe {
            std::ptr::copy_nonoverlapping(bytes.as_ptr(), pointer.cast(), bytes.len());
            // A final successful GlobalUnlock returns zero and leaves NO_ERROR.
            (self.api.set_last_error)(0);
            (self.api.unlock)(handle)
        };
        if unlock_result != 0 { return Err(33); } // ERROR_LOCK_VIOLATION: still locked.
        let error = unsafe { (self.api.last_error)() };
        if error != 0 { return Err(error); }
        if unsafe { (self.api.set)(format, handle) }.is_null() {
            return Err(unsafe { (self.api.last_error)() });
        }
        // SetClipboardData owns this fully materialized HGLOBAL after success.
        // On every earlier failure the RAII value frees our untransferred memory.
        std::mem::forget(memory);
        Ok(())
    }

    fn close(&mut self) -> Result<(), u32> {
        // Retain clipboard-win's anonymous-token hardening around CloseClipboard
        // (crbug.com/441834). As in that provider, impersonation is best effort.
        let impersonated = unsafe { (self.api.impersonate)((self.api.current_thread)()) } != 0;
        let result = self.result(unsafe { (self.api.close)() });
        if impersonated {
            if let Err(error) = self.result(unsafe { (self.api.revert)() }) {
                eprintln!("Windows clipboard token restoration failed: win32={error}");
                return result.and(Err(error));
            }
        }
        result
    }
}

fn html_envelope(fragment: &str) -> String {
    const PREFIX: &str = "<html><body><!--StartFragment-->";
    const SUFFIX: &str = "<!--EndFragment--></body></html>";
    let header = |start_html, end_html, start_fragment, end_fragment| format!(
        "Version:0.9\r\nStartHTML:{start_html:010}\r\nEndHTML:{end_html:010}\r\nStartFragment:{start_fragment:010}\r\nEndFragment:{end_fragment:010}\r\n");
    let start_html = header(0, 0, 0, 0).len();
    let start_fragment = start_html + PREFIX.len();
    let end_fragment = start_fragment + fragment.len();
    header(start_html, end_fragment + SUFFIX.len(), start_fragment, end_fragment) + PREFIX + fragment + SUFFIX
}

pub(super) fn publish(api: WinApi, owner: &RefCell<Option<Owner>>, records: &[Representation]) -> Result<(), Failure> {
    let mut clipboard = WindowsClipboard::new(owner, api);
    let result = windows_transaction::publish(&mut clipboard, records);
    if let Err(failure) = &result {
        if failure.stage == Stage::Open {
            // Failure already owns the original error; diagnostic calls cannot replace it.
            eprintln!("Windows clipboard open diagnostic: {}", clipboard.open_failure_diagnostic());
        }
    }
    result
}

#[cfg(test)]
#[path = "windows_api/tests.rs"]
mod tests;
