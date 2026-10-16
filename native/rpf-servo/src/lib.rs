// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.

//! Independently authored, experimental bridge to the Servo v0.7.0 C API.
use libloading::Library;
use std::cell::RefCell;
use std::collections::{HashMap, VecDeque};
use std::ffi::{CString, c_char, c_void};
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::path::{Path, PathBuf};
use std::ptr;
use std::rc::{Rc, Weak};
use std::sync::atomic::{AtomicBool, AtomicU64, Ordering};
use std::sync::{Mutex, OnceLock};
use std::thread::{self, ThreadId};
mod dialogs;
mod input;
pub use input::KeyboardInput;
mod navigation;
mod popups;
mod scripting;
mod text_input;
pub use scripting::ScriptResult;

type Handle = *mut c_void;
type Free = unsafe extern "C" fn(Handle);
type FrameCallback = unsafe extern "C" fn(*const u8, u32, u32, i32, Handle);
type Result<T> = std::result::Result<T, (i32, String)>;
const MAX_EVENTS: usize = 256;
type Resize = unsafe extern "C" fn(Handle, u32, u32, f32) -> i32;
type HistoryFlags = unsafe extern "C" fn(Handle) -> i32;
type Traverse = unsafe extern "C" fn(Handle, i32) -> i32;
type Reload = unsafe extern "C" fn(Handle) -> i32;
type CurrentUrl = unsafe extern "C" fn(Handle, *mut u8, usize) -> isize;

#[repr(C)]
struct Delegate {
    user_data: Handle,
    load: Option<unsafe extern "C" fn(Handle, i32, Handle)>,
    frame: Option<unsafe extern "C" fn(Handle, Handle)>,
}

#[repr(C)]
#[derive(Clone, Copy)]
pub struct Event {
    version: u32,
    kind: u32,
    status: i32,
    width: u32,
    height: u32,
    sequence: u32,
    byte_length: u64,
}

// Function pointer types follow only the pinned upstream public declarations.
struct Api {
    dialog_enable: Option<dialogs::Enable>,
    dialog_next: Option<dialogs::Next>,
    dialog_respond: Option<dialogs::Respond>,
    popup_enable: Option<popups::Enable>,
    popup_take: Option<popups::Take>,
    popup_pending: Option<popups::Pending>,
    is_closed: Option<popups::IsClosed>,
    external_keyboard: Option<text_input::ExternalKeyboard>,
    text_commit: Option<text_input::CommitText>,
    clear_text: Option<text_input::ClearText>,
    navigation_create: Option<navigation::Create>,
    navigation_next: Option<navigation::Next>,
    navigation_respond: Option<navigation::Respond>,
    navigation_enable: Option<navigation::Enable>,
    load_headers: Option<navigation::LoadHeaders>,
    load_request: Option<navigation::LoadRequest>,
    load_target_navigation: Option<navigation::LoadTargetNavigation>,
    reload_no_cache: Option<Reload>,
    reload_navigation: Option<navigation::ReloadNavigation>,
    focus: Option<input::Focus>,
    pointer: Option<input::Pointer>,
    wheel: Option<input::Wheel>,
    pointer_with_modifiers: Option<input::PointerWithModifiers>,
    wheel_with_modifiers: Option<input::WheelWithModifiers>,
    keyboard: Option<input::Keyboard>,
    composition: Option<input::Composition>,
    evaluate: Option<scripting::Evaluate>,
    _library: Library,
    resize: Option<Resize>,
    history_flags: Option<HistoryFlags>,
    traverse: Option<Traverse>,
    reload: Option<Reload>,
    current_url: Option<CurrentUrl>,
    builder_create: unsafe extern "C" fn() -> Handle,
    builder_build: unsafe extern "C" fn(Handle) -> Handle,
    builder_free: Free,
    servo_free: Free,
    spin: unsafe extern "C" fn(Handle),
    context_create: unsafe extern "C" fn(u32, u32) -> Handle,
    context_free: Free,
    view_builder_create: unsafe extern "C" fn(Handle, Handle) -> Handle,
    view_builder_delegate: unsafe extern "C" fn(Handle, Delegate),
    view_builder_build: unsafe extern "C" fn(Handle) -> Handle,
    view_builder_free: Free,
    view_free: Free,
    setup_logging: unsafe extern "C" fn(Handle),
    load: unsafe extern "C" fn(Handle, *const c_char) -> i32,
    paint: unsafe extern "C" fn(Handle),
    capture_live: unsafe extern "C" fn(Handle, Option<FrameCallback>, Handle) -> i32,
}

