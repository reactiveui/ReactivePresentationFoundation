// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Independently authored public Servo navigation and delegate bridge.
use servo_api::{
    CreateNewWebViewRequest, LoadStatus, NavigationRequest, Servo, SoftwareRenderingContext,
    UrlRequest, WebView, WebViewBuilder, WebViewDelegate,
};
use std::cell::{Cell, RefCell};
use std::collections::{HashMap, VecDeque};
use std::ffi::c_void;
use std::io::Write;
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::rc::Rc;

const LIMIT: usize = 1024 * 1024;
struct Notice {
    kind: u32,
    id: u64,
    text: String,
}
#[derive(Default)]
struct Mailbox {
    notices: VecDeque<Notice>,
    requests: HashMap<u64, NavigationRequest>,
    next: u64,
    overflow: bool,
    policy_enabled: bool,
    popups: Rc<super::rpf_popup_extension::PopupOwner>,
    view_id: Option<servo_api::WebViewId>,
    dialogs: Rc<super::rpf_dialog_extension::DialogOwner>,
    routes: Vec<(u64, std::sync::mpsc::Receiver<i32>)>,
    frames: HashMap<u64, bool>,
}

thread_local! { static MAILBOXES: RefCell<HashMap<u64, Rc<RefCell<Mailbox>>>> = RefCell::new(HashMap::new()); }
#[repr(C)]
#[derive(Clone, Copy)]
pub struct Callbacks {
    data: *mut c_void,
    load: Option<unsafe extern "C" fn(*mut WebView, i32, *mut c_void)>,
    frame: Option<unsafe extern "C" fn(*mut WebView, *mut c_void)>,
}
pub(super) struct Delegate {
    token: Cell<u64>,
    callbacks: Cell<Callbacks>,
    mailbox: Rc<RefCell<Mailbox>>,
    view_id: Cell<Option<servo_api::WebViewId>>,
    initial_complete: Cell<bool>,
    frame_ready: Cell<bool>,
    diagnostics: bool,
    diagnostic_count: Cell<u32>,
}
impl Delegate {
    pub(super) fn new(callbacks: Callbacks) -> Rc<Self> {
        Rc::new(Self {
            token: Cell::new(0),
            callbacks: Cell::new(callbacks),
            mailbox: Rc::new(RefCell::new(Mailbox::default())),
            view_id: Cell::new(None),
            initial_complete: Cell::new(false),
            frame_ready: Cell::new(false),
            diagnostics: std::env::var_os("RPF_SERVO_DIAGNOSTICS")
                .is_some_and(|value| value == "1"),
            diagnostic_count: Cell::new(0),
        })
    }
    pub(super) fn disconnected() -> Rc<Self> {
        Self::new(Callbacks {
            data: std::ptr::null_mut(),
            load: None,
            frame: None,
        })
    }
    pub(super) fn bind_view(&self, view: &WebView) {
        self.view_id.set(Some(view.id()));
        let mut mailbox = self.mailbox.borrow_mut();
        mailbox.view_id = Some(view.id());
        mailbox.popups.bind_view(view.id());
    }
    pub(super) fn popup_owner(&self) -> Rc<super::rpf_popup_extension::PopupOwner> {
        self.mailbox.borrow().popups.clone()
    }
    pub(super) fn adopt(&self, token: u64, callbacks: Callbacks) -> bool {
        if token == 0 || self.token.get() != 0 {
            return false;
        }
        let inserted = MAILBOXES.with(|boxes| {
            let mut boxes = boxes.borrow_mut();
            if boxes.contains_key(&token) {
                return false;
            }
            boxes.insert(token, self.mailbox.clone());
            true
        });
        if !inserted {
            return false;
        }
        self.token.set(token);
        self.callbacks.set(callbacks);
        true
    }
    pub(super) fn replay_readiness(&self, mut view: WebView) {
        if self.popup_owner().is_closed() {
            return;
        }
        let callbacks = self.callbacks.get();
        let status = view.load_status() as i32;
        if let Some(call) = callbacks.load {
            unsafe { call(&mut view, status, callbacks.data) };
        }
        if self.frame_ready.get() && !self.popup_owner().is_closed() {
            if let Some(call) = callbacks.frame {
                unsafe { call(&mut view, callbacks.data) };
            }
        }
    }
    fn notice(&self, kind: u32, id: u64, text: String) {
        let mut mailbox = self.mailbox.borrow_mut();
        if mailbox.notices.len() >= 256 || text.len() > LIMIT {
            mailbox.overflow = true;
            return;
        }
        mailbox.notices.push_back(Notice { kind, id, text });
    }
}
impl Drop for Delegate {
    fn drop(&mut self) {
        if let Some(view) = self.view_id.get() {
            super::rpf_engine_extension::forget_pointer_state(view);
        }
        MAILBOXES.with(|boxes| boxes.borrow_mut().remove(&self.token.get()));
        self.mailbox.borrow().dialogs.clear();
        self.popup_owner().shutdown();
        let requests = std::mem::take(&mut self.mailbox.borrow_mut().requests);
        for (_, request) in requests {
            request.deny();
        }
    }
}
impl WebViewDelegate for Delegate {
    fn show_embedder_control(&self, _view: WebView, control: servo_api::EmbedderControl) {
        if self.popup_owner().is_closed() {
            return;
        }
        self.mailbox.borrow().dialogs.show(control);
    }
    fn hide_embedder_control(&self, _view: WebView, id: servo_api::EmbedderControlId) {
        self.mailbox.borrow().dialogs.hide(id);
    }
    fn show_console_message(
        &self,
        _view: WebView,
        level: servo_api::ConsoleLogLevel,
        mut message: String,
    ) {
        // Explicit diagnostic mode only: avoid formatting or I/O on the normal render path.
        if !self.diagnostics || self.diagnostic_count.get() >= 128 {
            return;
        }
        self.diagnostic_count.set(self.diagnostic_count.get() + 1);
        let mut end = message.len().min(8192);
        while !message.is_char_boundary(end) {
            end -= 1;
        }
        let truncated = end < message.len();
        message.truncate(end);
        let record = serde_json::json!({"rpfServoConsole": true, "viewToken": self.token.get(),
            "level": format!("{level:?}"), "message": message, "truncated": truncated});
        // Diagnostics must not unwind across Servo callbacks if the caller closes stderr.
        let _ = writeln!(std::io::stderr().lock(), "{record}");
    }
    fn notify_load_status_changed(&self, mut view: WebView, status: LoadStatus) {
        if self.popup_owner().is_closed() {
            return;
        }
        let callbacks = self.callbacks.get();
        if let Some(call) = callbacks.load {
            unsafe { call(&mut view, status as i32, callbacks.data) };
        }
    }
    fn notify_new_frame_ready(&self, mut view: WebView) {
        if self.popup_owner().is_closed() {
            return;
        }
        self.frame_ready.set(true);
        let callbacks = self.callbacks.get();
        if let Some(call) = callbacks.frame {
            unsafe { call(&mut view, callbacks.data) };
        }
    }
    fn request_create_new(&self, parent: WebView, request: CreateNewWebViewRequest) {
        // The script thread waits for this responder. Never retain the request or
        // call foreign UI code while Servo is pumping this callback.
        let owner = self.popup_owner();
        let _ = catch_unwind(AssertUnwindSafe(|| owner.create(parent, request)));
    }
    fn notify_closed(&self, _view: WebView) {
        self.mailbox.borrow().dialogs.clear();
        self.popup_owner().shutdown();
        let requests = std::mem::take(&mut self.mailbox.borrow_mut().requests);
        for (_, request) in requests {
            request.deny();
        }
    }
    fn notify_url_changed(&self, _view: WebView, _url: url::Url) {
        self.mailbox.borrow().dialogs.clear();
    }
    fn rpf_frame_navigation(
        &self,
        _view: WebView,
        id: u64,
        context: String,
        root: bool,
        url: String,
        outcome: String,
    ) {
        if id == 0 {
            let kind = match outcome.as_str() {
                "initial-committed" => 5,
                "initial-completed" => {
                    self.initial_complete.set(true);
                    6
                }
                "committed" | "same-document" => 2,
                "completed" => 3,
                _ => return,
            };
            self.notice(kind, 0, url);
            return;
        }
        let kind = match outcome.as_str() {
            "committed" => 8,
            "completed" => 9,
            _ => 10,
        };
        {
            let mut mailbox = self.mailbox.borrow_mut();
            let Some(is_root) = mailbox.frames.get_mut(&id) else {
                return;
            };
            *is_root = root;
            if kind != 8 {
                mailbox.frames.remove(&id);
            }
        }
        self.notice(kind, id, frame_notice_json(root, &context, &url, &outcome));
    }
    fn notify_crashed(&self, _view: WebView, reason: String, _trace: Option<String>) {
        self.notice(4, 0, reason);
    }
    fn request_navigation(&self, _view: WebView, request: NavigationRequest) {
        if self.popup_owner().is_closed() {
            request.deny();
            return;
        }
        if !self.mailbox.borrow().policy_enabled
            || (!self.initial_complete.get() && request.url.as_str() == "about:blank")
        {
            request.allow();
            return;
        }
        let text = request.url.to_string();
        let id = {
            let mut mailbox = self.mailbox.borrow_mut();
            if mailbox.requests.len() >= 256 || mailbox.next == u64::MAX {
                mailbox.overflow = true;
                request.deny();
                return;
            }
            mailbox.next += 1;
            let id = mailbox.next;
            mailbox.requests.insert(id, request);
            id
        };
        self.notice(1, id, text);
    }
}
pub(super) fn popup_owner_for_token(
    token: u64,
) -> Option<Rc<super::rpf_popup_extension::PopupOwner>> {
    let mailbox = MAILBOXES.with(|boxes| boxes.borrow().get(&token).cloned())?;
    let owner = mailbox.borrow().popups.clone();
    Some(owner)
}
pub(super) fn token_in_use(token: u64) -> bool {
    MAILBOXES.with(|boxes| boxes.borrow().contains_key(&token))
}
fn boundary(action: impl FnOnce() -> i32) -> i32 {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or(-11)
}

