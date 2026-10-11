// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

//! Independently authored DOM adapter for Web Audio wave shaping.

use std::cell::Cell;

use dom_struct::dom_struct;
use js::context::JSContext;
use js::rust::{CustomAutoRooterGuard, HandleObject};
use js::typedarray::{Float32, Float32Array, HeapFloat32Array};
use script_bindings::cell::DomRefCell;
use script_bindings::reflector::reflect_dom_object_with_proto;
use script_bindings::trace::RootedTraceableBox;
use servo_media::audio::audio_node::{AudioNodeInit, AudioNodeMessage};
use servo_media::audio::wave_shaper_node::{
    OverSampleType as EngineOverSampleType, WaveShaperNodeMessage, WaveShaperNodeOptions,
};

use crate::dom::audio::audionode::{AudioNode, AudioNodeOptionsHelper};
use crate::dom::audio::baseaudiocontext::BaseAudioContext;
use crate::dom::bindings::buffer_source::HeapBufferSource;
use crate::dom::bindings::codegen::Bindings::AudioNodeBinding::{
    ChannelCountMode, ChannelInterpretation,
};
use crate::dom::bindings::codegen::Bindings::WaveShaperNodeBinding::{
    OverSampleType, WaveShaperNodeMethods, WaveShaperOptions,
};
use crate::dom::bindings::error::{Error, Fallible};
use crate::dom::bindings::root::DomRoot;
use crate::dom::window::Window;

#[dom_struct]
pub(crate) struct WaveShaperNode {
    node: AudioNode,
    #[ignore_malloc_size_of = "mozjs"]
    curve: DomRefCell<HeapBufferSource<Float32>>,
    curve_set: Cell<bool>,
    oversample: Cell<OverSampleType>,
}

impl WaveShaperNode {
    pub(crate) fn new(
        cx: &mut JSContext,
        window: &Window,
        context: &BaseAudioContext,
        options: &WaveShaperOptions,
    ) -> Fallible<DomRoot<Self>> {
        Self::new_with_proto(cx, window, None, context, options)
    }

    fn new_with_proto(
        cx: &mut JSContext,
        window: &Window,
        proto: Option<HandleObject>,
        context: &BaseAudioContext,
        options: &WaveShaperOptions,
    ) -> Fallible<DomRoot<Self>> {
        let samples = options
            .curve
            .as_ref()
            .map(|values| values.iter().map(|value| **value).collect::<Vec<f32>>());
        let curve = Self::copy_curve(cx, samples.as_deref())?;
        let has_curve = samples.is_some();
        let channel_options =
            options
                .parent
                .unwrap_or(2, ChannelCountMode::Max, ChannelInterpretation::Speakers);
        if AudioNode::channel_count_check(channel_options.count) {
            return Err(Error::NotSupported(None));
        }
        let node_id = AudioNode::generate_audio_node_id(
            cx,
            &channel_options,
            AudioNodeInit::WaveShaperNode(WaveShaperNodeOptions {
                curve: samples,
                oversample: Self::engine_oversample(options.oversample),
            }),
            context,
        );
        let inherited = RootedTraceableBox::new(Self {
            node: AudioNode::new_inherited(node_id, context, channel_options, 1, 1),
            curve: DomRefCell::new((*curve).clone()),
            curve_set: Cell::new(has_curve),
            oversample: Cell::new(options.oversample),
        });
        Ok(reflect_dom_object_with_proto(
            cx,
            inherited.into_box(),
            window,
            proto,
        ))
    }

    fn copy_curve(
        cx: &mut JSContext,
        samples: Option<&[f32]>,
    ) -> Fallible<RootedTraceableBox<HeapBufferSource<Float32>>> {
        let curve = RootedTraceableBox::new(HeapBufferSource::default());
        if let Some(samples) = samples {
            if samples.len() < 2 {
                return Err(Error::InvalidState(None));
            }
            curve.set_data(cx, samples).map_err(|_| Error::JSFailed)?;
        }
        Ok(curve)
    }

    fn engine_oversample(value: OverSampleType) -> EngineOverSampleType {
        match value {
            OverSampleType::None => EngineOverSampleType::None,
            OverSampleType::_2x => EngineOverSampleType::Double,
            OverSampleType::_4x => EngineOverSampleType::Quadruple,
        }
    }
}

impl WaveShaperNodeMethods<crate::DomTypeHolder> for WaveShaperNode {
    fn Constructor(
        cx: &mut JSContext,
        window: &Window,
        proto: Option<HandleObject>,
        context: &BaseAudioContext,
        options: &WaveShaperOptions,
    ) -> Fallible<DomRoot<Self>> {
        Self::new_with_proto(cx, window, proto, context, options)
    }

    fn GetCurve(&self) -> Fallible<Option<RootedTraceableBox<HeapFloat32Array>>> {
        let curve = self.curve.borrow();
        if !curve.is_initialized() {
            return Ok(None);
        }
        curve
            .get_typed_array()
            .map(Some)
            .map_err(|_| Error::InvalidState(Some("The shaping curve is unavailable".to_owned())))
    }

    fn SetCurve(
        &self,
        cx: &mut JSContext,
        value: CustomAutoRooterGuard<Option<Float32Array>>,
    ) -> Fallible<()> {
        if value.is_some() && self.curve_set.get() {
            return Err(Error::InvalidState(None));
        }
        let samples = match value.as_ref() {
            Some(array) => {
                if array.is_shared() {
                    return Err(Error::Type(
                        c"The shaping curve cannot use a shared buffer".to_owned(),
                    ));
                }
                if array.len() < 2 {
                    return Err(Error::InvalidState(None));
                }
                Some(array.to_vec().ok_or(Error::InvalidState(None))?)
            }
            None => None,
        };
        let curve = Self::copy_curve(cx, samples.as_deref())?;
        *self.curve.safe_borrow_mut(cx.no_gc()) = (*curve).clone();
        // Clearing the active curve does not reopen the one-time assignment slot.
        if samples.is_some() {
            self.curve_set.set(true);
        }
        self.node.message(AudioNodeMessage::WaveShaperNode(
            WaveShaperNodeMessage::SetCurve(samples),
        ));
        Ok(())
    }

    fn Oversample(&self) -> OverSampleType {
        self.oversample.get()
    }

    fn SetOversample(&self, value: OverSampleType) {
        self.oversample.set(value);
        self.node.message(AudioNodeMessage::WaveShaperNode(
            WaveShaperNodeMessage::SetOversample(Self::engine_oversample(value)),
        ));
    }
}
