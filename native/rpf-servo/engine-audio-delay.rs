// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Licensed under the MIT license. See the repository LICENSE file.

//! Fractional, independently authored Web Audio delay processing.

use malloc_size_of_derive::MallocSizeOf;

use crate::audio_node::{
    AudioNodeEngine, AudioNodeType, BlockInfo, ChannelInfo, ChannelInterpretation,
};
use crate::block::{Block, Chunk, FRAMES_PER_BLOCK_USIZE, Tick};
use crate::param::{AutomationEvent, Param, ParamType};

#[derive(Clone, Copy, Debug, MallocSizeOf)]
pub struct DelayNodeOptions {
    pub max_delay_time: f64,
    pub delay_time: f32,
}

#[derive(AudioNodeCommon)]
pub(crate) struct DelayNode {
    channel_info: ChannelInfo,
    delay_time: Param,
    max_delay_samples: f64,
    capacity: usize,
    cursor: usize,
    channels: Vec<Vec<f32>>,
    layouts: Vec<u8>,
}

impl DelayNode {
    pub fn new(options: DelayNodeOptions, channel_info: ChannelInfo, sample_rate: f32) -> Self {
        let max_delay_samples = options.max_delay_time * f64::from(sample_rate);
        // A cycle requires an entire quantum of history even for a shorter declared maximum.
        let capacity = (max_delay_samples.ceil() as usize).max(FRAMES_PER_BLOCK_USIZE) + 2;
        let mut delay_time = Param::new(0.0);
        delay_time.update_range((0.0, options.max_delay_time as f32));
        delay_time.insert_event(AutomationEvent::SetValue(options.delay_time));
        Self {
            channel_info,
            delay_time,
            max_delay_samples,
            capacity,
            cursor: 0,
            channels: Vec::new(),
            layouts: vec![1; capacity],
        }
    }

    fn delay_samples(&mut self, info: &BlockInfo, cyclic: bool) -> [f64; FRAMES_PER_BLOCK_USIZE] {
        let mut samples = [0.0; FRAMES_PER_BLOCK_USIZE];
        for (frame, value) in samples.iter_mut().enumerate() {
            self.delay_time.update(info, Tick(frame as u64));
            let seconds = f64::from(self.delay_time.value());
            let requested = if seconds.is_nan() { 0.0 } else { seconds };
            *value = (requested * f64::from(info.sample_rate)).clamp(0.0, self.max_delay_samples);
            if cyclic {
                *value = value.max(FRAMES_PER_BLOCK_USIZE as f64);
            }
        }
        samples
    }

    fn grow_channels(&mut self, count: u8) {
        // DOM channel validation bounds this to the implementation's 32-channel maximum.
        while self.channels.len() < usize::from(count) {
            self.channels.push(vec![0.0; self.capacity]);
        }
    }

    fn position(&self, cursor: usize, distance: usize) -> usize {
        (cursor + self.capacity - distance) % self.capacity
    }

    fn write_frame(&mut self, input: &Block, frame: usize) {
        self.layouts[self.cursor] = input.chan_count();
        for (channel, history) in self.channels.iter_mut().enumerate() {
            history[self.cursor] = if channel < usize::from(input.chan_count()) {
                input.data_chan_frame(frame, channel as u8)
            } else {
                0.0
            };
        }
    }

    fn advance(&mut self) {
        self.cursor = (self.cursor + 1) % self.capacity;
    }

    fn sample(&self, position: usize, channel: u8) -> f32 {
        self.channels
            .get(usize::from(channel))
            .map_or(0.0, |data| data[position])
    }

    fn mixed_sample(&self, position: usize, count: u8, channel: u8) -> f32 {
        let source_count = self.layouts[position];
        let source = |index: u8| self.sample(position, index);
        if source_count == count
            || self.channel_info.interpretation == ChannelInterpretation::Discrete
        {
            return if channel < source_count {
                source(channel)
            } else {
                0.0
            };
        }
        let half_root = std::f32::consts::FRAC_1_SQRT_2;
        match (source_count, count) {
            (1, 2 | 4) => {
                if channel < 2 {
                    source(0)
                } else {
                    0.0
                }
            }
            (1, 6) => {
                if channel == 2 {
                    source(0)
                } else {
                    0.0
                }
            }
            (2, 4 | 6) => {
                if channel < 2 {
                    source(channel)
                } else {
                    0.0
                }
            }
            (4, 6) => match channel {
                0 | 1 => source(channel),
                4 | 5 => source(channel - 2),
                _ => 0.0,
            },
            (2, 1) => 0.5 * (source(0) + source(1)),
            (4, 1) => 0.25 * (source(0) + source(1) + source(2) + source(3)),
            (6, 1) => {
                half_root * (source(0) + source(1)) + source(2) + 0.5 * (source(4) + source(5))
            }
            (4, 2) => 0.5 * (source(channel) + source(channel + 2)),
            (6, 2) => source(channel) + half_root * (source(2) + source(channel + 4)),
            (6, 4) => {
                if channel < 2 {
                    source(channel) + half_root * source(2)
                } else {
                    source(channel + 2)
                }
            }
            _ => {
                if channel < source_count {
                    source(channel)
                } else {
                    0.0
                }
            }
        }
    }

