// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Creates independently authored cancellation hooks against exact pinned source anchors.</summary>
internal static class ServoPointerCancellationExtension
{
    /// <summary>Applies cancellation declarations without writing external files.</summary>
    /// <param name="relativePath">The checkout-relative source path.</param>
    /// <param name="text">The current composed source text.</param>
    /// <returns>The source with the first-party cancellation hooks.</returns>
    internal static string Transform(string relativePath, string text)
    {
        if (relativePath == "components/shared/embedder/input_events.rs")
        {
            return TransformEvents(text);
        }

        if (relativePath == "components/constellation/constellation.rs")
        {
            return ReplaceOnce(text, "        if let InputEvent::MouseButton(event) = &event.event {", """
                        if matches!(event.event, InputEvent::RpfMouseCanceled(_)) {
                            self.pressed_mouse_buttons = MouseButtons::empty();
                        }
                        if let InputEvent::MouseButton(event) = &event.event {
                """);
        }

        if (relativePath == "components/constellation/constellation_webview.rs")
        {
            return TransformView(text);
        }

        if (relativePath == "components/constellation/tracing.rs")
        {
            return ReplaceOnce(text, "                InputEvent::MouseMove(..) => target_variant!(\"MouseMove\"),", """
                            InputEvent::RpfMouseCanceled(..) => target_variant!("RpfMouseCanceled"),
                            InputEvent::MouseMove(..) => target_variant!("MouseMove"),
                """);
        }

        return relativePath == "components/script/dom/document/document_event_handler.rs" ? TransformDocument(text) : text;
    }

    /// <summary>Defines the cancellation input event and its ordered hit-test point.</summary>
    /// <param name="text">The current event definitions.</param>
    /// <returns>The transformed event definitions.</returns>
    private static string TransformEvents(string text)
    {
        text = ReplaceOnce(text, "    MouseLeftViewport(MouseLeftViewportEvent),", """
                /// RPF-owned cancellation of the current mouse pointer gesture.
                RpfMouseCanceled(MouseMoveEvent),
                MouseLeftViewport(MouseLeftViewportEvent),
            """);
        return ReplaceOnce(text, "            InputEvent::MouseLeftViewport(_) => None,", """
                        InputEvent::RpfMouseCanceled(event) => Some(event.point),
                        InputEvent::MouseLeftViewport(_) => None,
            """);
    }

    /// <summary>Retains the pressed frame as the cancellation routing target.</summary>
    /// <param name="text">The current constellation view source.</param>
    /// <returns>The transformed view source.</returns>
    private static string TransformView(string text)
    {
        text = ReplaceOnce(text, "    pub hovered_browsing_context_id: Option<BrowsingContextId>,", """
                pub hovered_browsing_context_id: Option<BrowsingContextId>,
                /// RPF-owned frame holding the current mouse gesture.
                rpf_pressed_browsing_context_id: Option<BrowsingContextId>,
            """);
        text = ReplaceOnce(text, "            hovered_browsing_context_id: None,", """
                        hovered_browsing_context_id: None,
                        rpf_pressed_browsing_context_id: None,
            """);
        text = ReplaceOnce(text, "        if let Some(hit_test_result) = &event.hit_test_result {", """
                    if matches!(event.event.event, InputEvent::RpfMouseCanceled(_)) {
                        let context = self.rpf_pressed_browsing_context_id.unwrap_or(self.focused_browsing_context_id);
                        return browsing_contexts.get(&context).map(|context| context.pipeline_id);
                    }
                    if let Some(hit_test_result) = &event.hit_test_result {
            """);
        text = ReplaceOnce(text, "        let mut update_hovered_browsing_context =", """
                    if matches!(&event.event.event, InputEvent::MouseButton(button) if button.action == embedder_traits::MouseButtonAction::Down) {
                        self.rpf_pressed_browsing_context_id = Some(pipeline.browsing_context_id);
                    }
                    if matches!(event.event.event, InputEvent::RpfMouseCanceled(_)) || event.pressed_mouse_buttons.is_empty() {
                        self.rpf_pressed_browsing_context_id = None;
                    }
                    let mut update_hovered_browsing_context =
            """);
        return ReplaceOnce(text, "        if let InputEvent::MouseLeftViewport(_) = &event.event.event {", """
                    if matches!(event.event.event, InputEvent::RpfMouseCanceled(_)) {
                        update_hovered_browsing_context(None, false);
                    }
                    if let InputEvent::MouseLeftViewport(_) = &event.event.event {
            """);
    }

    /// <summary>Attaches cancellation state and dispatch to the real DOM input queue.</summary>
    /// <param name="text">The current document event handler source.</param>
    /// <returns>The transformed document event handler source.</returns>
    private static string TransformDocument(string text)
    {
        text = ReplaceOnce(text, "    mouse_button_state: Cell<MouseButtons>,", """
                mouse_button_state: Cell<MouseButtons>,
                /// RPF-owned last Down target for cancellation after hover leaves.
                rpf_mouse_down_target: MutNullableDom<Element>,
            """);
        text = ReplaceOnce(text, "            mouse_button_state: Cell::new(MouseButtons::empty()),", """
                        mouse_button_state: Cell::new(MouseButtons::empty()),
                        rpf_mouse_down_target: Default::default(),
            """);
        text = ReplaceOnce(text, "                InputEvent::MouseButton(mouse_button_event) => {", """
                            InputEvent::RpfMouseCanceled(_) => {
                                self.rpf_cancel_mouse_gesture(cx);
                                self.handle_mouse_left_viewport_event(cx, &event, &MouseLeftViewportEvent::default());
                                InputEventResult::default()
                            },
                            InputEvent::MouseButton(mouse_button_event) => {
            """);
        text = ReplaceOnce(text, "            MouseButtonAction::Down => {\n                // Step 6. Dispatch pointerdown event.", """
                        MouseButtonAction::Down => {
                            self.rpf_mouse_down_target.set(Some(&element));
                            // Step 6. Dispatch pointerdown event.
            """);
        text = ReplaceOnce(
            text,
            "            .take_while(|node| *node != *common_ancestor)",
            "            .take_while(|node| related_target.is_none() || *node != *common_ancestor)");
        return $"{text}\n#[path = \"rpf_pointer_cancel.rs\"]\nmod rpf_pointer_cancel;\n";
    }

    /// <summary>Replaces one exact anchor and rejects source drift.</summary>
    /// <param name="text">The source text.</param>
    /// <param name="anchor">The unique pinned anchor.</param>
    /// <param name="replacement">The independently authored replacement.</param>
    /// <returns>The transformed source text.</returns>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo cancellation source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
