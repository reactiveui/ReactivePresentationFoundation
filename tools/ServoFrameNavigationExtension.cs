// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Tools;

/// <summary>Connects owned frame names and native payload routing to pinned Servo source.</summary>
internal static class ServoFrameNavigationExtension
{
    /// <summary>Gets the independently authored modules and their destinations.</summary>
    internal static (string ExternalRelativePath, string RepositoryModuleName)[] Modules =>
    [
        ("components/constellation/rpf_frame_constellation.rs", "engine-frame-constellation.rs"),
        ("components/script/dom/window/rpf_frame_windowproxy.rs", "engine-frame-windowproxy.rs"),
        ("components/constellation/rpf_frame_lifecycle.rs", "engine-frame-lifecycle.rs"),
        ("components/script/dom/html/embedded_content/rpf_frame_iframe.rs", "engine-frame-iframe.rs"),
    ];

    /// <summary>Transforms a single composed external source snapshot.</summary>
    /// <param name="relativePath">The external source path.</param>
    /// <param name="text">The composed source text.</param>
    /// <returns>The transformed source.</returns>
    internal static string Transform(string relativePath, string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        return relativePath.Replace('\\', '/') switch
        {
            "components/constellation/constellation.rs" => TransformConstellation(text),
            "components/shared/constellation/lib.rs" => ReplaceOnce(
                text,
                "    LoadUrl(WebViewId, UrlRequest),",
                "    LoadUrl(WebViewId, UrlRequest),\n    /// Owned host navigation within this WebView.\n" +
                "    RpfLoadTargetUrl(WebViewId, String, LoadData, std::sync::mpsc::Sender<i32>),"),
            "components/shared/constellation/from_script_message.rs" => TransformLoadData(text),
            "components/shared/embedder/lib.rs" => ReplaceOnce(
                text,
                "pub enum EmbedderMsg {",
                "pub enum EmbedderMsg {\n    /// Correlated native target navigation lifecycle.\n" +
                "    RpfFrameNavigation(WebViewId, u64, String, bool, String, String),"),
            "components/servo/servo.rs" => TransformServo(text),
            "components/servo/webview_delegate.rs" => ReplaceOnce(
                text,
                "pub trait WebViewDelegate {",
                "pub trait WebViewDelegate {\n    /// Reports genuine target activation and completion.\n" +
                "    fn rpf_frame_navigation(&self, _view: WebView, _id: u64, _context: String, _root: bool, _url: String, _outcome: String) {}"),
            "components/script/dom/html/embedded_content/htmliframeelement.rs" => TransformIFrame(text),
            "components/constellation/tracing.rs" => TransformTracing(text),
            "components/script/dom/window/windowproxy.rs" => TransformWindowProxy(text),
            _ => text,
        };
    }

    /// <summary>Adds the registry and delegates native messages to the owned router.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformConstellation(string text)
    {
        text = ReplaceOnce(
            text,
            "    browsing_contexts: FxHashMap<BrowsingContextId, BrowsingContext>,",
            "    browsing_contexts: FxHashMap<BrowsingContextId, BrowsingContext>,\n    rpf_frame_names: FxHashMap<BrowsingContextId, String>,\n" +
            "    rpf_frame_requests: FxHashMap<(WebViewId, u64), rpf_frame_lifecycle::FrameRequest>,\n" +
            "    rpf_root_documents: FxHashMap<WebViewId, (PipelineId, bool)>,\n" +
            "    rpf_root_startup: FxHashMap<WebViewId, PipelineId>,");
        text = ReplaceOnce(
            text,
            "                    browsing_contexts: Default::default(),",
            "                    browsing_contexts: Default::default(),\n                    rpf_frame_names: Default::default(),\n" +
            "                    rpf_frame_requests: Default::default(),\n" +
            "                    rpf_root_documents: Default::default(),\n" +
            "                    rpf_root_startup: Default::default(),");
        text = ReplaceOnce(
            text,
            "            EmbedderToConstellationMessage::LoadUrl(webview_id, url_request) => {",
            "            EmbedderToConstellationMessage::RpfLoadTargetUrl(view, target, load, reply) => {\n" +
            "                self.rpf_load_target_navigation(view, target, load, reply);\n            },\n" +
            "            EmbedderToConstellationMessage::LoadUrl(webview_id, url_request) => {");
        text = ReplaceOnce(
            text,
            "            ScriptToConstellationMessage::SetFinalUrl(final_url) => {",
            "            ScriptToConstellationMessage::RpfSetFrameName(context, name) => {\n" +
            "                self.rpf_set_frame_name(source_pipeline_id, context, name);\n            },\n" +
            "            ScriptToConstellationMessage::SetFinalUrl(final_url) => {");
        text = ReplaceOnce(
            text,
            "        debug!(\"{}: Closing\", browsing_context_id);",
            "        debug!(\"{}: Closing\", browsing_context_id);\n        self.rpf_frame_names.remove(&browsing_context_id);\n" +
            "        self.rpf_finish_frame_context(browsing_context_id, \"closed\");");
        text = TransformLifecycle(TransformRootCreation(text));
        return $"{text}\n#[path = \"rpf_frame_constellation.rs\"]\nmod rpf_frame_constellation;\n#[path = \"rpf_frame_lifecycle.rs\"]\nmod rpf_frame_lifecycle;\n";
    }

