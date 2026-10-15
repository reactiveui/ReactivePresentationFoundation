// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Independently authored auxiliary WebView ownership and optional adoption ABI.

use super::rpf_navigation_extension::{Callbacks, Delegate, popup_owner_for_token, token_in_use};
use servo_api::{CreateNewWebViewRequest, SoftwareRenderingContext, WebView, WebViewId};
use std::cell::{Cell, RefCell};
use std::collections::VecDeque;
use std::panic::{AssertUnwindSafe, catch_unwind};
use std::rc::{Rc, Weak};

const MAX_UNADOPTED: usize = 16;
struct PendingPopup {
    view: WebView,
    delegate: Rc<Delegate>,
}

#[derive(Default)]
pub(super) struct PopupOwner {
    enabled: Cell<bool>,
    closed: Cell<bool>,
    view_id: Cell<Option<WebViewId>>,
    pending: RefCell<VecDeque<PendingPopup>>,
    parent: RefCell<Option<Weak<PopupOwner>>>,
}

impl PopupOwner {
    pub(super) fn bind_view(&self, id: WebViewId) {
        self.view_id.set(Some(id));
    }
    pub(super) fn is_closed(&self) -> bool {
        self.closed.get()
    }
    pub(super) fn clear_pending(&self) {
        // WebView destruction may invoke delegate cleanup. Drop no view while
        // the owning queue is borrowed, including recursive child cleanup.
        let pending = std::mem::take(&mut *self.pending.borrow_mut());
        drop(pending);
    }
    fn detach_parent(&self) {
        let _ = self.parent.borrow_mut().take();
    }
    pub(super) fn shutdown(&self) {
        if self.closed.replace(true) {
            return;
        }
        self.enabled.set(false);
        let parent = self
            .parent
            .borrow_mut()
            .take()
            .and_then(|parent| parent.upgrade());
        if let Some(parent) = parent {
            let removed = {
                let mut pending = parent.pending.borrow_mut();
                let index = pending
                    .iter()
                    .position(|child| Some(child.view.id()) == self.view_id.get());
                index.and_then(|index| pending.remove(index))
            };
            drop(removed);
        }
        self.clear_pending();
    }
    pub(super) fn create(self: &Rc<Self>, parent: WebView, request: CreateNewWebViewRequest) {
        // Dropping the unanswered public request synchronously denies it.
        if !self.enabled.get() || self.closed.get() {
            return;
        }
        // Each owner retains at most sixteen accepted children. Policy changes,
        // overflow and a new context failure leave prior acceptances intact.
        if self.pending.borrow().len() >= MAX_UNADOPTED {
            return;
        }
        // Pending children have no host surface. Allocate the smallest viewport
        // until adoption supplies its real dimensions.
        let Ok(context) = SoftwareRenderingContext::new(dpi::PhysicalSize::new(1, 1)) else {
            return;
        };
        let delegate = Delegate::disconnected();
        let child_owner = delegate.popup_owner();
        *child_owner.parent.borrow_mut() = Some(Rc::downgrade(self));
        // Use Servo's auxiliary builder directly: its private responder retains
        // the opener, initial origin and noopener semantics of the real request.
        // Public requests expose no URI, name or features to reconstruct.
        let view = request
            .builder(Rc::new(context))
            .hidpi_scale_factor(parent.hidpi_scale_factor())
            .delegate(delegate.clone())
            .build();
        delegate.bind_view(&view);
        self.pending
            .borrow_mut()
            .push_back(PendingPopup { view, delegate });
    }
}

fn boundary(action: impl FnOnce() -> i32) -> i32 {
    catch_unwind(AssertUnwindSafe(action)).unwrap_or(-11)
}

/// Reports conservative popup availability without adopting or allocating a view.
/// Call on the owner thread. Closed queued entries may still report availability;
/// the authoritative take operation discards them before transferring a live view.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_engine_popup_pending(token: u64) -> i32 {
    boundary(|| {
        if token == 0 {
            return -1;
        }
        popup_owner_for_token(token).map_or(-3, |owner| {
            i32::from(!owner.is_closed() && !owner.pending.borrow().is_empty())
        })
    })
}

/// Sets popup creation policy for one live owner; every owner starts disabled.
/// Call on the Servo owner thread. Disabling affects subsequent requests only.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_engine_popup_enable(token: u64, enabled: u32) -> i32 {
    boundary(|| {
        if token == 0 || enabled > 1 {
            return -1;
        }
        let Some(owner) = popup_owner_for_token(token) else {
            return -3;
        };
        if owner.is_closed() {
            return -3;
        }
        owner.enabled.set(enabled == 1);
        0
    })
}

/// Transfers the oldest live unadopted auxiliary view to the caller.
/// # Safety
/// The output pointer must be writable on the Servo owner thread. Callbacks
/// must remain callable until view destruction. The returned Box<WebView> must
/// be released using the existing capi servo_webview_free lifetime convention.
#[unsafe(no_mangle)]
pub unsafe extern "C" fn rpf_servo_engine_popup_take(
    parent_token: u64,
    new_child_token: u64,
    width: u32,
    height: u32,
    callbacks: Callbacks,
    out_view: *mut *mut WebView,
) -> i32 {
    boundary(|| {
        if out_view.is_null() {
            return -1;
        }
        unsafe {
            out_view.write(std::ptr::null_mut());
        }
        if parent_token == 0
            || new_child_token == 0
            || !(1..=4096).contains(&width)
            || !(1..=4096).contains(&height)
        {
            return -1;
        }
        if token_in_use(new_child_token) {
            return -4;
        }
        let Some(owner) = popup_owner_for_token(parent_token) else {
            return -3;
        };
        if owner.is_closed() {
            owner.clear_pending();
            return 0;
        }
        loop {
            let child = { owner.pending.borrow_mut().pop_front() };
            let Some(child) = child else {
                return 0;
            };
            let child_owner = child.delegate.popup_owner();
            child_owner.detach_parent();
            if child_owner.is_closed() {
                continue;
            }
            // The foreign token is published only when ownership is adopted;
            // native identity, mailbox, history and context remain the same.
            if !child.delegate.adopt(new_child_token, callbacks) {
                return -4;
            }
            child.view.resize(dpi::PhysicalSize::new(width, height));
            child.delegate.replay_readiness(child.view.clone());
            unsafe {
                out_view.write(Box::into_raw(Box::new(child.view)));
            }
            return 1;
        }
    })
}

/// Reports the owned window.close notification without calling foreign code.
/// Call on the Servo owner thread while the token remains registered.
#[unsafe(no_mangle)]
pub extern "C" fn rpf_servo_engine_is_closed(token: u64) -> i32 {
    boundary(|| {
        if token == 0 {
            return -1;
        }
        popup_owner_for_token(token).map_or(-3, |owner| i32::from(owner.is_closed()))
    })
}