fn frame_notice_json(root: bool, context: &str, url: &str, outcome: &str) -> String {
    serde_json::json!({"isRoot": root, "contextId": context, "finalUri": url, "outcome": outcome})
        .to_string()
}

fn poll_frame_routes(mailbox: &mut Mailbox) {
    let mut retained = Vec::new();
    for (id, receiver) in mailbox.routes.drain(..) {
        let status = match receiver.try_recv() {
            Ok(status) => status,
            Err(std::sync::mpsc::TryRecvError::Empty) => {
                retained.push((id, receiver));
                continue;
            }
            Err(std::sync::mpsc::TryRecvError::Disconnected) => 3,
        };
        if status == 0 {
            continue;
        }
        let Some(root) = mailbox.frames.remove(&id) else {
            continue;
        };
        let outcome = match status {
            1 => "missing-target",
            2 => "new-context-required",
            3 => "closed",
            4 => "pending-navigation",
            _ => "invalid-request",
        };
        if mailbox.notices.len() >= 256 {
            mailbox.overflow = true;
            continue;
        }
        mailbox.notices.push_back(Notice {
            kind: 10,
            id,
            text: frame_notice_json(root, "", "", outcome),
        });
    }
    mailbox.routes = retained;
}

/// Submits an owned request to a native named target within the originating view.
/// # Safety
/// All buffers and the view must remain valid during this owning-thread call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_load_target_navigation(
    view: *mut WebView,
    url: *const u8,
    url_len: usize,
    target: *const u8,
    target_len: usize,
    headers: *const u8,
    headers_len: usize,
    body: *const u8,
    body_len: usize,
    body_present: u32,
    request_id: u64,
) -> i32 {
    boundary(|| {
        if view.is_null()
            || url.is_null()
            || url_len > LIMIT
            || target_len > LIMIT
            || headers_len > LIMIT
            || body_present > 1
            || request_id == 0
            || (target.is_null() && target_len != 0)
            || (headers.is_null() && headers_len != 0)
            || (body.is_null() && body_len != 0)
            || body_len > isize::MAX as usize
            || (body_present == 0 && body_len != 0)
        {
            return -1;
        }
        let bytes = |pointer: *const u8, length: usize| {
            if length == 0 {
                &[][..]
            } else {
                unsafe { std::slice::from_raw_parts(pointer, length) }
            }
        };
        let Ok(url) = std::str::from_utf8(bytes(url, url_len)) else {
            return -1;
        };
        let Ok(url) = url::Url::parse(url) else {
            return -1;
        };
        if url.scheme() == "javascript" {
            return -1;
        }
        let Ok(target) = std::str::from_utf8(bytes(target, target_len)) else {
            return -1;
        };
        let Ok(header_text) = std::str::from_utf8(bytes(headers, headers_len)) else {
            return -1;
        };
        let mut headers = http::HeaderMap::new();
        for line in header_text.split("\r\n").filter(|line| !line.is_empty()) {
            let Some((name, value)) = line.split_once(':') else {
                return -1;
            };
            let Ok(name) = http::header::HeaderName::from_bytes(name.as_bytes()) else {
                return -1;
            };
            let Ok(value) = http::header::HeaderValue::from_str(value.trim_matches([' ', '\t']))
            else {
                return -1;
            };
            headers.append(name, value);
        }
        if body_present == 1 && !headers.contains_key(http::header::CONTENT_TYPE) {
            headers.insert(
                http::header::CONTENT_TYPE,
                http::HeaderValue::from_static("application/x-www-form-urlencoded"),
            );
        }
        let view = unsafe { &*view };
        MAILBOXES.with(|boxes| {
            let boxes = boxes.borrow();
            let Some(mailbox) = boxes
                .values()
                .find(|mailbox| mailbox.borrow().view_id == Some(view.id()))
            else {
                return -3;
            };
            let mut mailbox = mailbox.borrow_mut();
            if mailbox.frames.len() >= 256 || mailbox.frames.contains_key(&request_id) {
                return -4;
            }
            let body = (body_present == 1).then(|| bytes(body, body_len).to_vec());
            let Ok(receiver) = view.rpf_load_target_navigation(
                url,
                target.to_owned(),
                request_id,
                headers,
                body,
                false,
            ) else {
                return -6;
            };
            let root = target.is_empty()
                || ["_self", "_parent", "_top"]
                    .iter()
                    .any(|value| target.eq_ignore_ascii_case(value));
            mailbox.frames.insert(request_id, root);
            mailbox.routes.push((request_id, receiver));
            0
        })
    })
}

