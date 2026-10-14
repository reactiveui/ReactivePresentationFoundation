// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Independently authored navigation payload extension, compiled inside Servo's WebView module.
use super::WebView;
use http::{HeaderMap, Method};
use net_traits::request::{CacheMode, rpf_navigation_body::body_stream};
use servo_constellation_traits::{EmbedderToConstellationMessage, LoadData};
use std::sync::Arc;

impl WebView {
    /// Submits owned bytes to an existing native browsing context in this WebView.
    /// The receiver reports routing acceptance; callers must poll it without blocking Servo.
    pub fn rpf_load_target_navigation(
        &self,
        url: url::Url,
        target: String,
        request_id: u64,
        headers: HeaderMap,
        body: Option<Vec<u8>>,
        no_cache: bool,
    ) -> Result<std::sync::mpsc::Receiver<i32>, String> {
        let mut load = LoadData::new_for_new_unrelated_webview(url.into());
        load.rpf_host_navigation = Some((request_id, None));
        load.headers = headers;
        if let Some(bytes) = body {
            let bytes = Arc::new(bytes);
            load.method = Method::POST;
            load.data = Some(body_stream(bytes.clone())?);
            load.rpf_navigation_body = Some(bytes);
        }
        load.rpf_cache_mode = if no_cache { CacheMode::Reload } else { CacheMode::Default };
        let (sender, receiver) = std::sync::mpsc::channel();
        self.servo().constellation_proxy().send(
            EmbedderToConstellationMessage::RpfLoadTargetUrl(self.id(), target, load, sender),
        );
        Ok(receiver)
    }
    /// Reloads the current native navigation while retaining its request payload.
    pub fn rpf_reload_navigation(&self, no_cache: bool) {
        self.servo().constellation_proxy().send(EmbedderToConstellationMessage::RpfReloadNavigation(self.id(), no_cache));
    }

    /// Submits a native document navigation with headers, optional POST bytes, and cache mode.
    /// Reloads replace the current history entry; new loads push an entry.
    pub fn rpf_load_navigation(
        &self,
        url: url::Url,
        headers: HeaderMap,
        body: Option<Vec<u8>>,
        no_cache: bool,
        reload: bool,
    ) -> Result<(), String> {
        let mut load = LoadData::new_for_new_unrelated_webview(url.into());
        load.headers = headers;
        if let Some(bytes) = body {
            let bytes = Arc::new(bytes);
            load.method = Method::POST;
            load.data = Some(body_stream(bytes.clone())?);
            load.rpf_navigation_body = Some(bytes);
        }
        load.rpf_cache_mode = if no_cache { CacheMode::Reload } else { CacheMode::Default };
        load.reload_navigation = reload;
        self.servo().constellation_proxy().send(EmbedderToConstellationMessage::RpfLoadUrl(self.id(), load, reload));
        Ok(())
    }
}