    /// <summary>Identifies bootstrap documents at actual view creation and clears retired state.</summary>
    /// <param name="text">The composed constellation source.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformRootCreation(string text)
    {
        text = ReplaceOnce(
            text,
            "        let load_data = LoadData::new_for_new_unrelated_webview(url);",
            "        let load_data = LoadData::new_for_new_unrelated_webview(url);\n" +
            "        if load_data.url.as_str() == \"about:blank\" { self.rpf_root_startup.insert(webview_id, pipeline_id); }");
        return ReplaceOnce(
            text,
            "        debug!(\"{webview_id}: Closing\");",
            "        debug!(\"{webview_id}: Closing\");\n" +
            "        self.rpf_root_startup.remove(&webview_id);\n        self.rpf_root_documents.remove(&webview_id);");
    }

    /// <summary>Carries host correlation with serialized native load data.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformLoadData(string text)
    {
        text = ReplaceOnce(
            text,
            "    pub data: Option<RequestBody>,",
            "    pub data: Option<RequestBody>,\n" +
            "    /// Owned host request identity and resolved target context.\n    #[serde(default)]\n" +
            "    pub rpf_host_navigation: Option<(u64, Option<BrowsingContextId>)>,");
        text = ReplaceOnce(text, "            data: None,", "            data: None,\n            rpf_host_navigation: None,");
        return ReplaceOnce(
            text,
            "    SetFinalUrl(ServoUrl),",
            "    /// Owned live browsing-context name publication.\n" +
            "    RpfSetFrameName(BrowsingContextId, String),\n    SetFinalUrl(ServoUrl),");
    }

    /// <summary>Hooks lifecycle events at native activation, completion and closure.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformLifecycle(string text)
    {
        text = ReplaceOnce(
            text,
            "        if load_data.is_initial_about_blank {",
            """
                    if load_data.rpf_host_navigation.is_some() {
                        // The host already raised its navigation policy event. Native security checks remain in load_url/script.
                        self.handle_allow_navigation_response(source_id, true);
                    } else if load_data.is_initial_about_blank {
            """);
        return TransformClosure(TransformActivation(text));
    }

    /// <summary>Connects actual history activation and pipeline load completion.</summary>
    /// <param name="text">The composed constellation source.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformActivation(string text)
    {
        text = ReplaceOnce(
            text,
            "        self.set_frame_tree_for_webview(change.webview_id);",
            "        self.set_frame_tree_for_webview(change.webview_id);\n        self.rpf_frame_activate(change.new_pipeline_id, true);");
        text = TransformRootHistory(text);
        return ReplaceOnce(
            text,
            "        // We need to make sure the pipeline that has finished loading is the current",
            "        if !aborted {\n            self.rpf_frame_load_complete(pipeline_id);\n        }\n\n" +
            "        // We need to make sure the pipeline that has finished loading is the current");
    }

    /// <summary>Publishes same-document changes and live history entry activation.</summary>
    /// <param name="text">The composed source.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformRootHistory(string text)
    {
        text = ReplaceOnce(
            text,
            "        self.update_activity(new_pipeline_id);",
            "        self.update_activity(new_pipeline_id);\n        self.rpf_frame_activate(new_pipeline_id, true);");
        text = ReplaceOnce(
            text,
            "        let msg = ScriptThreadMessage::UpdateHistoryState(pipeline_id, history_state_id, url);",
            "        self.rpf_root_same_document(pipeline_id);\n" +
            "        let msg = ScriptThreadMessage::UpdateHistoryState(pipeline_id, history_state_id, url);");
        text = ReplaceOnce(
            text,
            "        webview.session_history.push_diff(diff);\n        self.notify_history_changed(webview_id);",
            "        webview.session_history.push_diff(diff);\n        self.rpf_root_same_document(pipeline_id);\n" +
            "        self.notify_history_changed(webview_id);");
        text = ReplaceOnce(
            text,
            "        let Some(webview) = self.webviews.get_mut(&webview_id) else {\n" +
            "            return warn!(\"Ignoring navigation in non-existent WebView ({webview_id:?}).\");",
            "        self.rpf_root_same_document(pipeline_id);\n" +
            "        let Some(webview) = self.webviews.get_mut(&webview_id) else {\n" +
            "            return warn!(\"Ignoring navigation in non-existent WebView ({webview_id:?}).\");");
        return ReplaceOnce(
            text,
            "        webview\n            .session_history\n            .replace_history_state(pipeline_id, history_state_id, url);",
            "        webview\n            .session_history\n            .replace_history_state(pipeline_id, history_state_id, url);\n" +
            "        self.rpf_root_same_document(pipeline_id);");
    }

