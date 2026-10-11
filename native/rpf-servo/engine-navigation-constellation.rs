// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Independently authored payload handler, compiled inside Servo's constellation module.
use super::*;

impl<STF, SWF> Constellation<STF, SWF>
where
    STF: ScriptThreadFactory,
    SWF: ServiceWorkerManagerFactory,
{
    /// Reloads current native load data while replacing the current history entry.
    pub(super) fn rpf_reload_navigation(&mut self, view: WebViewId, no_cache: bool) {
        let Some(context) = self.browsing_contexts.get(&BrowsingContextId::from(view)) else { return; };
        let Some(mut load) = self.refresh_load_data(context.pipeline_id) else { return; };
        load.rpf_host_navigation = None;
        if load.method.as_str() == "POST" {
            if let Some(bytes) = &load.rpf_navigation_body {
                let Ok(body) = net_traits::request::rpf_navigation_body::body_stream(bytes.clone()) else { return; };
                load.data = Some(body);
            }
        }
        load.rpf_cache_mode = if no_cache { net_traits::request::CacheMode::Reload } else { net_traits::request::CacheMode::Default };
        load.reload_navigation = true;
        self.rpf_load_navigation(view, load, true);
    }

    /// Navigates the current top-level pipeline with an owned engine load payload.
    pub(super) fn rpf_load_navigation(&mut self, view: WebViewId, load: LoadData, reload: bool) {
        let Some(context) = self.browsing_contexts.get(&BrowsingContextId::from(view)) else {
            return;
        };
        let pipeline = context.pipeline_id;
        let history = if reload { NavigationHistoryBehavior::Replace } else { NavigationHistoryBehavior::Push };
        self.load_url(view, pipeline, load, history, TargetSnapshotParams::default());
    }
}
