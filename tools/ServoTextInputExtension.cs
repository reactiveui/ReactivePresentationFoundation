// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Installs correlated committed text delivery into the pinned Servo source.</summary>
internal static class ServoTextInputExtension
{
    /// <summary>Gets the independently authored modules and their external destinations.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("ffi/capi/rpf_engine_text_input.rs", "engine-text-input.rs"),
        ("components/script/dom/document/rpf_text_input.rs", "script-text-input.rs"),
    ];

    /// <summary>Applies verified text delivery anchors to one source snapshot.</summary>
    /// <param name="relativePath">The external source path.</param>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    internal static string Transform(string relativePath, string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        return relativePath.Replace('\\', '/') switch
        {
            "components/shared/embedder/input_events.rs" => TransformInputEvents(text),
            "components/constellation/constellation.rs" => TransformModifiers(text),
            "components/constellation/tracing.rs" => TransformTracing(text),
            "components/script/dom/document/focus.rs" => TransformFocus(text),
            "components/script/dom/document/document_event_handler.rs" => TransformDocument(text),
            _ => text,
        };
    }

    /// <summary>Adds committed text events and their point classifications.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    private static string TransformInputEvents(string text)
    {
        text = ReplaceOnce(
            text,
            "    Keyboard(KeyboardEvent),",
            "    Keyboard(KeyboardEvent),\n    RpfKeyboard(KeyboardEvent, u64),\n" +
            "    RpfCommittedText(String, u64),\n    RpfClearText,");
        return ReplaceOnce(
            text,
            "            InputEvent::Keyboard(..) => None,",
            "            InputEvent::Keyboard(..) | InputEvent::RpfKeyboard(..) | " +
            "InputEvent::RpfCommittedText(..) | InputEvent::RpfClearText => None,");
    }

    /// <summary>Updates held modifiers for correlated keyboard events.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    private static string TransformModifiers(string text) => ReplaceOnce(
        text,
        "if let InputEvent::Keyboard(event) = &event.event {",
        "if let InputEvent::Keyboard(event) | InputEvent::RpfKeyboard(event, _) = &event.event {");

    /// <summary>Extends exhaustive input tracing classifications.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    private static string TransformTracing(string text) => ReplaceOnce(
        text,
        "                InputEvent::Keyboard(..) => target_variant!(\"Keyboard\"),",
        "                InputEvent::Keyboard(..) | InputEvent::RpfKeyboard(..) => target_variant!(\"Keyboard\"),\n" +
        "                InputEvent::RpfCommittedText(..) => target_variant!(\"CommittedText\"),\n" +
        "                InputEvent::RpfClearText => target_variant!(\"ClearText\"),");

    /// <summary>Clears correlation on system and document focus changes.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    private static string TransformFocus(string text)
    {
        text = ReplaceOnce(
            text,
            "        self.has_focus.set(has_focus);",
            "        if !has_focus { self.window.Document().event_handler().rpf_clear_text(); }\n" +
            "        self.has_focus.set(has_focus);");
        return ReplaceOnce(
            text,
            "        *self.focused_area.borrow_mut() = new_focusable_area;",
            "        self.window.Document().event_handler().rpf_clear_text();\n" +
            "        *self.focused_area.borrow_mut() = new_focusable_area;");
    }

    /// <summary>Adds the script-side correlation state and committed text dispatch.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    private static string TransformDocument(string text)
    {
        text = TransformDocumentState(text);
        text = ReplaceOnce(
            text,
            "                InputEvent::Ime(ime_event) => self.handle_ime_event(cx, ime_event),",
            "                InputEvent::RpfKeyboard(keyboard_event, stroke) => self.rpf_handle_keyboard(cx, keyboard_event, stroke),\n" +
            "                InputEvent::RpfCommittedText(text, stroke) => self.rpf_commit_text(cx, text, stroke),\n" +
            "                InputEvent::RpfClearText => { self.rpf_clear_text(); InputEventResult::default() },\n" +
            "                InputEvent::Ime(ime_event) => self.handle_ime_event(cx, ime_event),");
        text = ReplaceOnce(
            text,
            "            if editing_host.perform_editing_action(cx, editing_action) {",
            "            let external_text = self.rpf_external_text_mode.get() && " +
            "matches!(editing_action, embedder_traits::EditingAction::InsertText(_));\n" +
            "            if external_text && matches!(editing_host, " +
            "crate::dom::document::editing::EditingContext::TextControl(_)) {\n" +
            "                return input_event_result | InputEventResult::Consumed;\n            }\n" +
            "            if !external_text && editing_host.perform_editing_action(cx, editing_action) {");
        return $"{text}\n#[path = \"rpf_text_input.rs\"]\nmod rpf_text_input;\n";
    }

    /// <summary>Adds correlation fields and their initial values.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed snapshot.</returns>
    private static string TransformDocumentState(string text)
    {
        text = ReplaceOnce(
            text,
            "    pending_input_events: DomRefCell<Vec<ConstellationInputEvent>>,",
            "    pending_input_events: DomRefCell<Vec<ConstellationInputEvent>>,\n" +
            "    rpf_text_stroke: Cell<u64>,\n    rpf_text_canceled: Cell<bool>,\n" +
            "    rpf_external_text_mode: Cell<bool>,\n    rpf_text_target: MutNullableDom<EventTarget>,");
        return ReplaceOnce(
            text,
            "            pending_input_events: Default::default(),",
            "            pending_input_events: Default::default(),\n" +
            "            rpf_text_stroke: Default::default(),\n            rpf_text_canceled: Default::default(),\n" +
            "            rpf_external_text_mode: Default::default(),\n            rpf_text_target: Default::default(),");
    }

    /// <summary>Requires a unique pinned source anchor.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <param name="anchor">The expected source.</param>
    /// <param name="replacement">The replacement source.</param>
    /// <returns>The replaced source.</returns>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"The pinned Servo text input anchor must occur exactly once: {anchor}");
        }

        return string.Concat(text.AsSpan(0, index), replacement, text.AsSpan(index + anchor.Length));
    }
}
