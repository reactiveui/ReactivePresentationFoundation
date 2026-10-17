use super::*;
use super::super::windows_transaction::{Format, Stage};
use std::collections::HashMap;

#[derive(Default)]
struct State {
    events: Vec<&'static str>,
    fail: Option<&'static str>,
    error: u32,
    busy: usize,
    still_locked: bool,
    revert_failure: bool,
    next: usize,
    buffers: HashMap<usize, Vec<u8>>,
    transferred: Vec<(u32, Vec<u8>)>,
    freed: Vec<usize>,
    destroyed: Vec<usize>,
    sampled_opener: usize,
    sampled_content_owner: usize,
    missing_identity: bool,
    missing_session: bool,
}

thread_local! {
    static STATE: RefCell<State> = RefCell::new(State::default());
}

fn event(name: &'static str) -> bool {
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        state.events.push(name);
        if state.fail == Some(name) { state.error = 123; true } else { false }
    })
}

fn reset(fail: Option<&'static str>) {
    STATE.with(|state| *state.borrow_mut() = State { fail, ..State::default() });
}

unsafe extern "system" fn register(name: *const u16) -> u32 {
    let mut length = 0;
    while unsafe { *name.add(length) } != 0 { length += 1; }
    let name = String::from_utf16(unsafe { std::slice::from_raw_parts(name, length) }).unwrap();
    assert!(name == "Rich Text Format" || name == "HTML Format" || name == "日本語 λ");
    if event("register") { 0 } else { 0xc001 }
}

unsafe extern "system" fn create_window(extended: u32, class: *const u16, title: *const u16, style: u32,
    x: i32, y: i32, width: i32, height: i32, parent: Handle, menu: Handle, instance: Handle, parameter: Handle) -> Handle {
    assert_eq!((extended, style, x, y, width, height), (0, 0, 0, 0, 0, 0));
    assert_eq!(unsafe { std::slice::from_raw_parts(class, 7) }, "STATIC\0".encode_utf16().collect::<Vec<_>>());
    assert!(title.is_null() && menu.is_null() && instance.is_null() && parameter.is_null());
    assert_eq!(parent as isize, -3);
    if event("create") { std::ptr::null_mut() } else { 42_usize as Handle }
}

unsafe extern "system" fn destroy_window(window: Handle) -> i32 {
    STATE.with(|state| state.borrow_mut().destroyed.push(window as usize));
    event("destroy");
    1
}

unsafe extern "system" fn last_error() -> u32 {
    event("error");
    STATE.with(|state| state.borrow().error)
}

unsafe extern "system" fn set_last_error(error: u32) {
    STATE.with(|state| state.borrow_mut().error = error);
}

unsafe extern "system" fn open(window: Handle) -> i32 {
    assert_eq!(window as usize, 42);
    if event("open") { return 0; }
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        if state.busy > 0 { state.busy -= 1; state.error = 5; 0 } else { 1 }
    })
}

unsafe extern "system" fn open_window() -> Handle {
    event("open_window");
    STATE.with(|state| state.borrow().sampled_opener as Handle)
}

unsafe extern "system" fn clipboard_owner() -> Handle {
    event("clipboard_owner");
    STATE.with(|state| state.borrow().sampled_content_owner as Handle)
}

unsafe extern "system" fn window_thread_process(window: Handle, process: *mut u32) -> u32 {
    assert!(!window.is_null());
    event("window_identity");
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        if state.missing_identity { state.error = 1400; return 0; }
        unsafe { *process = 200 + window as usize as u32; }
        100 + window as usize as u32
    })
}

unsafe extern "system" fn current_process_id() -> u32 { event("process_id"); 242 }
unsafe extern "system" fn current_thread_id() -> u32 { event("thread_id"); 142 }

unsafe extern "system" fn process_session_id(process: u32, session: *mut u32) -> i32 {
    assert_eq!(process, 242);
    event("session_id");
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        if state.missing_session { state.error = 87; return 0; }
        unsafe { *session = 3; }
        1
    })
}

unsafe extern "system" fn sleep(milliseconds: u32) {
    assert_eq!(milliseconds, 10);
    event("sleep");
}

unsafe extern "system" fn empty() -> i32 { i32::from(!event("empty")) }

