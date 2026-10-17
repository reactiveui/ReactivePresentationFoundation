//! Windows ABI declarations and addresses only. Executable logic is in windows_api.
use super::windows_api::{Handle, WinApi};

#[link(name = "user32")]
unsafe extern "system" {
    fn RegisterClipboardFormatW(name: *const u16) -> u32;
    fn CreateWindowExW(extended: u32, class: *const u16, title: *const u16, style: u32,
        x: i32, y: i32, width: i32, height: i32, parent: Handle, menu: Handle, instance: Handle, parameter: Handle) -> Handle;
    fn DestroyWindow(window: Handle) -> i32;
    fn OpenClipboard(window: Handle) -> i32;
    fn GetOpenClipboardWindow() -> Handle;
    fn GetClipboardOwner() -> Handle;
    fn GetWindowThreadProcessId(window: Handle, process: *mut u32) -> u32;
    fn EmptyClipboard() -> i32;
    fn SetClipboardData(format: u32, memory: Handle) -> Handle;
    fn CloseClipboard() -> i32;
}

#[link(name = "kernel32")]
unsafe extern "system" {
    fn GetLastError() -> u32;
    fn SetLastError(error: u32);
    fn Sleep(milliseconds: u32);
    fn GlobalAlloc(flags: u32, bytes: usize) -> Handle;
    fn GlobalLock(memory: Handle) -> Handle;
    fn GlobalUnlock(memory: Handle) -> i32;
    fn GlobalFree(memory: Handle) -> Handle;
    fn GetCurrentThread() -> Handle;
    fn GetCurrentProcessId() -> u32;
    fn GetCurrentThreadId() -> u32;
    fn ProcessIdToSessionId(process: u32, session: *mut u32) -> i32;
}

#[link(name = "advapi32")]
unsafe extern "system" {
    fn ImpersonateAnonymousToken(thread: Handle) -> i32;
    fn RevertToSelf() -> i32;
}

pub(super) const API: WinApi = WinApi {
    register: RegisterClipboardFormatW,
    create_window: CreateWindowExW,
    destroy_window: DestroyWindow,
    last_error: GetLastError,
    set_last_error: SetLastError,
    open: OpenClipboard,
    open_window: GetOpenClipboardWindow,
    clipboard_owner: GetClipboardOwner,
    window_thread_process: GetWindowThreadProcessId,
    current_process_id: GetCurrentProcessId,
    current_thread_id: GetCurrentThreadId,
    process_session_id: ProcessIdToSessionId,
    sleep: Sleep,
    empty: EmptyClipboard,
    allocate: GlobalAlloc,
    lock: GlobalLock,
    unlock: GlobalUnlock,
    free: GlobalFree,
    set: SetClipboardData,
    close: CloseClipboard,
    current_thread: GetCurrentThread,
    impersonate: ImpersonateAnonymousToken,
    revert: RevertToSelf,
};
