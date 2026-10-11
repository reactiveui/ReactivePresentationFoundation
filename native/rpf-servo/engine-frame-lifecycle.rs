// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Correlation tied to real browsing-context activation and pipeline completion.
use super::*;

pub(super) struct FrameRequest {
    pub view: WebViewId,
    pub context: BrowsingContextId,
    pub committed: bool,
    pub loaded: bool,
    pub final_url: String,
}

impl<STF, SWF> Constellation<STF, SWF>
where STF: ScriptThreadFactory, SWF: ServiceWorkerManagerFactory {
    pub(super) fn rpf_frame_load_complete(&mut self, pipeline_id: PipelineId) {
        let Some(pipeline) = self.pipelines.get(&pipeline_id) else { return; };
        let view = pipeline.webview_id;
        if let Some((id, _)) = pipeline.load_data.rpf_host_navigation {
            if let Some(request) = self.rpf_frame_requests.get_mut(&(view, id)) { request.loaded = true; }
        }
        self.rpf_frame_activate(pipeline_id, false);
    }

    pub(super) fn rpf_frame_activate(&mut self, pipeline_id: PipelineId, activation: bool) {
        let Some(pipeline) = self.pipelines.get(&pipeline_id) else { return; };
        let context = pipeline.browsing_context_id;
        if !self.browsing_contexts.get(&context).is_some_and(|ctx| ctx.pipeline_id == pipeline_id) { return; }
        let metadata = pipeline.load_data.rpf_host_navigation;
        let view = pipeline.webview_id;
        let final_url = pipeline.url.to_string();
        let loaded = pipeline.completely_loaded;
        let Some((id, _)) = metadata else {
            self.rpf_finish_frame_context(context, "superseded");
            if context == BrowsingContextId::from(view) {
                self.rpf_root_activate(pipeline_id, activation);
            }
            return;
        };
        let key = (view, id);
        if !self.rpf_frame_requests.contains_key(&key) {
            self.rpf_finish_frame_context(context, "superseded");
            if context == BrowsingContextId::from(view) {
                self.rpf_root_activate(pipeline_id, activation);
            }
            return;
        }
        let Some(request) = self.rpf_frame_requests.get_mut(&key) else { return; };
        request.final_url = final_url;
        request.loaded |= loaded;
        let commit = !request.committed;
        request.committed = true;
        let complete = request.loaded;
        if commit { self.rpf_emit_frame_notice(key, "committed"); }
        if complete {
            self.rpf_emit_frame_notice(key, "completed");
            self.rpf_frame_requests.remove(&key);
        }
    }

    fn rpf_root_activate(&mut self, pipeline_id: PipelineId, activation: bool) {
        let Some(pipeline) = self.pipelines.get(&pipeline_id) else { return; };
        let view = pipeline.webview_id;
        let initial = self.rpf_root_startup.get(&view) == Some(&pipeline_id);
        let loaded = pipeline.completely_loaded;
        if activation {
            self.rpf_root_documents.insert(view, (pipeline_id, false));
            self.rpf_root_notice(pipeline_id, if initial { "initial-committed" } else { "committed" });
        }
        let Some((active, completed)) = self.rpf_root_documents.get_mut(&view) else { return; };
        if *active != pipeline_id || *completed || !loaded { return; }
        *completed = true;
        self.rpf_root_notice(pipeline_id, if initial { "initial-completed" } else { "completed" });
        if initial { self.rpf_root_startup.remove(&view); }
    }

    pub(super) fn rpf_root_same_document(&self, pipeline_id: PipelineId) {
        self.rpf_root_notice(pipeline_id, "same-document");
    }

    fn rpf_root_notice(&self, pipeline_id: PipelineId, outcome: &str) {
        let Some(pipeline) = self.pipelines.get(&pipeline_id) else { return; };
        let context = pipeline.browsing_context_id;
        if context != BrowsingContextId::from(pipeline.webview_id) ||
            !self.browsing_contexts.get(&context).is_some_and(|ctx| ctx.pipeline_id == pipeline_id) { return; }
        self.embedder_proxy.send(embedder_traits::EmbedderMsg::RpfFrameNavigation(
            pipeline.webview_id, 0, context.to_string(), true, pipeline.url.to_string(), outcome.to_owned(),
        ));
    }

    pub(super) fn rpf_frame_pipeline_closed(&mut self, pipeline_id: PipelineId, outcome: &str) {
        let Some((id, _)) = self.pipelines.get(&pipeline_id).and_then(|p| p.load_data.rpf_host_navigation) else { return; };
        let key = (self.pipelines[&pipeline_id].webview_id, id);
        self.rpf_emit_frame_notice(key, outcome);
        self.rpf_frame_requests.remove(&key);
    }

    pub(super) fn rpf_frame_navigation_denied(&mut self, load: &LoadData) {
        let Some((id, Some(context))) = load.rpf_host_navigation else { return; };
        let Some(view) = self.browsing_contexts.get(&context).map(|ctx| ctx.webview_id) else { return; };
        self.rpf_emit_frame_notice((view, id), "denied");
        self.rpf_frame_requests.remove(&(view, id));
    }

    pub(super) fn rpf_finish_frame_context(&mut self, context: BrowsingContextId, outcome: &str) {
        let ids: Vec<_> = self.rpf_frame_requests.iter().filter_map(|(id, request)| (request.context == context).then_some(*id)).collect();
        for id in ids {
            self.rpf_emit_frame_notice(id, outcome);
            self.rpf_frame_requests.remove(&id);
        }
    }

    fn rpf_emit_frame_notice(&self, key: (WebViewId, u64), outcome: &str) {
        let Some(request) = self.rpf_frame_requests.get(&key) else { return; };
        self.embedder_proxy.send(embedder_traits::EmbedderMsg::RpfFrameNavigation(
            request.view, key.1, request.context.to_string(),
            request.context == BrowsingContextId::from(request.view), request.final_url.clone(), outcome.to_owned(),
        ));
    }
}