impl Api {
    unsafe fn load(path: &Path) -> Result<&'static Self> {
        let path = path
            .canonicalize()
            .map_err(|error| (-2, format!("Cannot resolve Servo engine path: {error}")))?;
        let mut engines = ENGINES
            .get_or_init(|| Mutex::new(HashMap::new()))
            .lock()
            .map_err(|_| fail(-11, "Engine cache is poisoned"))?;
        if let Some(api) = engines.get(&path) {
            return Ok(*api);
        }
        // Validation failures release the library without calling any engine
        // API. Successful resolution pins one library per canonical path.
        let library = unsafe { Library::new(&path) }
            .map_err(|error| (-2, format!("Cannot load Servo engine: {error}")))?;
        unsafe fn symbol<T: Copy>(library: &Library, name: &[u8]) -> Result<T> {
            unsafe { library.get::<T>(name) }
                .map(|value| *value)
                .map_err(|error| {
                    (
                        -3,
                        format!(
                            "Missing Servo export {}: {error}",
                            String::from_utf8_lossy(name)
                        ),
                    )
                })
        }
        macro_rules! get {
            ($name:literal) => {
                unsafe { symbol(&library, concat!($name, "\0").as_bytes())? }
            };
        }
        macro_rules! optional {
            ($name:literal) => {
                unsafe { library.get(concat!($name, "\0").as_bytes()) }
                    .ok()
                    .map(|value| *value)
            };
        }
        // Both the API and library stay resident for process lifetime.
        let api = Self {
            dialog_enable: optional!("rpf_servo_engine_dialog_enable"),
            dialog_next: optional!("rpf_servo_engine_dialog_next"),
            dialog_respond: optional!("rpf_servo_engine_dialog_respond"),
            popup_enable: optional!("rpf_servo_engine_popup_enable"),
            popup_take: optional!("rpf_servo_engine_popup_take"),
            popup_pending: optional!("rpf_servo_engine_popup_pending"),
            is_closed: optional!("rpf_servo_engine_is_closed"),
            external_keyboard: optional!("rpf_servo_engine_external_keyboard"),
            text_commit: optional!("rpf_servo_engine_commit_text"),
            clear_text: optional!("rpf_servo_engine_clear_text"),
            navigation_create: optional!("rpf_servo_engine_navigation_create"),
            navigation_next: optional!("rpf_servo_engine_navigation_next"),
            navigation_respond: optional!("rpf_servo_engine_navigation_respond"),
            navigation_enable: optional!("rpf_servo_engine_navigation_enable"),
            load_headers: optional!("rpf_servo_engine_load_headers"),
            load_request: optional!("rpf_servo_engine_load_request"),
            load_target_navigation: optional!("rpf_servo_engine_load_target_navigation"),
            reload_no_cache: optional!("rpf_servo_engine_reload_no_cache"),
            reload_navigation: optional!("rpf_servo_engine_reload_navigation"),
            focus: optional!("rpf_servo_engine_focus"),
            pointer: optional!("rpf_servo_engine_pointer"),
            wheel: optional!("rpf_servo_engine_wheel"),
            pointer_with_modifiers: optional!("rpf_servo_engine_pointer_with_modifiers"),
            wheel_with_modifiers: optional!("rpf_servo_engine_wheel_with_modifiers"),
            keyboard: optional!("rpf_servo_engine_keyboard"),
            composition: optional!("rpf_servo_engine_composition"),
            evaluate: optional!("rpf_servo_engine_evaluate"),
            resize: optional!("rpf_servo_engine_resize"),
            history_flags: optional!("rpf_servo_engine_history_flags"),
            traverse: optional!("rpf_servo_engine_traverse"),
            reload: optional!("rpf_servo_engine_reload"),
            current_url: optional!("rpf_servo_engine_current_url"),
            builder_create: get!("servo_builder_create"),
            builder_build: get!("servo_builder_build"),
            builder_free: get!("servo_builder_free"),
            servo_free: get!("servo_free"),
            spin: get!("servo_spin_event_loop"),
            context_create: get!("servo_rendering_context_create_software"),
            context_free: get!("servo_rendering_context_free"),
            view_builder_create: get!("servo_webview_builder_create"),
            view_builder_delegate: get!("servo_webview_builder_set_delegate"),
            view_builder_build: get!("servo_webview_builder_build"),
            view_builder_free: get!("servo_webview_builder_free"),
            view_free: get!("servo_webview_free"),
            setup_logging: get!("servo_setup_logging"),
            load: get!("servo_webview_load"),
            paint: get!("servo_webview_paint"),
            capture_live: get!("rpf_servo_engine_capture_live"),
            _library: library,
        };
        let api: &'static Self = Box::leak(Box::new(api));
        engines.insert(path, api);
        Ok(api)
    }
}