unsafe extern "system" fn allocate(flags: u32, bytes: usize) -> Handle {
    assert_eq!(flags, 0x42);
    if event("allocate") { return std::ptr::null_mut(); }
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        state.next += 1;
        let handle = state.next;
        state.buffers.insert(handle, vec![0; bytes]);
        handle as Handle
    })
}

unsafe extern "system" fn lock(handle: Handle) -> Handle {
    if event("lock") { return std::ptr::null_mut(); }
    STATE.with(|state| state.borrow_mut().buffers.get_mut(&(handle as usize)).unwrap().as_mut_ptr().cast())
}

unsafe extern "system" fn unlock(handle: Handle) -> i32 {
    assert!(STATE.with(|state| state.borrow().buffers.contains_key(&(handle as usize))));
    event("unlock");
    STATE.with(|state| i32::from(state.borrow().still_locked))
}

unsafe extern "system" fn free(handle: Handle) -> Handle {
    event("free");
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        assert!(state.buffers.remove(&(handle as usize)).is_some(), "double free or freed Windows-owned memory");
        state.freed.push(handle as usize);
    });
    std::ptr::null_mut()
}

unsafe extern "system" fn set(format: u32, handle: Handle) -> Handle {
    if event("set") { return std::ptr::null_mut(); }
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        let bytes = state.buffers.remove(&(handle as usize)).expect("publication requires an owned allocation");
        state.transferred.push((format, bytes));
    });
    handle
}

unsafe extern "system" fn close() -> i32 { i32::from(!event("close")) }

unsafe extern "system" fn current_thread() -> Handle { -2_isize as Handle }

unsafe extern "system" fn impersonate(thread: Handle) -> i32 {
    assert_eq!(thread as isize, -2);
    i32::from(!event("impersonate"))
}

unsafe extern "system" fn revert() -> i32 {
    event("revert");
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        if state.revert_failure { state.error = 456; 0 } else { 1 }
    })
}

const API: WinApi = WinApi {
    register, create_window, destroy_window, last_error, set_last_error, open, sleep,
    open_window, clipboard_owner, window_thread_process, current_process_id, current_thread_id, process_session_id,
    empty, allocate, lock, unlock, free, set, close, current_thread, impersonate, revert,
};

fn records() -> Vec<Representation> {
    vec![
        Representation { format: Format::Standard(13), bytes: vec![0x3b, 0x03, 0, 0], html: false },
        Representation { format: Format::Registered("Rich Text Format".to_owned()), bytes: b"{\\rtf1 hi}".to_vec(), html: false },
        Representation { format: Format::Registered("HTML Format".to_owned()), bytes: "<b>日本語 λ 🙂</b>".as_bytes().to_vec(), html: true },
        Representation { format: Format::Standard(17), bytes: vec![0, 0xff, 0x80], html: false },
    ]
}

#[test]
fn actual_adapter_publishes_exact_text_rtf_binary_and_byte_offset_html_without_freeing_transferred_memory() {
    reset(None);
    let owner = RefCell::new(None);
    assert_eq!(publish(API, &owner, &records()), Ok(()));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.transferred.len(), 4);
        assert_eq!(state.transferred[0], (13, vec![0x3b, 0x03, 0, 0]));
        assert_eq!(state.transferred[1], (0xc001, b"{\\rtf1 hi}".to_vec()));
        assert_eq!(state.transferred[3], (17, vec![0, 0xff, 0x80]));
        assert!(state.freed.is_empty());
        assert!(state.buffers.is_empty());
        assert!(state.destroyed.is_empty());
        let html = &state.transferred[2].1;
        let value = std::str::from_utf8(html).unwrap();
        let offset = |key| value.lines().find_map(|line| line.strip_prefix(key)).unwrap().parse::<usize>().unwrap();
        assert_eq!(&html[offset("StartFragment:")..offset("EndFragment:")], "<b>日本語 λ 🙂</b>".as_bytes());
        assert_eq!(&html[offset("StartHTML:")..offset("EndHTML:")], "<html><body><!--StartFragment--><b>日本語 λ 🙂</b><!--EndFragment--></body></html>".as_bytes());
        assert_eq!(offset("EndHTML:"), html.len());
        assert_eq!(state.events.iter().filter(|event| **event == "open").count(), 1);
        assert_eq!(state.events.iter().filter(|event| **event == "empty").count(), 1);
        assert_eq!(state.events.iter().filter(|event| **event == "close").count(), 1);
    });
    drop(owner);
    STATE.with(|state| assert_eq!(state.borrow().destroyed, [42]));
}