/// Creates a software view with held policy requests and ordered native notifications.
/// # Safety
/// Servo and callbacks must remain valid on their owning thread until view destruction.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_navigation_create(
    servo: *mut Servo,
    width: u32,
    height: u32,
    token: u64,
    callbacks: Callbacks,
) -> *mut WebView {
    catch_unwind(AssertUnwindSafe(|| {
        if servo.is_null() || token == 0 || token_in_use(token) {
            return std::ptr::null_mut();
        }
        let Ok(context) = SoftwareRenderingContext::new(dpi::PhysicalSize::new(width, height))
        else {
            return std::ptr::null_mut();
        };
        let delegate = Delegate::new(callbacks);
        if !delegate.adopt(token, callbacks) {
            return std::ptr::null_mut();
        }
        let view = WebViewBuilder::new(unsafe { &*servo }, Rc::new(context))
            .delegate(delegate.clone())
            .build();
        delegate.bind_view(&view);
        Box::into_raw(Box::new(view))
    }))
    .unwrap_or(std::ptr::null_mut())
}
/// Loads an engine request with parsed HTTP headers, preserving the browser origin.
/// # Safety
/// All pointers must remain readable during this owner-thread call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_load_headers(
    view: *mut WebView,
    url: *const u8,
    url_len: usize,
    headers: *const u8,
    headers_len: usize,
) -> i32 {
    boundary(|| {
        if view.is_null()
            || url.is_null()
            || url_len > LIMIT
            || headers_len > LIMIT
            || (headers.is_null() && headers_len != 0)
        {
            return -1;
        }
        let Ok(url) = std::str::from_utf8(unsafe { std::slice::from_raw_parts(url, url_len) })
        else {
            return -1;
        };
        let Ok(url) = url::Url::parse(url) else {
            return -1;
        };
        let bytes = if headers_len == 0 {
            &[][..]
        } else {
            unsafe { std::slice::from_raw_parts(headers, headers_len) }
        };
        let Ok(headers) = std::str::from_utf8(bytes) else {
            return -1;
        };
        let mut request = UrlRequest::new(url);
        for line in headers.split("\r\n") {
            if line.is_empty() {
                continue;
            }
            let Some((name, value)) = line.split_once(':') else {
                return -1;
            };
            let Ok(name) = http::header::HeaderName::from_bytes(name.as_bytes()) else {
                return -1;
            };
            let Ok(value) = http::header::HeaderValue::from_str(value.trim_matches([' ', '\t']))
            else {
                return -1;
            };
            request.headers.append(name, value);
        }
        unsafe { &*view }.load_request(request);
        0
    })
}
/// Copies the front notice; an undersized buffer preserves it for the second call.
/// # Safety
/// Output pointers must be writable and buffer must address capacity bytes.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_navigation_next(
    token: u64,
    kind: *mut u32,
    id: *mut u64,
    buffer: *mut u8,
    capacity: usize,
    required: *mut usize,
) -> i32 {
    boundary(|| {
        if kind.is_null()
            || id.is_null()
            || required.is_null()
            || (buffer.is_null() && capacity != 0)
        {
            return -1;
        }
        MAILBOXES.with(|boxes| {
            let boxes = boxes.borrow();
            let Some(mailbox) = boxes.get(&token) else {
                return -3;
            };
            let mut mailbox = mailbox.borrow_mut();
            poll_frame_routes(&mut mailbox);
            if mailbox.overflow {
                return -10;
            }
            let Some(front) = mailbox.notices.front() else {
                unsafe {
                    kind.write(0);
                    id.write(0);
                    required.write(0);
                };
                return 0;
            };
            unsafe {
                kind.write(front.kind);
                id.write(front.id);
                required.write(front.text.len());
            }
            if buffer.is_null() {
                return 0;
            }
            if capacity < front.text.len() {
                return -7;
            }
            unsafe {
                std::ptr::copy_nonoverlapping(front.text.as_ptr(), buffer, front.text.len());
            }
            mailbox.notices.pop_front();
            0
        })
    })
}
/// Settles a held request outside engine pumping.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_engine_navigation_respond(token: u64, id: u64, allow: u32) -> i32 {
    boundary(|| {
        if allow > 1 {
            return -1;
        }
        let request = MAILBOXES.with(|boxes| {
            boxes
                .borrow()
                .get(&token)
                .and_then(|mailbox| mailbox.borrow_mut().requests.remove(&id))
        });
        let Some(request) = request else {
            return -4;
        };
        if allow == 1 {
            request.allow();
        } else {
            request.deny();
        }
        0
    })
}
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_engine_navigation_enable(token: u64) -> i32 {
    boundary(|| {
        MAILBOXES.with(|boxes| {
            let boxes = boxes.borrow();
            let Some(mailbox) = boxes.get(&token) else {
                return -3;
            };
            mailbox.borrow_mut().policy_enabled = true;
            0
        })
    })
}

