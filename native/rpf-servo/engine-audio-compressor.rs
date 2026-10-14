// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

//! Independently authored dynamics processing for the pinned Servo media engine.

use malloc_size_of_derive::MallocSizeOf;
use std::sync::Arc;
use std::sync::atomic::{AtomicU32, Ordering};

use crate::audio_node::{AudioNodeEngine, AudioNodeType, BlockInfo, ChannelInfo};
use crate::block::{Chunk, FRAMES_PER_BLOCK_USIZE, Tick};
use crate::param::{AutomationEvent, Param, ParamType};

const LOOK_AHEAD_SECONDS: f32 = 0.006;
const CHANNEL_LIMIT: usize = 2;
const DETECTOR_FLOOR: f32 = 0.0001;
const GAIN_FLOOR: f32 = 1.0e-20;

#[derive(Clone, Debug, MallocSizeOf)]
pub struct DynamicsCompressorOptions {
    pub threshold: f32,
    pub knee: f32,
    pub ratio: f32,
    pub attack: f32,
    pub release: f32,
    #[ignore_malloc_size_of = "shared atomic meter"]
    pub reduction: Arc<AtomicU32>,
}

impl Default for DynamicsCompressorOptions {
    fn default() -> Self {
        Self {
            threshold: -24.0,
            knee: 30.0,
            ratio: 12.0,
            attack: 0.003,
            release: 0.25,
            reduction: Arc::new(AtomicU32::new(0.0_f32.to_bits())),
        }
    }
}

struct ChannelState {
    delay: Vec<f32>,
    cursor: usize,
    pending: usize,
}

impl ChannelState {
    fn new(length: usize) -> Self {
        Self {
            delay: vec![0.0; length],
            cursor: 0,
            pending: 0,
        }
    }

    fn delayed(&mut self, sample: f32, whole: usize, fraction: f32) -> f32 {
        let length = self.delay.len();
        self.delay[self.cursor] = sample;
        let recent = (self.cursor + length - whole) % length;
        let older = (recent + length - 1) % length;
        let delayed = self.delay[recent] * (1.0 - fraction) + self.delay[older] * fraction;
        self.cursor = (self.cursor + 1) % length;
        self.pending = if sample != 0.0 {
            whole + 1
        } else {
            self.pending.saturating_sub(1)
        };
        delayed
    }
}

struct CompressionEnvelope {
    detector: f32,
    gain: f32,
}

impl CompressionEnvelope {
    fn new() -> Self {
        Self {
            detector: 0.0,
            gain: 1.0,
        }
    }

    fn update(&mut self, magnitude: f32, curve: &CompressionCurve, attack: f32, release: f32) {
        let attenuation = if magnitude < DETECTOR_FLOOR {
            1.0
        } else {
            (curve.shape(magnitude) / magnitude).clamp(GAIN_FLOOR, 1.0)
        };
        // This continuous detector curve follows small reductions quickly.
        self.detector += (attenuation - self.detector) * attenuation.sqrt();
        self.detector = self.detector.clamp(GAIN_FLOOR, 1.0);
        let relative_target = self.detector / self.gain.max(GAIN_FLOOR);
        if relative_target < 1.0 {
            // Ten decibels of gain change take the configured attack duration.
            let minimum_ratio = if attack > 0.0 {
                10.0_f32.powf(-0.5 / attack)
            } else {
                0.0
            };
            self.gain *= relative_target.max(minimum_ratio);
        } else {
            let maximum_ratio = if release > 0.0 {
                10.0_f32.powf(0.5 / release)
            } else {
                f32::MAX
            };
            self.gain *= relative_target.min(maximum_ratio);
        }
        self.gain = self.gain.clamp(GAIN_FLOOR, 1.0);
    }
}

struct CompressionCurve {
    threshold: f32,
    knee: f32,
    slope: f32,
}

impl CompressionCurve {
    fn shape(&self, input: f32) -> f32 {
        let level = 20.0 * input.max(GAIN_FLOOR).log10();
        let excess = level - self.threshold;
        let output = if excess <= 0.0 {
            level
        } else if self.knee > 0.0 && excess < self.knee {
            level + (self.slope - 1.0) * excess * excess / (2.0 * self.knee)
        } else {
            self.threshold
                + self.knee * (1.0 + self.slope) * 0.5
                + (excess - self.knee) * self.slope
        };
        10.0_f32.powf(output / 20.0)
    }
}

#[derive(AudioNodeCommon)]
pub(crate) struct DynamicsCompressorNode {
    channel_info: ChannelInfo,
    threshold: Param,
    knee: Param,
    ratio: Param,
    attack: Param,
    release: Param,
    channels: [ChannelState; CHANNEL_LIMIT],
    envelope: CompressionEnvelope,
    delay_whole: usize,
    delay_fraction: f32,
    reduction: Arc<AtomicU32>,
}