#[test]
fn owner_is_reused_after_transaction_and_failed_creation_is_retryable() {
    reset(Some("create"));
    let owner = RefCell::new(None);
    assert_eq!(publish(API, &owner, &records()).unwrap_err().stage, Stage::Owner);
    assert!(owner.borrow().is_none());
    STATE.with(|state| state.borrow_mut().fail = None);
    assert_eq!(publish(API, &owner, &[]), Ok(()));
    assert_eq!(publish(API, &owner, &[]), Ok(()));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.events.iter().filter(|event| **event == "create").count(), 2);
        assert!(state.destroyed.is_empty());
    });
}

#[test]
fn real_registration_wrapper_preserves_unicode_and_reports_immediate_error() {
    reset(None);
    let owner = RefCell::new(None);
    let mut api = WindowsClipboard::new(&owner, API);
    assert_eq!(api.register("日本語 λ"), Ok(0xc001));
    STATE.with(|state| state.borrow_mut().fail = Some("register"));
    assert_eq!(api.register("日本語 λ"), Err(123));
    STATE.with(|state| assert_eq!(state.borrow().events, ["register", "register", "error"]));
}

#[test]
fn each_syscall_failure_has_correct_stage_error_cleanup_and_no_false_success() {
    for (operation, stage, freed) in [
        ("register", Stage::Register, 0), ("create", Stage::Owner, 0),
        ("open", Stage::Open, 0), ("empty", Stage::Empty, 0),
        ("allocate", Stage::Write, 0), ("lock", Stage::Write, 1),
        ("unlock", Stage::Write, 1), ("set", Stage::Write, 1), ("close", Stage::Close, 0),
    ] {
        reset(Some(operation));
        let owner = RefCell::new(None);
        let failure = publish(API, &owner, &records()).unwrap_err();
        assert_eq!((failure.stage, failure.os_error), (stage, 123), "{operation}");
        STATE.with(|state| {
            let state = state.borrow();
            assert_eq!(state.freed.len(), freed, "{operation}");
            assert!(state.buffers.is_empty(), "leaked allocation at {operation}");
            assert_eq!(state.transferred.len(), if operation == "close" { 4 } else { 0 }, "{operation}");
            let opened = !["register", "create", "open"].contains(&operation);
            assert_eq!(state.events.iter().filter(|event| **event == "close").count(), usize::from(opened));
            if operation == "open" {
                assert_eq!(state.events.iter().filter(|event| **event == "open").count(), 11);
                assert_eq!(state.events.iter().filter(|event| **event == "sleep").count(), 10);
            }
        });
        drop(owner);
    }
}

#[test]
fn still_locked_storage_is_never_transferred_and_invalid_html_never_allocates() {
    reset(None);
    let owner = RefCell::new(None);
    let mut api = WindowsClipboard::new(&owner, API);
    STATE.with(|state| state.borrow_mut().still_locked = true);
    assert_eq!(api.write(13, b"text", false), Err(33));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.freed.len(), 1);
        assert!(state.transferred.is_empty());
        assert!(state.buffers.is_empty());
    });
    reset(None);
    assert_eq!(api.write(0xc001, &[0xff], true), Err(13));
    STATE.with(|state| assert!(state.borrow().events.is_empty()));
}

#[test]
fn contention_uses_real_sleep_abi_parameter_and_succeeds_on_final_attempt() {
    reset(None);
    STATE.with(|state| state.borrow_mut().busy = 10);
    let owner = RefCell::new(None);
    assert_eq!(publish(API, &owner, &records()), Ok(()));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.events.iter().filter(|event| **event == "open").count(), 11);
        assert_eq!(state.events.iter().filter(|event| **event == "sleep").count(), 10);
        assert_eq!(state.transferred.len(), 4);
        assert!(state.freed.is_empty());
    });
}

#[test]
fn close_retains_optional_impersonation_and_restores_token_even_after_failure() {
    for (fail, revert_failure, expected, reverts) in [
        (Some("impersonate"), false, Ok(()), 0),
        (None, true, Err(456), 1),
        (Some("close"), true, Err(123), 1),
        (Some("close"), false, Err(123), 1),
    ] {
        reset(fail);
        STATE.with(|state| state.borrow_mut().revert_failure = revert_failure);
        let owner = RefCell::new(None);
        let mut api = WindowsClipboard::new(&owner, API);
        assert_eq!(api.close(), expected);
        STATE.with(|state| {
            let state = state.borrow();
            assert_eq!(state.events[0], "impersonate");
            assert_eq!(state.events[1], "close");
            assert_eq!(state.events.iter().filter(|event| **event == "revert").count(), reverts);
        });
    }
}

