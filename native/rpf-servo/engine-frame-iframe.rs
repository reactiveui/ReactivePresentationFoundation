// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Resolve host loads against the native framing element's current security context.
use super::*;

impl HTMLIFrameElement {
    /// Publishes the live name when its content attribute changes or is removed.
    pub(super) fn rpf_update_frame_name(&self) {
        if let Some(window) = self.GetContentWindow() {
            window.set_name(&*self.upcast::<Element>().get_string_attribute(&local_name!("name")));
        }
    }

    pub(super) fn rpf_prepare_host_navigation(&self, load: &mut LoadData) -> TargetSnapshotParams {
        let document = self.owner_document();
        let window = self.owner_window();
        load.load_origin = LoadOrigin::Script(document.origin().snapshot());
        load.referrer = window.as_global_scope().get_referrer();
        load.referrer_policy = document.get_referrer_policy();
        load.policy_container = Some(window.as_global_scope().policy_container());
        load.inherited_secure_context = Some(window.as_global_scope().is_secure_context());
        load.inherited_insecure_requests_policy = Some(document.insecure_requests_policy());
        load.has_trustworthy_ancestor_origin = document.has_trustworthy_ancestor_or_current_origin();
        load.creation_sandboxing_flag_set = self.sandboxing_flag_set();
        load.destination = Destination::IFrame;
        load.container_document_encoding = load.url.origin().same_origin(&window.origin()).then(|| document.encoding());
        snapshot_self(self)
    }
}