struct Owned {
    pointer: Handle,
    free: Free,
}
impl Owned {
    fn take(&mut self) -> Handle {
        std::mem::replace(&mut self.pointer, ptr::null_mut())
    }
}
impl Drop for Owned {
    fn drop(&mut self) {
        if !self.pointer.is_null() {
            unsafe { (self.free)(self.pointer) };
        }
    }
}

#[derive(Default)]
struct Inbox {
    closed: bool,
    initial_ready: bool,
    events: VecDeque<Event>,
    pixels: Option<Vec<u8>>,
    dirty: bool,
    sequence: u32,
    overflow: bool,
    callback_panic: bool,
}
impl Inbox {
    fn event(&mut self, kind: u32, status: i32, width: u32, height: u32, length: usize) {
        if self.events.len() >= MAX_EVENTS {
            self.overflow = true;
            return;
        }
        self.sequence = self.sequence.wrapping_add(1);
        self.events.push_back(Event {
            version: 1,
            kind,
            status,
            width,
            height,
            sequence: self.sequence,
            byte_length: length as u64,
        });
    }
    fn check(&mut self) -> Result<()> {
        if std::mem::take(&mut self.callback_panic) {
            return Err((-11, "Adapter callback panicked".into()));
        }
        if std::mem::take(&mut self.overflow) {
            return Err((
                -10,
                "Servo event queue overflow; notifications were lost".into(),
            ));
        }
        Ok(())
    }
}

struct Session {
    scripts: std::sync::Arc<Mutex<scripting::ScriptMailbox>>,
    id: u64,
    api: &'static Api,
    runtime: Rc<Runtime>,
    view: Owned,
    inbox: Rc<RefCell<Inbox>>,
    pending_url: Option<CString>,
    pending_headers: Option<Vec<u8>>,
    pending_navigation: Option<navigation::PendingRequest>,
}
struct Runtime {
    api: &'static Api,
    servo: Owned,
}
impl Session {
    fn refresh_closed(&mut self) -> Result<bool> {
        if self.inbox.borrow().closed {
            return Ok(true);
        }
        let Some(is_closed) = self.api.is_closed else {
            return Ok(false);
        };
        let status = unsafe { is_closed(self.id) };
        engine_status(status, "closed state query")?;
        if status > 1 {
            return Err(fail(-8, "Invalid Servo closed state"));
        }
        if status == 1 {
            let mut inbox = self.inbox.borrow_mut();
            inbox.closed = true;
            inbox.dirty = false;
            inbox.pixels = None;
            inbox.events.retain(|event| event.kind != 2);
            self.pending_url = None;
            self.pending_headers = None;
            self.pending_navigation = None;
            scripting::close(&self.scripts);
        }
        Ok(status == 1)
    }
}
impl Runtime {
    fn acquire(api: &'static Api) -> Result<Rc<Self>> {
        // The loader can map hard links to the same module while the path cache
        // contains distinct Api records. Its pinned export identifies the
        // actual process-global engine, rather than a path-cache allocation.
        let key = api.builder_build as usize;
        let mut owners = RUNTIME_OWNERS
            .get_or_init(|| Mutex::new(HashMap::new()))
            .lock()
            .map_err(|_| fail(-11, "Runtime owner registry is poisoned"))?;
        let current = thread::current().id();
        if let Some(owner) = owners.get(&key) {
            if *owner != current {
                return Err(fail(-5, "Servo runtime belongs to another thread"));
            }
            return RUNTIMES
                .with(|runtimes| runtimes.borrow().get(&key).cloned())
                .ok_or_else(|| {
                    fail(
                        -5,
                        "Servo runtime has shut down; initialized engines cannot restart",
                    )
                });
        }
        let mut builder = Owned {
            pointer: unsafe { (api.builder_create)() },
            free: api.builder_free,
        };
        if builder.pointer.is_null() {
            return Err(fail(-8, "Servo builder creation failed"));
        }
        let servo = Owned {
            pointer: unsafe { (api.builder_build)(builder.take()) },
            free: api.servo_free,
        };
        if servo.pointer.is_null() {
            return Err(fail(-8, "Servo creation failed"));
        }
        let runtime = Rc::new(Self { api, servo });
        // Servo process-global options cannot be initialized a second time.
        // Pin the runtime before any fallible WebView setup and retain ownership
        // permanently even after the thread-local runtime is destroyed.
        owners.insert(key, current);
        RUNTIMES.with(|runtimes| runtimes.borrow_mut().insert(key, runtime.clone()));
        Ok(runtime)
    }
    fn pump(&self) {
        unsafe { (self.api.spin)(self.servo.pointer) };
    }
}
impl Drop for Runtime {
    fn drop(&mut self) {
        let servo = self.servo.take();
        if !servo.is_null() {
            unsafe { (self.api.servo_free)(servo) };
        }
        // All remaining sessions keep their own callback mailboxes alive.
    }
}
impl Drop for Session {
    fn drop(&mut self) {
        scripting::close(&self.scripts);
        if let Some(owners) = OWNERS.get()
            && let Ok(mut owners) = owners.lock()
        {
            owners.remove(&self.id);
        }
        {
            let mut inbox = self.inbox.borrow_mut();
            inbox.closed = true;
            inbox.events.clear();
            inbox.pixels = None;
        }
        // Callback memory survives view release. Later callbacks resolve an
        // expired opaque token instead of accessing released storage.
        let view = self.view.take();
        if !view.is_null() {
            unsafe { (self.api.view_free)(view) };
        }
        let _ = INBOXES.try_with(|inboxes| inboxes.borrow_mut().remove(&self.id));
    }
}