#[test]
fn packet_entry_prepares_real_text_and_html_and_reports_transaction_failures() {
    use super::super::windows_packet;
    let input = [
        ("UnicodeText".to_owned(), "λ 🙂".as_bytes().to_vec()),
        ("HTML Format".to_owned(), "<b>λ 🙂</b>".as_bytes().to_vec()),
    ];
    reset(None);
    let owner = RefCell::new(None);
    assert_eq!(windows_packet::publish(API, &owner, &input), Ok(()));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.transferred[0], (13, vec![187, 3, 32, 0, 61, 216, 66, 222, 0, 0]));
        let html = &state.transferred[1].1;
        let value = std::str::from_utf8(html).unwrap();
        let offset = |key| value.lines().find_map(|line| line.strip_prefix(key)).unwrap().parse::<usize>().unwrap();
        assert_eq!(&html[offset("StartFragment:")..offset("EndFragment:")], "<b>λ 🙂</b>".as_bytes());
    });
    drop(owner);
    reset(Some("empty"));
    let owner = RefCell::new(None);
    assert_eq!(windows_packet::publish(API, &owner, &input), Err(Stage::Empty as i32));
    STATE.with(|state| assert!(state.borrow().transferred.is_empty()));
}

#[test]
fn packet_entry_rejects_late_malformed_data_without_any_win32_call() {
    use super::super::windows_packet;
    for name in ["Text", "UnicodeText", "HTML Format", "Rich Text Format", "Bitmap"] {
        reset(None);
        let owner = RefCell::new(None);
        let input = [
            ("UnicodeText".to_owned(), b"already prepared".to_vec()),
            (name.to_owned(), vec![255]),
        ];
        assert_eq!(windows_packet::publish(API, &owner, &input), Err(-1), "{name}");
        assert!(owner.borrow().is_none());
        STATE.with(|state| assert!(state.borrow().events.is_empty()));
    }
}

#[test]
fn open_diagnostic_distinguishes_caller_opener_content_owner_and_session() {
    reset(None);
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        state.sampled_opener = 43;
        state.sampled_content_owner = 44;
    });
    let owner = RefCell::new(None);
    let mut api = WindowsClipboard::new(&owner, API);
    api.owner().unwrap();
    STATE.with(|state| state.borrow_mut().busy = 1);
    assert_eq!(api.open(), Err(5));
    // Changing the opener after the failure must not change the recorded identity.
    STATE.with(|state| state.borrow_mut().sampled_opener = 99);
    assert_eq!(api.open_failure_diagnostic(), "caller_process=242, caller_thread=142, caller_session=Ok(3), caller={hwnd=0x2a,thread=142,process=242,lookup_win32=None}, failed_openers=[win32=5,opener={hwnd=0x2b,thread=143,process=243,lookup_win32=None}], sampled_content_owner={hwnd=0x2c,thread=144,process=244,lookup_win32=None}, open_attempts=11, requested_wait_ms=100");
    STATE.with(|state| assert_eq!(state.borrow().events, ["create", "open", "error", "open_window", "window_identity", "clipboard_owner", "window_identity", "window_identity", "process_id", "thread_id", "session_id"]));
}

#[test]
fn open_diagnostic_preserves_unknown_and_failed_observations_without_inventing_owner() {
    reset(None);
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        state.missing_identity = true;
        state.missing_session = true;
    });
    let owner = RefCell::new(None);
    let mut api = WindowsClipboard::new(&owner, API);
    api.owner().unwrap();
    STATE.with(|state| state.borrow_mut().busy = 1);
    assert_eq!(api.open(), Err(5));
    assert_eq!(api.open_failure_diagnostic(), "caller_process=242, caller_thread=142, caller_session=Err(87), caller={hwnd=0x2a,thread=0,process=0,lookup_win32=Some(1400)}, failed_openers=[win32=5,opener={hwnd=0x0,identity=unavailable}], sampled_content_owner={hwnd=0x0,identity=unavailable}, open_attempts=11, requested_wait_ms=100");
    STATE.with(|state| assert_eq!(state.borrow().events, ["create", "open", "error", "open_window", "clipboard_owner", "window_identity", "error", "process_id", "thread_id", "session_id", "error"]));
}