    /// <summary>Settles native denial, abort and pipeline closure.</summary>
    /// <param name="text">The composed constellation source.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformClosure(string text)
    {
        text = ReplaceOnce(
            text,
            "        debug!(\"{}: Closing\", pipeline_id);",
            "        debug!(\"{}: Closing\", pipeline_id);\n        self.rpf_frame_pipeline_closed(pipeline_id, \"closed\");");
        text = ReplaceOnce(
            text,
            """
                        } else {
                            if let Some((sender, id)) = &self.webdriver_load_status_sender &&
                                pipeline_id == *id
        """,
            """
                        } else {
                            self.rpf_frame_navigation_denied(&pending.load_data);
                            if let Some((sender, id)) = &self.webdriver_load_status_sender &&
                                pipeline_id == *id
        """);
        return ReplaceOnce(
            text,
            "    fn handle_abort_load_url_msg(&mut self, webview_id: WebViewId, new_pipeline_id: PipelineId) {",
            "    fn handle_abort_load_url_msg(&mut self, webview_id: WebViewId, new_pipeline_id: PipelineId) {\n" +
            "        self.rpf_frame_pipeline_closed(new_pipeline_id, \"aborted\");");
    }

    /// <summary>Dispatches native target lifecycle messages to the view delegate.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformServo(string text) => ReplaceOnce(
        text,
        "            EmbedderMsg::NotifyLoadStatusChanged(webview_id, load_status) => {",
        """
                    EmbedderMsg::RpfFrameNavigation(view, id, context, root, url, outcome) => {
                        if let Some(webview) = self.get_webview_handle(view) {
                            webview.delegate().rpf_frame_navigation(webview, id, context, root, url, outcome);
                        }
                    },
                    EmbedderMsg::NotifyLoadStatusChanged(webview_id, load_status) => {
        """);

    /// <summary>Snapshots live iframe security policy when routing a host request.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformIFrame(string text)
    {
        text = ReplaceOnce(
            text,
            """
                pub(crate) fn navigate_or_reload_child_browsing_context(
                    &self,
                    cx: &mut JSContext,
                    load_data: LoadData,
            """,
            """
                pub(crate) fn navigate_or_reload_child_browsing_context(
                    &self,
                    cx: &mut JSContext,
                    mut load_data: LoadData,
            """);
        text = ReplaceOnce(
            text,
            """
                ) {
                    self.start_new_pipeline(
                        cx,
                        load_data,
            """,
            """
                ) {
                    let target_snapshot_params = if load_data.rpf_host_navigation.is_some() {
                        self.rpf_prepare_host_navigation(&mut load_data)
                    } else { target_snapshot_params };
                    self.start_new_pipeline(
                        cx,
                        load_data,
            """);
        return $"{text}\n#[path = \"rpf_frame_iframe.rs\"]\nmod rpf_frame_iframe;\n";
    }

    /// <summary>Publishes initial and changed names from live window proxies.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformWindowProxy(string text)
    {
        text = ReplaceOnce(
            text,
            "        *self.name.borrow_mut() = name.traced();",
            "        self.rpf_publish_frame_name(&name);\n        *self.name.borrow_mut() = name.traced();");
        return $"{text}\n#[path = \"rpf_frame_windowproxy.rs\"]\nmod rpf_frame_windowproxy;\n";
    }

    /// <summary>Registers the owned frame messages with native tracing.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <returns>The transformed source.</returns>
    private static string TransformTracing(string text)
    {
        text = ReplaceOnce(
            text,
            "                Self::AllowNavigationResponse(..) => target!(\"AllowNavigationResponse\"),",
            "                Self::RpfLoadTargetUrl(..) => target!(\"RpfLoadTargetUrl\"),\n" +
            "                Self::AllowNavigationResponse(..) => target!(\"AllowNavigationResponse\"),");
        return ReplaceOnce(
            text,
            "                Self::SetFinalUrl(..) => target!(\"SetFinalUrl\"),",
            "                Self::RpfSetFrameName(..) => target!(\"RpfSetFrameName\"),\n" +
            "                Self::SetFinalUrl(..) => target!(\"SetFinalUrl\"),");
    }

    /// <summary>Rejects missing or duplicated pinned source anchors.</summary>
    /// <param name="text">The source snapshot.</param>
    /// <param name="anchor">The unique source anchor.</param>
    /// <param name="replacement">The authored replacement.</param>
    /// <returns>The transformed source.</returns>
    private static string ReplaceOnce(string text, string anchor, string replacement)
    {
        anchor = anchor.Replace("\r\n", "\n", StringComparison.Ordinal);
        replacement = replacement.Replace("\r\n", "\n", StringComparison.Ordinal);
        var index = text.IndexOf(anchor, StringComparison.Ordinal);
        if (index < 0 || text.IndexOf(anchor, index + anchor.Length, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidDataException($"Pinned Servo frame source anchor is missing or duplicated: {anchor}");
        }

        return text.Replace(anchor, replacement, StringComparison.Ordinal);
    }
}