thread_local! {
    static RUNTIMES: RefCell<HashMap<usize, Rc<Runtime>>> = RefCell::new(HashMap::new());
    static INBOXES: RefCell<HashMap<u64, Weak<RefCell<Inbox>>>> = RefCell::new(HashMap::new());
    static SESSIONS: RefCell<HashMap<u64, Box<Session>>> = RefCell::new(HashMap::new());
    static ERROR: RefCell<CString> = RefCell::new(CString::default());
}
static OWNERS: OnceLock<Mutex<HashMap<u64, ThreadId>>> = OnceLock::new();
static ENGINES: OnceLock<Mutex<HashMap<PathBuf, &'static Api>>> = OnceLock::new();
static RUNTIME_OWNERS: OnceLock<Mutex<HashMap<usize, ThreadId>>> = OnceLock::new();
static NEXT_HANDLE: AtomicU64 = AtomicU64::new(1);
// Experimental opt-in diagnostics initialize Servo's process-global logger
// once, only when RPF_SERVO_DIAGNOSTICS is exactly "1".
static LOGGING_INITIALIZED: AtomicBool = AtomicBool::new(false);

fn allocate_handle() -> Result<u64> {
    let mut current = NEXT_HANDLE.load(Ordering::Relaxed);
    loop {
        let next = current
            .checked_add(1)
            .ok_or_else(|| fail(-8, "Handle identifiers exhausted"))?;
        match NEXT_HANDLE.compare_exchange_weak(current, next, Ordering::Relaxed, Ordering::Relaxed)
        {
            Ok(_) => return Ok(current),
            Err(actual) => current = actual,
        }
    }
}

fn fail(code: i32, message: impl Into<String>) -> (i32, String) {
    (code, message.into())
}