#[test]
fn exhausted_open_reports_once_preserves_error_and_does_not_mutate_clipboard() {
    reset(None);
    STATE.with(|state| {
        let mut state = state.borrow_mut();
        state.busy = 11;
        state.missing_identity = true;
        state.missing_session = true;
    });
    let owner = RefCell::new(None);
    let failure = publish(API, &owner, &records()).unwrap_err();
    assert_eq!((failure.stage, failure.os_error, failure.format, failure.close_error), (Stage::Open, 5, None, None));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.events.iter().filter(|event| **event == "open").count(), 11);
        assert_eq!(state.events.iter().filter(|event| **event == "sleep").count(), 10);
        assert_eq!(state.events.iter().filter(|event| **event == "open_window").count(), 11);
        assert_eq!(state.events.iter().filter(|event| **event == "session_id").count(), 1);
        assert!(!state.events.iter().any(|event| ["empty", "allocate", "close", "impersonate"].contains(event)));
        assert!(state.transferred.is_empty());
        assert!(state.buffers.is_empty());
    });
}

#[test]
fn successful_or_non_open_failure_does_not_sample_open_diagnostics() {
    for failure in [None, Some("register"), Some("create"), Some("empty"), Some("allocate"), Some("close")] {
        reset(failure);
        let owner = RefCell::new(None);
        assert_eq!(publish(API, &owner, &records()).is_err(), failure.is_some());
        STATE.with(|state| assert!(!state.borrow().events.iter().any(|event| ["open_window", "clipboard_owner", "window_identity", "process_id", "thread_id", "session_id"].contains(event))));
    }
}

#[test]
fn failed_opener_history_is_ordered_bounded_and_preserves_original_errors() {
    reset(Some("open"));
    let owner = RefCell::new(None);
    let mut api = WindowsClipboard::new(&owner, API);
    api.owner().unwrap();
    for attempt in 0..windows_transaction::OPEN_RETRIES + 2 {
        STATE.with(|state| {
            let mut state = state.borrow_mut();
            state.sampled_opener = 43 + attempt;
            state.missing_identity = attempt == 1;
        });
        assert_eq!(api.open(), Err(123));
        // Identity lookup errors cannot replace the failed OpenClipboard error.
        if attempt == 1 {
            assert_eq!(api.failed_openers[1], "win32=123,opener={hwnd=0x2c,thread=0,process=0,lookup_win32=Some(1400)}");
        }
    }
    assert_eq!(api.failed_openers.len(), windows_transaction::OPEN_RETRIES + 1);
    assert_eq!(api.failed_openers[0], "win32=123,opener={hwnd=0x2b,thread=143,process=243,lookup_win32=None}");
    assert_eq!(api.failed_openers[10], "win32=123,opener={hwnd=0x35,thread=153,process=253,lookup_win32=None}");
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(state.events.iter().filter(|event| **event == "open_window").count(), 12);
        assert!(!state.events.contains(&"clipboard_owner"));
        assert!(!state.events.contains(&"session_id"));
        let mut events = state.events[1..].iter().copied();
        for attempt in 0..12 {
            assert_eq!(events.next(), Some("open"));
            assert_eq!(events.next(), Some("error"));
            assert_eq!(events.next(), Some("open_window"));
            assert_eq!(events.next(), Some("window_identity"));
            if attempt == 1 { assert_eq!(events.next(), Some("error")); }
        }
        assert_eq!(events.next(), None);
    });
}

#[test]
fn transient_open_failure_samples_before_sleep_without_exhaustion_diagnostics() {
    reset(None);
    STATE.with(|state| state.borrow_mut().busy = 1);
    let owner = RefCell::new(None);
    assert_eq!(publish(API, &owner, &[]), Ok(()));
    STATE.with(|state| {
        let state = state.borrow();
        assert_eq!(&state.events[..6], ["create", "open", "error", "open_window", "sleep", "open"]);
        assert!(!state.events.contains(&"clipboard_owner"));
        assert!(!state.events.contains(&"session_id"));
        assert_eq!(state.events.iter().filter(|event| **event == "open_window").count(), 1);
    });
}
