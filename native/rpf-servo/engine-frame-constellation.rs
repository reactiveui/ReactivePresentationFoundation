// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Owned native named-frame routing in the originating WebView.
use super::*;

impl<STF, SWF> Constellation<STF, SWF>
where
    STF: ScriptThreadFactory,
    SWF: ServiceWorkerManagerFactory,
{
    pub(super) fn rpf_set_frame_name(&mut self, source: PipelineId, context: BrowsingContextId, name: String) {
        let Some(sender) = self.pipelines.get(&source) else { return; };
        let active_sender = self.browsing_contexts.get(&sender.browsing_context_id)
            .is_some_and(|current| current.pipeline_id == source);
        let authorized = active_sender && (sender.browsing_context_id == context || sender.children.contains(&context));
        if authorized {
            self.rpf_frame_names.insert(context, name);
        }
    }

    pub(super) fn rpf_load_target_navigation(&mut self, view: WebViewId, target: String, mut load: LoadData, reply: std::sync::mpsc::Sender<i32>) {
        let root = BrowsingContextId::from(view);
        if !self.browsing_contexts.contains_key(&root) {
            let _ = reply.send(3);
            return;
        }
        if target.eq_ignore_ascii_case("_blank") {
            let _ = reply.send(2);
            return;
        }
        let context = if target.is_empty() || ["_self", "_parent", "_top"].iter().any(|name| target.eq_ignore_ascii_case(name)) {
            Some(root)
        } else {
            self.rpf_find_named_frame(root, &target)
        };
        let Some(context) = context else { let _ = reply.send(1); return; };
        let Some(pipeline) = self.browsing_contexts.get(&context).map(|context| context.pipeline_id) else {
            let _ = reply.send(1);
            return;
        };
        if self.pending_approval_navigations.contains_key(&pipeline) || self.rpf_frame_has_pending_change(view, context)
            || self.get_activity(pipeline) == DocumentActivity::Inactive {
            let _ = reply.send(4);
            return;
        }
        let Some((request_id, _)) = load.rpf_host_navigation else { let _ = reply.send(5); return; };
        if request_id == 0 || self.rpf_frame_requests.contains_key(&(view, request_id)) { let _ = reply.send(5); return; }
        let Some(mut inherited) = self.refresh_load_data(pipeline) else { let _ = reply.send(3); return; };
        inherited.url = load.url;
        inherited.method = load.method;
        inherited.headers = load.headers;
        inherited.data = load.data;
        inherited.rpf_navigation_body = load.rpf_navigation_body;
        inherited.rpf_cache_mode = load.rpf_cache_mode;
        inherited.srcdoc.clear();
        inherited.js_eval_result = None;
        inherited.is_initial_about_blank = false;
        inherited.reload_navigation = false;
        inherited.history_navigation = false;
        inherited.rpf_host_navigation = Some((request_id, Some(context)));
        load = inherited;
        self.rpf_finish_frame_context(context, "superseded");
        self.rpf_frame_requests.insert((view, request_id), super::rpf_frame_lifecycle::FrameRequest {
            view, context, committed: false, loaded: false, final_url: load.url.to_string(),
        });
        self.schedule_navigation(view, pipeline, load, NavigationHistoryBehavior::Push, TargetSnapshotParams::default());
        let _ = reply.send(0);
    }

    fn rpf_frame_has_pending_change(&self, view: WebViewId, mut context: BrowsingContextId) -> bool {
        let Some(webview) = self.webviews.get(&view) else { return true; };
        loop {
            if webview.pending_changes.iter().any(|change| change.browsing_context_id == context) { return true; }
            let Some(parent) = self.browsing_contexts.get(&context).and_then(|ctx| ctx.parent_pipeline_id) else { return false; };
            let Some(pipeline) = self.pipelines.get(&parent) else { return true; };
            context = pipeline.browsing_context_id;
        }
    }

    fn rpf_find_named_frame(&self, root: BrowsingContextId, name: &str) -> Option<BrowsingContextId> {
        let mut pending = vec![root];
        while let Some(id) = pending.pop() {
            let Some(context) = self.browsing_contexts.get(&id) else { continue; };
            if context.webview_id != self.browsing_contexts.get(&root)?.webview_id { continue; }
            let Some(pipeline) = self.pipelines.get(&context.pipeline_id) else { continue; };
            if self.rpf_frame_names.get(&id).is_some_and(|value| value == name) {
                return Some(id);
            }
            pending.extend(pipeline.children.iter().rev().copied());
        }
        None
    }
}