/// Submits POST bytes through the engine's native document fetch.
/// # Safety
/// Buffers must remain readable throughout this owner-thread call.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_load_request(
    view: *mut WebView,
    url: *const u8,
    url_len: usize,
    headers: *const u8,
    headers_len: usize,
    body: *const u8,
    body_len: usize,
) -> i32 {
    boundary(|| {
        if view.is_null()
            || url.is_null()
            || url_len > LIMIT
            || headers_len > LIMIT
            || (headers.is_null() && headers_len != 0)
            || (body.is_null() && body_len != 0)
            || body_len > isize::MAX as usize
        {
            return -1;
        }
        let Ok(url) = std::str::from_utf8(unsafe { std::slice::from_raw_parts(url, url_len) })
        else {
            return -1;
        };
        let Ok(url) = url::Url::parse(url) else {
            return -1;
        };
        let header_bytes = if headers_len == 0 {
            &[][..]
        } else {
            unsafe { std::slice::from_raw_parts(headers, headers_len) }
        };
        let Ok(headers) = std::str::from_utf8(header_bytes) else {
            return -1;
        };
        let mut request = UrlRequest::new(url.clone());
        for line in headers.split("\r\n") {
            if line.is_empty() {
                continue;
            }
            let Some((name, value)) = line.split_once(':') else {
                return -1;
            };
            let Ok(name) = http::header::HeaderName::from_bytes(name.as_bytes()) else {
                return -1;
            };
            let Ok(value) = http::header::HeaderValue::from_str(value.trim_matches([' ', '\t']))
            else {
                return -1;
            };
            request.headers.append(name, value);
        }
        if !request.headers.contains_key(http::header::CONTENT_TYPE) {
            request.headers.insert(
                http::header::CONTENT_TYPE,
                http::HeaderValue::from_static("application/x-www-form-urlencoded"),
            );
        }
        let bytes = if body_len == 0 {
            &[][..]
        } else {
            unsafe { std::slice::from_raw_parts(body, body_len) }
        };
        match unsafe { &*view }.rpf_load_navigation(
            url,
            request.headers,
            Some(bytes.to_vec()),
            false,
            false,
        ) {
            Ok(()) => 0,
            Err(_) => -6,
        }
    })
}

/// Requests actual native reload data with cache bypass and history replacement.
/// # Safety
/// View must remain live on its owner thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_reload_no_cache(view: *mut WebView) -> i32 {
    boundary(|| {
        if view.is_null() {
            return -1;
        }
        unsafe { &*view }.rpf_reload_navigation(true);
        0
    })
}

/// Reloads the native request, preserving POST bodies and additional headers.
/// # Safety
/// View must identify a live WebView on its owner thread.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_reload_navigation(
    view: *mut WebView,
    no_cache: u32,
) -> i32 {
    boundary(|| {
        if view.is_null() || no_cache > 1 {
            return -1;
        }
        unsafe { &*view }.rpf_reload_navigation(no_cache != 0);
        0
    })
}

pub(super) fn dialog_owner_for_token(
    token: u64,
) -> Option<Rc<super::rpf_dialog_extension::DialogOwner>> {
    let mailbox = MAILBOXES.with(|boxes| boxes.borrow().get(&token).cloned())?;
    let owner = mailbox.borrow().dialogs.clone();
    Some(owner)
}