    fn read_frame(&self, output: &mut Block, frame: usize, cursor: usize, delay: f64) {
        let whole = delay.floor() as usize;
        let fraction = (delay - whole as f64) as f32;
        let near = self.position(cursor, whole);
        let far = self.position(cursor, whole + 1);
        let count = output.chan_count();
        for channel in 0..count {
            let newer = self.mixed_sample(near, count, channel);
            output.data_chan_mut(channel)[frame] = if fraction == 0.0 {
                newer
            } else {
                let older = self.mixed_sample(far, count, channel);
                newer + (older - newer) * fraction
            };
        }
    }

    fn output_channels(
        &self,
        samples: &[f64; FRAMES_PER_BLOCK_USIZE],
        input_count: Option<u8>,
    ) -> u8 {
        let mut count = 1;
        for (frame, delay) in samples.iter().enumerate() {
            let whole = delay.floor() as usize;
            let cursor = (self.cursor + frame) % self.capacity;
            let near_count = if whole <= frame {
                input_count.unwrap_or(self.layouts[self.position(cursor, whole)])
            } else {
                self.layouts[self.position(cursor, whole)]
            };
            count = count.max(near_count);
            if delay.fract() > 0.0 {
                let far_count = if whole < frame {
                    input_count.unwrap_or(self.layouts[self.position(cursor, whole + 1)])
                } else {
                    self.layouts[self.position(cursor, whole + 1)]
                };
                count = count.max(far_count);
            }
        }
        count
    }

    fn output_chunk(block: Block) -> Chunk {
        let mut result = Chunk::default();
        result.blocks.push(block);
        result
    }
}

impl AudioNodeEngine for DelayNode {
    fn node_type(&self) -> AudioNodeType {
        AudioNodeType::DelayNode
    }

    fn process(&mut self, mut inputs: Chunk, info: &BlockInfo) -> Chunk {
        let input = inputs.blocks.pop().unwrap_or_default();
        self.grow_channels(input.chan_count());
        let samples = self.delay_samples(info, false);
        let count = self.output_channels(&samples, Some(input.chan_count()));
        let mut output = Block::for_channels_explicit(count);
        for (frame, delay) in samples.iter().enumerate() {
            // Writing this frame first makes a zero delay an exact pass-through.
            self.write_frame(&input, frame);
            self.read_frame(&mut output, frame, self.cursor, *delay);
            self.advance();
        }
        Self::output_chunk(output)
    }

    fn delay_cycle_read(&mut self, info: &BlockInfo) -> Chunk {
        let samples = self.delay_samples(info, true);
        let count = if self.channels.is_empty() {
            self.channel_info.computed_number_of_channels().max(1)
        } else {
            self.output_channels(&samples, None)
        };
        let mut output = Block::for_channels_explicit(count);
        for (frame, delay) in samples.iter().enumerate() {
            self.read_frame(
                &mut output,
                frame,
                (self.cursor + frame) % self.capacity,
                *delay,
            );
        }
        Self::output_chunk(output)
    }

    fn delay_cycle_write(&mut self, mut inputs: Chunk, _info: &BlockInfo) {
        let input = inputs.blocks.pop().unwrap_or_default();
        self.grow_channels(input.chan_count());
        for frame in 0..FRAMES_PER_BLOCK_USIZE {
            self.write_frame(&input, frame);
            self.advance();
        }
    }

    fn get_param(&mut self, id: ParamType) -> &mut Param {
        match id {
            ParamType::DelayTime => &mut self.delay_time,
            _ => panic!("Unexpected parameter {id:?} for DelayNode"),
        }
    }
}
