// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
use super::*;
use embedder_traits::EditingAction;
use crate::dom::inputevent::InputEvent as DomInputEvent;
use crate::dom::event::inputevent::InputEventFlags;

impl DocumentEventHandler {
    pub(crate) fn rpf_clear_text(&self) {
        self.rpf_text_stroke.set(0);
        self.rpf_text_canceled.set(false);
        self.rpf_text_target.set(None);
    }

    pub(super) fn rpf_handle_keyboard(&self, cx: &mut JSContext, event: EmbedderKeyboardEvent, stroke: u64) -> InputEventResult {
        let down = event.event.state == KeyState::Down;
        if down {
            self.rpf_clear_text();
            self.rpf_text_stroke.set(stroke);
            self.rpf_text_target.set(Some(&self.target_for_events_following_focus()));
        }
        let old_mode = self.rpf_external_text_mode.replace(down);
        let result = self.handle_keyboard_event(cx, event);
        self.rpf_external_text_mode.set(old_mode);
        if down && self.rpf_text_stroke.get() == stroke {
            self.rpf_text_canceled.set(result.intersects(InputEventResult::DefaultPrevented | InputEventResult::DispatchFailed));
        } else if !down && self.rpf_text_stroke.get() == stroke {
            self.rpf_clear_text();
        }
        result
    }

    pub(super) fn rpf_commit_text(&self, cx: &mut JSContext, text: String, stroke: u64) -> InputEventResult {
        let target = self.target_for_events_following_focus();
        let eligible = stroke == 0 || (self.rpf_text_stroke.get() == stroke &&
            !self.rpf_text_canceled.get() && self.rpf_text_target.get().as_deref() == Some(&*target));
        self.rpf_clear_text();
        if !eligible || text.is_empty() { return InputEventResult::default(); }
        let document = self.window.Document();
        let Some(node) = target.downcast::<Node>() else { return InputEventResult::default(); };
        let context = document.editing_context(cx.no_gc(), node);
        if !context.pasting_enabled() { return InputEventResult::default(); }
        let before = DomInputEvent::new(cx, &self.window, None, atom!("beforeinput"),
            InputEventFlags::BUBBLES | InputEventFlags::CANCELABLE, Some(&self.window), 0,
            Some(DOMString::from(text.clone())), DOMString::from("insertText"));
        let before = before.upcast::<Event>();
        before.set_trusted(true);
        before.set_composed(true);
        before.fire(cx, &target);
        if before.DefaultPrevented() { return InputEventResult::DefaultPrevented; }
        if self.target_for_events_following_focus() != target || !context.pasting_enabled() { return InputEventResult::default(); }
        if context.perform_editing_action(cx, EditingAction::InsertText(text)) {
            InputEventResult::Consumed
        } else {
            InputEventResult::default()
        }
    }
}
