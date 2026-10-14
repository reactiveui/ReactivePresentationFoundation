// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.
//! Wave shaper oversampling controls added by ReactivePresentationFoundation.
//!
//! This child module keeps the pinned node's oversampling state transitions
//! next to the authored integration without replacing Servo's audio engine.

use super::{OVERSAMPLING_QUALITY, OverSampleType, SpeexResamplerState, WaveShaperNode};

/// Changes the render-rate factor and discards resampler history from the old rate.
pub(super) fn rpf_set_oversample(node: &mut WaveShaperNode, value: OverSampleType) {
    node.oversample = value;
    node.upsampler.clear();
    node.downsampler.clear();
}

/// Maintains one independent mono resampler for each active channel at the requested rates.
pub(super) fn rpf_prepare_resamplers(
    states: &mut Vec<SpeexResamplerState>,
    channels: usize,
    input_rate: usize,
    output_rate: usize,
) {
    if states
        .first()
        .is_some_and(|state| state.get_rate() != (input_rate, output_rate))
    {
        states.clear();
    }
    states.truncate(channels);
    while states.len() < channels {
        states.push(
            SpeexResamplerState::new(1, input_rate, output_rate, OVERSAMPLING_QUALITY)
                .expect("Couldnt create mono resampler"),
        );
    }
}
