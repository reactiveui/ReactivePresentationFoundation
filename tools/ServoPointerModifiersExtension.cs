// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Preserves explicit pointer modifier snapshots through the real Servo input queue.</summary>
internal static class ServoPointerModifiersExtension
{
    /// <summary>Applies independently authored modifier hooks to pinned source anchors.</summary>
    /// <param name="relativePath">The checkout-relative source path.</param>
    /// <param name="text">The composed source text.</param>
    /// <returns>The transformed source.</returns>
    internal static string Transform(string relativePath, string text)
    {
        if (relativePath == "components/shared/embedder/input_events.rs")
        {
            text = ReplaceOnce(text, "    pub event: InputEvent,", "    pub event: InputEvent,\n" +
                "    /// RPF-owned modifiers captured with this input packet; None retains legacy behavior.\n    pub rpf_modifiers: Option<Modifiers>,");
            return ReplaceOnce(text, "            id: InputEventId::new(),", "            id: InputEventId::new(),\n            rpf_modifiers: None,");
        }

        if (relativePath == "components/servo/webview.rs")
        {
            text = ReplaceOnce(text, "    InputEvent, InputEventAndId, InputEventId,", "    InputEventAndId, InputEventId,");
            return ReplaceOnce(
                text,
                "    pub fn notify_input_event(&self, event: InputEvent) -> InputEventId {",
                "    pub fn notify_input_event(&self, event: impl Into<InputEventAndId>) -> InputEventId {");
        }

        if (relativePath == "components/constellation/constellation.rs")
        {
            return ReplaceOnce(
                text,
                "        let active_keyboard_modifiers = self.active_keyboard_modifiers;",
                "        let active_keyboard_modifiers = event.rpf_modifiers.unwrap_or(self.active_keyboard_modifiers);");
        }

        if (relativePath == "components/paint/webview_renderer.rs")
        {
            return ReplaceOnce(text, "            event: InputEvent::Touch(event),", "            event: InputEvent::Touch(event),\n            rpf_modifiers: None,");
        }

        return relativePath == "components/script/dom/document/document_event_handler.rs"
            ? ReplaceOnce(text, "        let pending = &mut *self.pending_input_state.borrow_mut();\n        if matches!(event.event.event, InputEvent::MouseMove(..)) {", """
                        let pending = &mut *self.pending_input_state.borrow_mut();
                        if event.event.rpf_modifiers.is_some() {
                            // Explicit packets preserve order and prevent later legacy packets replacing an earlier slot.
                            pending.mouse_move_event_index = None;
                            pending.wheel_event_index = None;
                            pending.pending_input_events.push(event);
                            return;
                        }
                        // Legacy packets can coalesce only across adjacent events of the same kind.
                        // A later move must not replace a slot before a button or keyboard event.
                        if !matches!(event.event.event, InputEvent::MouseMove(..)) {
                            pending.mouse_move_event_index = None;
                        }
                        if !matches!(event.event.event, InputEvent::Wheel(..)) {
                            pending.wheel_event_index = None;
                        }
                        if matches!(event.event.event, InputEvent::MouseMove(..)) {
                """)
            : text;
    }

    /// <summary>Rejects missing or duplicated pinned source anchors.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="anchor">The unique anchor.</param>
    /// <param name="replacement">The authored replacement.</param>
    /// <returns>The transformed source.</returns>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException("Pinned Servo modifier source anchor is missing or duplicated.");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