impl DynamicsCompressorNode {
    pub(crate) fn new(
        options: DynamicsCompressorOptions,
        channel_info: ChannelInfo,
        sample_rate: f32,
    ) -> Self {
        let frames = sample_rate * LOOK_AHEAD_SECONDS;
        let delay_whole = frames.floor() as usize;
        Self {
            channel_info,
            threshold: ranged_param(options.threshold, -24.0, -100.0, 0.0),
            knee: ranged_param(options.knee, 30.0, 0.0, 40.0),
            ratio: ranged_param(options.ratio, 12.0, 1.0, 20.0),
            attack: ranged_param(options.attack, 0.003, 0.0, 1.0),
            release: ranged_param(options.release, 0.25, 0.0, 1.0),
            channels: std::array::from_fn(|_| ChannelState::new(delay_whole + 2)),
            envelope: CompressionEnvelope::new(),
            delay_whole,
            delay_fraction: frames.fract(),
            reduction: options.reduction,
        }
    }
}

fn ranged_param(value: f32, default: f32, minimum: f32, maximum: f32) -> Param {
    let mut param = Param::new_krate(default);
    param.update_range((minimum, maximum));
    param.insert_event(AutomationEvent::SetValue(value));
    param
}

fn finite_sample(sample: f32) -> f32 {
    if sample.is_finite() { sample } else { 0.0 }
}

impl AudioNodeEngine for DynamicsCompressorNode {
    fn node_type(&self) -> AudioNodeType {
        AudioNodeType::DynamicsCompressionNode
    }

    fn process(&mut self, mut inputs: Chunk, info: &BlockInfo) -> Chunk {
        for param in [
            &mut self.threshold,
            &mut self.knee,
            &mut self.ratio,
            &mut self.attack,
            &mut self.release,
        ] {
            param.update(info, Tick(0));
        }
        let curve = CompressionCurve {
            threshold: self.threshold.value().clamp(-100.0, 0.0),
            knee: self.knee.value().clamp(0.0, 40.0),
            slope: self.ratio.value().clamp(1.0, 20.0).recip(),
        };
        let makeup = curve.shape(1.0).max(GAIN_FLOOR).recip().powf(0.6);
        let attack = self.attack.value().clamp(0.0, 1.0) * info.sample_rate;
        let release = self.release.value().clamp(0.0, 1.0) * info.sample_rate;
        let Some(block) = inputs.blocks.first_mut() else {
            return inputs;
        };
        let input_channels = usize::from(block.chan_count()).min(CHANNEL_LIMIT);
        let tail_channels = self
            .channels
            .iter()
            .rposition(|state| state.pending > 0)
            .map_or(1, |index| index + 1);
        let output_channels = input_channels.max(tail_channels);
        block.mix(output_channels as u8, self.channel_info.interpretation);
        // Materialize only the bounded mono/stereo block; delay storage is allocated at construction.
        block.explicit_repeat();
        let mut has_signal = self.channels[..output_channels]
            .iter()
            .any(|state| state.pending > 0);
        for frame in 0..FRAMES_PER_BLOCK_USIZE {
            let mut samples = [0.0; CHANNEL_LIMIT];
            let mut magnitude = 0.0_f32;
            for (channel, input) in samples.iter_mut().enumerate().take(input_channels) {
                *input = finite_sample(block.data_chan_mut(channel as u8)[frame]);
                has_signal |= *input != 0.0;
                magnitude = magnitude.max(input.abs());
            }
            // One detector links the bounded input channels to a common gain.
            self.envelope.update(magnitude, &curve, attack, release);
            for (channel, input) in samples.iter().enumerate().take(output_channels) {
                let delayed =
                    self.channels[channel].delayed(*input, self.delay_whole, self.delay_fraction);
                block.data_chan_mut(channel as u8)[frame] =
                    finite_sample(delayed * self.envelope.gain * makeup);
            }
        }
        let reduction = if has_signal {
            20.0 * (self.envelope.gain * makeup).max(GAIN_FLOOR).log10()
        } else {
            0.0
        };
        self.reduction.store(reduction.to_bits(), Ordering::Relaxed);
        inputs
    }

    fn get_param(&mut self, id: ParamType) -> &mut Param {
        match id {
            ParamType::CompressorThreshold => &mut self.threshold,
            ParamType::CompressorKnee => &mut self.knee,
            ParamType::CompressorRatio => &mut self.ratio,
            ParamType::CompressorAttack => &mut self.attack,
            ParamType::CompressorRelease => &mut self.release,
            _ => panic!("Unrecognized compressor parameter {id:?}"),
        }
    }
}
