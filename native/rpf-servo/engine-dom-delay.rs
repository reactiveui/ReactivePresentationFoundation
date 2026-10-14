// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

//! Rooted DOM adapter for the standard Web Audio delay line.

use dom_struct::dom_struct;
use js::context::JSContext;
use js::rust::HandleObject;
use script_bindings::reflector::reflect_dom_object_with_proto;
use script_bindings::trace::RootedTraceableBox;
use servo_media::audio::audio_node::{AudioNodeInit, AudioNodeType};
use servo_media::audio::delay_node::DelayNodeOptions;
use servo_media::audio::param::ParamType;

use crate::dom::audio::audionode::{AudioNode, AudioNodeOptionsHelper};
use crate::dom::audio::audioparam::AudioParam;
use crate::dom::audio::baseaudiocontext::BaseAudioContext;
use crate::dom::bindings::codegen::Bindings::AudioNodeBinding::{
    ChannelCountMode, ChannelInterpretation,
};
use crate::dom::bindings::codegen::Bindings::AudioParamBinding::AutomationRate;
use crate::dom::bindings::codegen::Bindings::DelayNodeBinding::{DelayNodeMethods, DelayOptions};
use crate::dom::bindings::error::{Error, Fallible};
use crate::dom::bindings::root::{DomRoot, MutNullableDom};
use crate::dom::window::Window;

#[dom_struct]
pub(crate) struct DelayNode {
    node: AudioNode,
    delay_time: MutNullableDom<AudioParam>,
}

impl DelayNode {
    pub(crate) fn new(
        cx: &mut JSContext,
        window: &Window,
        context: &BaseAudioContext,
        options: &DelayOptions,
    ) -> Fallible<DomRoot<Self>> {
        Self::new_with_proto(cx, window, None, context, options)
    }

    fn new_with_proto(
        cx: &mut JSContext,
        window: &Window,
        proto: Option<HandleObject>,
        context: &BaseAudioContext,
        options: &DelayOptions,
    ) -> Fallible<DomRoot<Self>> {
        let maximum = *options.maxDelayTime;
        if !(maximum > 0.0 && maximum < 180.0) {
            return Err(Error::NotSupported(None));
        }
        let channels =
            options
                .parent
                .unwrap_or(2, ChannelCountMode::Max, ChannelInterpretation::Speakers);
        let inherited = RootedTraceableBox::new(Self {
            node: AudioNode::new_inherited(
                cx,
                AudioNodeInit::DelayNode(DelayNodeOptions {
                    max_delay_time: maximum,
                    delay_time: (*options.delayTime).clamp(0.0, maximum) as f32,
                }),
                context,
                channels,
                1,
                1,
            )?,
            delay_time: MutNullableDom::new(None),
        });
        let delay = reflect_dom_object_with_proto(cx, inherited.into_box(), window, proto);
        // The node is rooted before allocating its parameter, which can trigger collection.
        let parameter = AudioParam::new(
            cx,
            window,
            context,
            delay.node.node_id(),
            AudioNodeType::DelayNode,
            ParamType::DelayTime,
            AutomationRate::A_rate,
            0.0,
            0.0,
            maximum as f32,
        );
        delay.delay_time.set(Some(&parameter));
        Ok(delay)
    }
}

impl DelayNodeMethods<crate::DomTypeHolder> for DelayNode {
    fn Constructor(
        cx: &mut JSContext,
        window: &Window,
        proto: Option<HandleObject>,
        context: &BaseAudioContext,
        options: &DelayOptions,
    ) -> Fallible<DomRoot<Self>> {
        Self::new_with_proto(cx, window, proto, context, options)
    }

    fn DelayTime(&self) -> DomRoot<AudioParam> {
        self.delay_time
            .get()
            .expect("delay parameter initialized before exposure")
    }
}
