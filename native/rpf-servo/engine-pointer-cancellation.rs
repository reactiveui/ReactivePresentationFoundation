// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Independently authored DOM mouse cancellation, compiled inside DocumentEventHandler.
use super::*;

impl DocumentEventHandler {
    /// Cancels a mouse gesture without synthesizing a release or activation.
    pub(super) fn rpf_cancel_mouse_gesture(&self, cx: &mut JSContext) {
        let pointer_id = PointerId::Mouse as i32;
        let capture = self.get_pointer_capture_target(pointer_id);
        let down_target = self.rpf_mouse_down_target.take();
        let mut click_tracker = self.button_click_state.safe_borrow_mut(cx.no_gc());
        let down_point = click_tracker.state.values().find_map(|state| state.down_point);
        *click_tracker = MouseClickTracker::default();
        drop(click_tracker);
        let had_gesture = !self.mouse_button_state.get().is_empty() || down_point.is_some() || capture.is_some();
        self.mouse_button_state.set(MouseButtons::empty());
        self.unset_active_element(cx.no_gc());
        *self.drag_gesture.safe_borrow_mut(cx.no_gc()) = None;
        if !had_gesture {
            return;
        }
        let point = self.most_recent_mousemove_point.get().or(down_point).unwrap_or_else(|| Point2D::new(0.0, 0.0));
        let client = Point2D::new(point.x as i32, point.y as i32);
        let scroll = self.window.scroll_offset();
        let page = Point2D::new(client.x + scroll.x as i32, client.y + scroll.y as i32);

        if had_gesture {
            let target = capture.or(down_target)
                .filter(|element| element.upcast::<Node>().is_connected())
                .map(DomRoot::upcast::<EventTarget>)
                .unwrap_or_else(|| DomRoot::from_ref(self.window.Document().upcast::<EventTarget>()));
            let event = PointerEvent::new(
                cx,
                &self.window,
                "pointercancel".into(),
                EventBubbles::Bubbles,
                EventCancelable::NotCancelable,
                Some(&self.window),
                0,
                client,
                client,
                page,
                self.active_keyboard_modifiers.get(),
                MouseButton::None,
                MouseButtons::empty(),
                None,
                None,
                pointer_id,
                1,
                1,
                0.0,
                0.0,
                0,
                0,
                0,
                std::f64::consts::FRAC_PI_2,
                0.0,
                DOMString::from("mouse"),
                true,
                vec![],
                vec![],
            );
            event.upcast::<Event>().set_composed(true);
            event.upcast::<Event>().fire(cx, &target);
        }

        self.implicit_release_pointer_capture(cx, pointer_id, "mouse", true);
    }
}
