// Copyright (c) Chris Pulman. All rights reserved.
// Licensed under the MIT License. See LICENSE in the repository root.
//! Owned live browsing-context name publication.
use super::*;

impl WindowProxy {
    pub(super) fn rpf_publish_frame_name(&self, name: &TracedDOMString) {
        let _ = self.global().script_to_constellation_chan().send(
            ScriptToConstellationMessage::RpfSetFrameName(self.browsing_context_id, name.to_string()),
        );
    }
}