/// Releases the current thread's engines after every view has closed.
/// Servo's process-global options prevent restarting these engines afterward.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_shutdown_thread() -> i32 {
    boundary(|| {
        if SESSIONS.with(|sessions| !sessions.borrow().is_empty()) {
            return Err(fail(
                -6,
                "Close every Servo view before shutting down its runtime",
            ));
        }
        let runtimes = RUNTIMES.with(|runtimes| std::mem::take(&mut *runtimes.borrow_mut()));
        drop(runtimes);
        Ok(0)
    })
}
fn boundary(action: impl FnOnce() -> Result<i32>) -> i32 {
    match catch_unwind(AssertUnwindSafe(action)) {
        Ok(Ok(status)) => status,
        result => {
            let (code, message) = match result {
                Ok(Err(error)) => error,
                _ => fail(-11, "Adapter panicked"),
            };
            ERROR.with(|slot| {
                *slot.borrow_mut() = CString::new(message.replace('\0', " ")).unwrap_or_default()
            });
            code
        }
    }
}
fn owner(handle: u64) -> Result<()> {
    let owners = OWNERS
        .get_or_init(|| Mutex::new(HashMap::new()))
        .lock()
        .map_err(|_| fail(-11, "Handle registry is poisoned"))?;
    match owners.get(&handle) {
        None => Err(fail(-4, "Invalid or closed Servo handle")),
        Some(id) if *id != thread::current().id() => {
            Err(fail(-5, "Servo handle belongs to another thread"))
        }
        Some(_) => Ok(()),
    }
}
fn session<T>(handle: u64, action: impl FnOnce(&mut Session) -> Result<T>) -> Result<T> {
    session_any(handle, |session| {
        if session.refresh_closed()? {
            return Err(fail(-4, "Servo view is closed"));
        }
        action(session)
    })
}
fn session_any<T>(handle: u64, action: impl FnOnce(&mut Session) -> Result<T>) -> Result<T> {
    owner(handle)?;
    SESSIONS.with(|sessions| {
        let mut sessions = sessions.borrow_mut();
        let session = sessions
            .get_mut(&handle)
            .ok_or_else(|| fail(-4, "Servo session is unavailable"))?;
        action(session)
    })
}
unsafe fn string(pointer: *const u8, length: usize) -> Result<CString> {
    if pointer.is_null() || length == 0 || length > isize::MAX as usize {
        return Err(fail(-1, "String pointer and length are invalid"));
    }
    let bytes = unsafe { std::slice::from_raw_parts(pointer, length) };
    std::str::from_utf8(bytes).map_err(|_| fail(-1, "String must be valid UTF-8"))?;
    CString::new(bytes).map_err(|_| fail(-1, "String contains NUL"))
}
unsafe fn callback(user_data: Handle, action: impl FnOnce(&mut Inbox)) {
    if user_data.is_null() {
        return;
    }
    // user_data is an opaque token, never a dereferenceable allocation address.
    // Public delegates can be cloned; a late callback safely misses this table.
    let inbox = INBOXES
        .try_with(|inboxes| {
            inboxes
                .borrow()
                .get(&(user_data as usize as u64))
                .and_then(Weak::upgrade)
        })
        .ok()
        .flatten();
    let Some(inbox) = inbox else {
        return;
    };
    if catch_unwind(AssertUnwindSafe(|| action(&mut inbox.borrow_mut()))).is_err()
        && let Ok(mut state) = inbox.try_borrow_mut()
    {
        state.callback_panic = true;
    }
}
unsafe extern "C" fn load_callback(_: Handle, status: i32, data: Handle) {
    unsafe {
        callback(data, |inbox| {
            if inbox.closed {
                return;
            }
            if status == 2 {
                inbox.initial_ready = true;
            }
            inbox.event(1, status, 0, 0, 0);
        })
    };
}
unsafe extern "C" fn frame_callback(_: Handle, data: Handle) {
    unsafe {
        callback(data, |inbox| {
            if inbox.closed {
                return;
            }
            inbox.dirty = true;
        })
    };
}
unsafe extern "C" fn capture_callback(
    pixels: *const u8,
    width: u32,
    height: u32,
    error: i32,
    data: Handle,
) {
    unsafe {
        callback(data, |inbox| {
            if inbox.closed {
                return;
            }
            let length = (width as usize)
                .checked_mul(height as usize)
                .and_then(|value| value.checked_mul(4));
            if pixels.is_null() {
                inbox.event(3, error, 0, 0, 0);
                return;
            }
            if !(1..=4096).contains(&width) || !(1..=4096).contains(&height) || length.is_none() {
                inbox.event(3, -8, 0, 0, 0);
                return;
            }
            let length = length.unwrap_or_default();
            let frame = std::slice::from_raw_parts(pixels, length).to_vec();
            inbox.events.retain(|event| event.kind != 2);
            if inbox.events.len() >= MAX_EVENTS {
                inbox.overflow = true;
                inbox.pixels = None;
                return;
            }
            inbox.pixels = Some(frame);
            inbox.event(2, 0, width, height, length);
        })
    };
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_abi_version() -> u32 {
    1
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_event_size() -> u32 {
    std::mem::size_of::<Event>() as u32
}

#[unsafe(no_mangle)]
/// Opens a software-rendered WebView using an absolute engine library path.
///
/// # Safety
/// `path` must address `length` readable bytes and `output` must address a
/// writable `u64`. The library must implement the pinned Servo v0.7.0 C API.
pub unsafe extern "C" fn rpf_servo_open(
    path: *const u8,
    length: usize,
    width: u32,
    height: u32,
    output: *mut u64,
) -> i32 {
    boundary(|| {
        if output.is_null() {
            return Err(fail(-1, "Output handle pointer is null"));
        }
        unsafe { output.write_unaligned(0) };
        if !(1..=4096).contains(&width) || !(1..=4096).contains(&height) {
            return Err(fail(-1, "Viewport dimensions must be between 1 and 4096"));
        }
        let path = unsafe { string(path, length)? };
        let path = Path::new(path.to_str().map_err(|_| fail(-1, "Invalid engine path"))?);
        if !path.is_absolute() {
            return Err(fail(-1, "Engine path must be absolute"));
        }
        let api = unsafe { Api::load(path)? };
        let runtime = Runtime::acquire(api)?;
        let handle = allocate_handle()?;
        if handle > usize::MAX as u64 {
            return Err(fail(-8, "Callback identifiers exhausted"));
        }
        let inbox = Rc::new(RefCell::new(Inbox::default()));
        // Install an owning guard before fallible native setup so every error
        // removes the callback token after releasing builders and native views.
        let mut session = Box::new(Session {
            scripts: std::sync::Arc::new(Mutex::new(scripting::ScriptMailbox::default())),
            id: handle,
            api,
            runtime: runtime.clone(),
            view: Owned {
                pointer: ptr::null_mut(),
                free: api.view_free,
            },
            inbox: inbox.clone(),
            pending_url: None,
            pending_headers: None,
            pending_navigation: None,
        });
        if std::env::var("RPF_SERVO_DIAGNOSTICS").as_deref() == Ok("1")
            && LOGGING_INITIALIZED
                .compare_exchange(false, true, Ordering::AcqRel, Ordering::Acquire)
                .is_ok()
        {
            unsafe { (api.setup_logging)(runtime.servo.pointer) };
        }
        INBOXES.with(|inboxes| inboxes.borrow_mut().insert(handle, Rc::downgrade(&inbox)));
        let data = handle as usize as Handle;
        let view = if let Some(create) = api.navigation_create {
            Owned {
                pointer: unsafe {
                    create(
                        runtime.servo.pointer,
                        width,
                        height,
                        handle,
                        Delegate {
                            user_data: data,
                            load: Some(load_callback),
                            frame: Some(frame_callback),
                        },
                    )
                },
                free: api.view_free,
            }
        } else {
            let mut context = Owned {
                pointer: unsafe { (api.context_create)(width, height) },
                free: api.context_free,
            };
            if context.pointer.is_null() {
                return Err(fail(-6, "Software rendering context creation failed"));
            }
            let mut view_builder = Owned {
                pointer: unsafe {
                    (api.view_builder_create)(runtime.servo.pointer, context.take())
                },
                free: api.view_builder_free,
            };
            if view_builder.pointer.is_null() {
                return Err(fail(-8, "WebView builder creation failed"));
            }
            unsafe {
                (api.view_builder_delegate)(
                    view_builder.pointer,
                    Delegate {
                        user_data: data,
                        load: Some(load_callback),
                        frame: Some(frame_callback),
                    },
                )
            };
            Owned {
                pointer: unsafe { (api.view_builder_build)(view_builder.take()) },
                free: api.view_free,
            }
        };
        if view.pointer.is_null() {
            return Err(fail(-8, "WebView creation failed"));
        }
        session.view = view;
        OWNERS
            .get_or_init(|| Mutex::new(HashMap::new()))
            .lock()
            .map_err(|_| fail(-11, "Handle registry is poisoned"))?
            .insert(handle, thread::current().id());
        SESSIONS.with(|sessions| sessions.borrow_mut().insert(handle, session));
        unsafe { output.write_unaligned(handle) };
        Ok(0)
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_close(handle: u64) -> i32 {
    boundary(|| {
        owner(handle)?;
        let session = SESSIONS
            .with(|sessions| sessions.borrow_mut().remove(&handle))
            .ok_or_else(|| fail(-4, "Servo session is unavailable"))?;
        OWNERS
            .get_or_init(|| Mutex::new(HashMap::new()))
            .lock()
            .map_err(|_| fail(-11, "Handle registry is poisoned"))?
            .remove(&handle);
        drop(session);
        Ok(0)
    })
}
#[unsafe(no_mangle)]
/// Requests a URL load on the owning thread.
/// Before the initial browsing context is ready, the latest request is queued.
/// URL syntax errors for a queued request are reported by the next ready pump.
///
/// # Safety
/// `url` must address `length` readable bytes for the duration of the call.
pub unsafe extern "C" fn rpf_servo_load(handle: u64, url: *const u8, length: usize) -> i32 {
    boundary(|| {
        session(handle, |session| {
            let url = unsafe { string(url, length)? };
            session.pending_headers = None;
            session.pending_navigation = None;
            if !session.inbox.borrow().initial_ready {
                session.pending_url = Some(url);
                return Ok(0);
            }
            let status = unsafe { (session.api.load)(session.view.pointer, url.as_ptr()) };
            if status != 0 {
                return Err(fail(-1, "Servo rejected URL syntax"));
            }
            session.inbox.borrow_mut().check()?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_pump(handle: u64) -> i32 {
    boundary(|| {
        session_any(handle, |session| {
            session.inbox.borrow_mut().check()?;
            session.runtime.pump();
            if session.refresh_closed()? {
                return Ok(0);
            }
            let initial_ready = {
                let mut inbox = session.inbox.borrow_mut();
                inbox.check()?;
                inbox.initial_ready
            };
            if initial_ready && let Some(url) = session.pending_url.take() {
                let status = if let Some(headers) = session.pending_headers.take() {
                    let call =
                        extension(session.api.load_headers, "rpf_servo_engine_load_headers")?;
                    engine_status(
                        unsafe {
                            call(
                                session.view.pointer,
                                url.as_bytes().as_ptr(),
                                url.as_bytes().len(),
                                headers.as_ptr(),
                                headers.len(),
                            )
                        },
                        "header navigation",
                    )?;
                    0
                } else {
                    unsafe { (session.api.load)(session.view.pointer, url.as_ptr()) }
                };
                if status != 0 {
                    return Err(fail(-1, "Servo rejected URL syntax"));
                }
            }
            if initial_ready && let Some(request) = session.pending_navigation.take() {
                navigation::submit_request(session, request)?;
            }
            let dirty = {
                let mut inbox = session.inbox.borrow_mut();
                inbox.check()?;
                std::mem::take(&mut inbox.dirty)
            };
            if dirty {
                if session.refresh_closed()? {
                    return Ok(0);
                }
                unsafe { (session.api.paint)(session.view.pointer) };
                if session.refresh_closed()? {
                    return Ok(0);
                }
                let data = session.id as usize as Handle;
                engine_status(
                    unsafe {
                        (session.api.capture_live)(
                            session.view.pointer,
                            Some(capture_callback),
                            data,
                        )
                    },
                    "live frame capture",
                )?;
            }
            session.inbox.borrow_mut().check()?;
            Ok(0)
        })
    })
}
#[unsafe(no_mangle)]
/// Removes the next event from the native queue.
///
/// # Safety
/// `output` must address writable storage for one `Event`.
pub unsafe extern "C" fn rpf_servo_next_event(
    handle: u64,
    version: u32,
    size: u32,
    output: *mut Event,
) -> i32 {
    boundary(|| {
        session_any(handle, |session| {
            if version != 1 || size != std::mem::size_of::<Event>() as u32 || output.is_null() {
                return Err(fail(
                    -1,
                    "Event ABI version, size or output pointer is invalid",
                ));
            }
            session.refresh_closed()?;
            let mut inbox = session.inbox.borrow_mut();
            inbox.check()?;
            match inbox.events.pop_front() {
                None => Ok(0),
                Some(event) => {
                    unsafe { output.write_unaligned(event) };
                    Ok(1)
                }
            }
        })
    })
}
#[unsafe(no_mangle)]
/// Copies and consumes the latest frame when the supplied capacity suffices.
///
/// # Safety
/// `output` must address `capacity` writable bytes when non-null, and `written`
/// must address a writable `usize`. The buffers must not overlap adapter memory.
pub unsafe extern "C" fn rpf_servo_copy_frame(
    handle: u64,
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
                return Err(fail(-1, "Frame output pointers or capacity are invalid"));
            }
            unsafe { written.write_unaligned(0) };
            session.refresh_closed()?;
            let mut inbox = session.inbox.borrow_mut();
            inbox.check()?;
            let Some(pixels) = inbox.pixels.as_ref() else {
                return Ok(0);
            };
            unsafe { written.write_unaligned(pixels.len()) };
            if capacity < pixels.len() {
                return Err(fail(-7, "Frame buffer is too small"));
            }
            if output.is_null() {
                return Err(fail(-1, "Frame output pointer is null"));
            }
            unsafe { ptr::copy_nonoverlapping(pixels.as_ptr(), output, pixels.len()) };
            inbox.pixels = None;
            inbox.events.retain(|event| event.kind != 2);
            Ok(1)
        })
    })
}
#[unsafe(no_mangle)]
/// Returns the required UTF-8 error capacity including its trailing NUL.
///
/// # Safety
/// A non-null `output` must address `capacity` writable bytes and must not
/// overlap adapter-owned memory.
pub unsafe extern "C" fn rpf_servo_last_error(output: *mut u8, capacity: usize) -> usize {
    catch_unwind(AssertUnwindSafe(|| {
        ERROR.with(|slot| {
            let error = slot.borrow();
            let bytes = error.as_bytes_with_nul();
            if !output.is_null() && capacity != 0 {
                let count = capacity.min(bytes.len());
                unsafe {
                    ptr::copy_nonoverlapping(bytes.as_ptr(), output, count);
                    output.add(count - 1).write(0);
                }
            }
            bytes.len()
        })
    }))
    .unwrap_or(0)
}

fn extension<T: Copy>(value: Option<T>, name: &str) -> Result<T> {
    value.ok_or_else(|| {
        fail(-3, format!("Missing optional Servo export {name}; rebuild the external capi engine with engine-extension.rs"))
    })
}
fn engine_status(status: i32, operation: &str) -> Result<()> {
    if status < 0 {
        return Err(fail(status, format!("Servo {operation} failed")));
    }
    Ok(())
}
fn invalidate_frame(session: &Session) -> Result<()> {
    let mut inbox = session.inbox.borrow_mut();
    inbox.check()?;
    inbox.dirty = true;
    Ok(())
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_resize(handle: u64, width: u32, height: u32, scale: f32) -> i32 {
    boundary(|| {
        session(handle, |session| {
            if !(1..=4096).contains(&width)
                || !(1..=4096).contains(&height)
                || !scale.is_finite()
                || scale <= 0.0
            {
                return Err(fail(-1, "Viewport dimensions or scale are invalid"));
            }
            let resize = extension(session.api.resize, "rpf_servo_engine_resize")?;
            engine_status(
                unsafe { resize(session.view.pointer, width, height, scale) },
                "resize",
            )?;
            invalidate_frame(session)?;
            Ok(0)
        })
    })
}

/// # Safety
/// Output must address writable storage for one u32.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_history_flags(handle: u64, output: *mut u32) -> i32 {
    boundary(|| {
        session(handle, |session| {
            if output.is_null() {
                return Err(fail(-1, "History output pointer is null"));
            }
            unsafe { output.write_unaligned(0) };
            let history = extension(session.api.history_flags, "rpf_servo_engine_history_flags")?;
            let flags = unsafe { history(session.view.pointer) };
            engine_status(flags, "history query")?;
            session.inbox.borrow_mut().check()?;
            unsafe { output.write_unaligned(flags as u32) };
            Ok(0)
        })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_traverse(handle: u64, direction: i32) -> i32 {
    boundary(|| {
        session(handle, |session| {
            if !matches!(direction, -1 | 1) {
                return Err(fail(-1, "History direction must be -1 or 1"));
            }
            let traverse = extension(session.api.traverse, "rpf_servo_engine_traverse")?;
            engine_status(
                unsafe { traverse(session.view.pointer, direction) },
                "history traversal",
            )?;
            invalidate_frame(session)?;
            Ok(0)
        })
    })
}

#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_reload(handle: u64) -> i32 {
    boundary(|| {
        session(handle, |session| {
            if let Some(reload) = session.api.reload_navigation {
                engine_status(unsafe { reload(session.view.pointer, 0) }, "reload")?;
            } else {
                let reload = extension(session.api.reload, "rpf_servo_engine_reload")?;
                engine_status(unsafe { reload(session.view.pointer) }, "reload")?;
            }
            invalidate_frame(session)?;
            Ok(0)
        })
    })
}

/// Queries or copies the current engine URL as UTF-8 without a trailing NUL.
/// # Safety
/// Required must address a writable usize. A non-null output must address
/// capacity writable bytes; the buffers must not overlap engine or adapter memory.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_current_url(
    handle: u64,
    output: *mut u8,
    capacity: usize,
    required: *mut usize,
) -> i32 {
    boundary(|| {
        session(handle, |session| {
            if required.is_null()
                || (output.is_null() && capacity != 0)
                || capacity > isize::MAX as usize
            {
                return Err(fail(-1, "URL output pointers or capacity are invalid"));
            }
            unsafe { required.write_unaligned(0) };
            let current_url = extension(session.api.current_url, "rpf_servo_engine_current_url")?;
            let length = unsafe { current_url(session.view.pointer, output, capacity) };
            if length < 0 {
                return Err(fail(-8, "Servo current URL query failed"));
            }
            session.inbox.borrow_mut().check()?;
            let length = length as usize;
            unsafe { required.write_unaligned(length) };
            if capacity != 0 && capacity < length {
                return Err(fail(-7, "URL buffer is too small"));
            }
            Ok(0)
        })
    })
}
