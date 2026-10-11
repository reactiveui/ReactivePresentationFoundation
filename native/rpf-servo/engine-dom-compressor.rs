// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

//! Independently authored DOM adapter for the Web Audio compressor contract.

use std::sync::Arc;
use std::sync::atomic::{AtomicU32, Ordering};

use dom_struct::dom_struct;
use js::context::JSContext;
use js::rust::HandleObject;
use script_bindings::reflector::reflect_dom_object_with_proto;
use script_bindings::trace::RootedTraceableBox;
use servo_media::audio::audio_node::{AudioNodeInit, AudioNodeType};
use servo_media::audio::dynamics_compressor_node::DynamicsCompressorOptions as EngineOptions;
use servo_media::audio::param::ParamType;

use crate::dom::audio::audionode::{AudioNode, AudioNodeOptionsHelper};
use crate::dom::audio::audioparam::AudioParam;
use crate::dom::audio::baseaudiocontext::BaseAudioContext;
use crate::dom::bindings::codegen::Bindings::AudioNodeBinding::{
    ChannelCountMode, ChannelInterpretation,
};
use crate::dom::bindings::codegen::Bindings::AudioParamBinding::AutomationRate;
use crate::dom::bindings::codegen::Bindings::DynamicsCompressorNodeBinding::{
    DynamicsCompressorNodeMethods, DynamicsCompressorOptions,
};
use crate::dom::bindings::error::{Error, Fallible};
use crate::dom::bindings::num::Finite;
use crate::dom::bindings::root::{DomRoot, MutNullableDom};
use crate::dom::window::Window;

#[dom_struct]
pub(crate) struct DynamicsCompressorNode {
    node: AudioNode,
    threshold: MutNullableDom<AudioParam>,
    knee: MutNullableDom<AudioParam>,
    ratio: MutNullableDom<AudioParam>,
    attack: MutNullableDom<AudioParam>,
    release: MutNullableDom<AudioParam>,
    #[no_trace]
    #[ignore_malloc_size_of = "shared with audio render thread"]
    reduction: Arc<AtomicU32>,
}

impl DynamicsCompressorNode {
    pub(crate) fn new(
        cx: &mut JSContext,
        window: &Window,
        context: &BaseAudioContext,
        options: &DynamicsCompressorOptions,
    ) -> Fallible<DomRoot<Self>> {
        Self::new_with_proto(cx, window, None, context, options)
    }

    fn new_with_proto(
        cx: &mut JSContext,
        window: &Window,
        proto: Option<HandleObject>,
        context: &BaseAudioContext,
        options: &DynamicsCompressorOptions,
    ) -> Fallible<DomRoot<Self>> {
        let channel_options = options.parent.unwrap_or(
            2,
            ChannelCountMode::Clamped_max,
            ChannelInterpretation::Speakers,
        );
        if AudioNode::channel_count_check(channel_options.count) ||
            channel_options.count > 2 || channel_options.mode == ChannelCountMode::Max {
            return Err(Error::NotSupported(None));
        }
        let reduction = Arc::new(AtomicU32::new(0.0_f32.to_bits()));
        let engine_options = EngineOptions {
            threshold: *options.threshold,
            knee: *options.knee,
            ratio: *options.ratio,
            attack: *options.attack,
            release: *options.release,
            reduction: Arc::clone(&reduction),
        };
        let node_id = AudioNode::generate_audio_node_id(
            cx, &channel_options, AudioNodeInit::DynamicsCompressionNode(engine_options), context,
        );
        // Root the owning DOM node before allocating any of its parameter objects.
        let inherited = RootedTraceableBox::new(Self {
            node: AudioNode::new_inherited(node_id, context, channel_options, 1, 1),
            threshold: MutNullableDom::new(None),
            knee: MutNullableDom::new(None),
            ratio: MutNullableDom::new(None),
            attack: MutNullableDom::new(None),
            release: MutNullableDom::new(None),
            reduction,
        });
        let compressor = reflect_dom_object_with_proto(cx, inherited.into_box(), window, proto);
        compressor.threshold.set(Some(&compressor.new_param(
            cx,
            window,
            context,
            (ParamType::CompressorThreshold, -24.0, -100.0, 0.0),
        )));
        compressor.knee.set(Some(&compressor.new_param(
            cx,
            window,
            context,
            (ParamType::CompressorKnee, 30.0, 0.0, 40.0),
        )));
        compressor.ratio.set(Some(&compressor.new_param(
            cx,
            window,
            context,
            (ParamType::CompressorRatio, 12.0, 1.0, 20.0),
        )));
        compressor.attack.set(Some(&compressor.new_param(
            cx,
            window,
            context,
            (ParamType::CompressorAttack, 0.003, 0.0, 1.0),
        )));
        compressor.release.set(Some(&compressor.new_param(
            cx,
            window,
            context,
            (ParamType::CompressorRelease, 0.25, 0.0, 1.0),
        )));
        Ok(compressor)
    }

    fn new_param(
        &self,
        cx: &mut JSContext,
        window: &Window,
        context: &BaseAudioContext,
        specification: (ParamType, f32, f32, f32),
    ) -> DomRoot<AudioParam> {
        let (id, default, minimum, maximum) = specification;
        AudioParam::new(
            cx,
            window,
            context,
            self.node.node_id(),
            AudioNodeType::DynamicsCompressionNode,
            id,
            AutomationRate::K_rate,
            default,
            minimum,
            maximum,
        )
    }
}

impl DynamicsCompressorNodeMethods<crate::DomTypeHolder> for DynamicsCompressorNode {
    fn Constructor(
        cx: &mut JSContext,
        window: &Window,
        proto: Option<HandleObject>,
        context: &BaseAudioContext,
        options: &DynamicsCompressorOptions,
    ) -> Fallible<DomRoot<Self>> {
        Self::new_with_proto(cx, window, proto, context, options)
    }

    fn Threshold(&self) -> DomRoot<AudioParam> {
        self.threshold.get().expect("initialized threshold")
    }
    fn Knee(&self) -> DomRoot<AudioParam> {
        self.knee.get().expect("initialized knee")
    }
    fn Ratio(&self) -> DomRoot<AudioParam> {
        self.ratio.get().expect("initialized ratio")
    }
    fn Attack(&self) -> DomRoot<AudioParam> {
        self.attack.get().expect("initialized attack")
    }
    fn Release(&self) -> DomRoot<AudioParam> {
        self.release.get().expect("initialized release")
    }

    fn Reduction(&self) -> Finite<f32> {
        Finite::wrap(f32::from_bits(self.reduction.load(Ordering::Relaxed)))
    }
}
