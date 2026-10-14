//! Preallocated SPSC device ring. The callback touches atomics and samples only.
use cpal::traits::{DeviceTrait, HostTrait, StreamTrait};
use std::sync::{
    atomic::{AtomicBool, AtomicU32, AtomicU64, Ordering},
    Arc,
};
pub struct Ring {
    samples: Box<[AtomicU32]>,
    capacity: u64,
    pub channels: u32,
    pub rate: u32,
    read: AtomicU64,
    write: AtomicU64,
    pub consumed: AtomicU64,
    pub underruns: AtomicU64,
    pub latency: AtomicU64,
    pub callback_frames: AtomicU64,
    pub active: AtomicBool,
    pub error: AtomicBool,
    volume: AtomicU32,
    balance: AtomicU32,
    muted: AtomicBool,
    in_callback: AtomicU32,
}
impl Ring {
    pub fn new(rate: u32, channels: u32, milliseconds: u32) -> Arc<Self> {
        let frames = ((rate as u64 * milliseconds as u64) / 1000).max(1024);
        let capacity = frames * channels as u64;
        Arc::new(Self {
            samples: (0..capacity)
                .map(|_| AtomicU32::new(0))
                .collect::<Vec<_>>()
                .into_boxed_slice(),
            capacity,
            channels,
            rate,
            read: AtomicU64::new(0),
            write: AtomicU64::new(0),
            consumed: AtomicU64::new(0),
            underruns: AtomicU64::new(0),
            latency: AtomicU64::new(0),
            callback_frames: AtomicU64::new(0),
            active: AtomicBool::new(false),
            error: AtomicBool::new(false),
            volume: AtomicU32::new(0.5f32.to_bits()),
            balance: AtomicU32::new(0f32.to_bits()),
            muted: AtomicBool::new(false),
            in_callback: AtomicU32::new(0),
        })
    }
    pub fn queued(&self) -> u64 {
        self.write
            .load(Ordering::Acquire)
            .saturating_sub(self.read.load(Ordering::Acquire))
            / self.channels as u64
    }
    pub fn available(&self) -> usize {
        self.capacity.saturating_sub(
            self.write
                .load(Ordering::Acquire)
                .saturating_sub(self.read.load(Ordering::Acquire)),
        ) as usize
    }
    pub fn push(&self, samples: &[f32]) -> bool {
        if samples.len() > self.available() {
            return false;
        }
        let start = self.write.load(Ordering::Relaxed);
        for (n, sample) in samples.iter().enumerate() {
            self.samples[((start + n as u64) % self.capacity) as usize]
                .store(sample.to_bits(), Ordering::Relaxed);
        }
        self.write
            .store(start + samples.len() as u64, Ordering::Release);
        true
    }
    // Called while the device is paused. The worker is the sole producer.
    pub fn clear(&self) {
        self.read
            .store(self.write.load(Ordering::Acquire), Ordering::Release);
        self.consumed.store(0, Ordering::Release);
    }
    pub fn mix(&self, volume: f64, balance: f64, muted: bool) {
        self.volume
            .store((volume as f32).to_bits(), Ordering::Relaxed);
        self.balance
            .store((balance as f32).to_bits(), Ordering::Relaxed);
        self.muted.store(muted, Ordering::Relaxed);
    }
    fn render<T: Copy>(
        &self,
        out: &mut [T],
        info: &cpal::OutputCallbackInfo,
        convert: impl Fn(f32) -> T,
    ) {
        struct Exit<'a>(&'a AtomicU32);
        impl Drop for Exit<'_> {
            fn drop(&mut self) {
                self.0.fetch_sub(1, Ordering::Release);
            }
        }
        self.in_callback.fetch_add(1, Ordering::SeqCst);
        let _exit = Exit(&self.in_callback);
        let timestamp = info.timestamp();
        self.callback_frames
            .store(out.len() as u64 / self.channels as u64, Ordering::Relaxed);
        if let Some(delay) = timestamp.playback.duration_since(&timestamp.callback) {
            self.latency.store(
                (delay.as_secs_f64() * self.rate as f64) as u64,
                Ordering::Relaxed,
            );
        }
        self.render_samples(out, convert);
    }
    fn render_samples<T: Copy>(&self, out: &mut [T], convert: impl Fn(f32) -> T) {
        let zero = convert(0.0);
        if !self.active.load(Ordering::SeqCst) {
            out.fill(zero);
            return;
        }
        let start = self.read.load(Ordering::Relaxed);
        let end = self.write.load(Ordering::Acquire);
        let available = (end.saturating_sub(start) as usize).min(out.len());
        let available = available - available % self.channels as usize;
        let volume = if self.muted.load(Ordering::Relaxed) {
            0.0
        } else {
            f32::from_bits(self.volume.load(Ordering::Relaxed))
        };
        let balance = f32::from_bits(self.balance.load(Ordering::Relaxed));
        for (n, dest) in out.iter_mut().enumerate() {
            let sample = if n < available {
                f32::from_bits(
                    self.samples[((start + n as u64) % self.capacity) as usize]
                        .load(Ordering::Relaxed),
                )
            } else {
                0.0
            };
            let side = match n % self.channels as usize {
                0 => 1.0 - balance.max(0.0),
                1 => 1.0 + balance.min(0.0),
                _ => 1.0,
            };
            *dest = convert((sample * volume * side).clamp(-1.0, 1.0));
        }
        self.read.store(start + available as u64, Ordering::Release);
        self.consumed
            .fetch_add(available as u64 / self.channels as u64, Ordering::Relaxed);
        if available < out.len() {
            self.underruns.fetch_add(1, Ordering::Relaxed);
        }
    }
}
pub struct Output {
    pub ring: Arc<Ring>,
    stream: cpal::Stream,
}
impl Output {
    pub fn open(milliseconds: u32) -> Result<Self, String> {
        let device = cpal::default_host()
            .default_output_device()
            .ok_or("No desktop audio output device")?;
        let supported = device
            .default_output_config()
            .map_err(|_| "Cannot query desktop audio format")?;
        let config: cpal::StreamConfig = supported.clone().into();
        if config.channels == 0
            || config.channels > 8
            || config.sample_rate.0 == 0
            || config.sample_rate.0 > 192000
        {
            return Err("Unsupported desktop audio format".into());
        }
        let ring = Ring::new(config.sample_rate.0, config.channels as u32, milliseconds);
        let callback = ring.clone();
        let errors = ring.clone();
        let stream = match supported.sample_format() {
            cpal::SampleFormat::F32 => device.build_output_stream(
                &config,
                move |data: &mut [f32], info| callback.render(data, info, |s| s),
                move |_| {
                    errors.error.store(true, Ordering::Release);
                },
                None,
            ),
            cpal::SampleFormat::I16 => device.build_output_stream(
                &config,
                move |data: &mut [i16], info| callback.render(data, info, |s| (s * 32767.0) as i16),
                move |_| {
                    errors.error.store(true, Ordering::Release);
                },
                None,
            ),
            cpal::SampleFormat::U16 => device.build_output_stream(
                &config,
                move |data: &mut [u16], info| {
                    callback.render(data, info, |s| ((s + 1.0) * 32767.5) as u16)
                },
                move |_| {
                    errors.error.store(true, Ordering::Release);
                },
                None,
            ),
            _ => return Err("Unsupported desktop audio sample representation".into()),
        }
        .map_err(|_| "Cannot open desktop audio output stream")?;
        Ok(Self { ring, stream })
    }
    pub fn play(&self) -> Result<(), String> {
        self.ring.active.store(true, Ordering::Release);
        if self.stream.play().is_err() {
            self.ring.active.store(false, Ordering::Release);
            return Err("Cannot start desktop audio output".into());
        }
        Ok(())
    }
    pub fn pause(&self) -> Result<(), String> {
        self.ring.active.store(false, Ordering::SeqCst);
        self.stream
            .pause()
            .map_err(|_| "Cannot pause desktop audio output")?;
        let deadline = std::time::Instant::now() + std::time::Duration::from_millis(200);
        while self.ring.in_callback.load(Ordering::SeqCst) != 0 {
            if std::time::Instant::now() >= deadline {
                return Err("Desktop audio callback did not quiesce".into());
            }
            std::thread::yield_now();
        }
        Ok(())
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    #[test]
    fn bounded_ring_wrap_mix_and_pause() {
        let ring = Ring::new(48000, 2, 50);
        let count = ring.available();
        let input = vec![0.25; count];
        assert!(ring.push(&input));
        assert!(!ring.push(&[1.0, 1.0]));
        let mut output = vec![0.0; count / 2];
        ring.active.store(true, Ordering::SeqCst);
        ring.mix(1.0, 1.0, false);
        ring.render_samples(&mut output, |s| s);
        assert!(output.chunks_exact(2).all(|f| f[0] == 0.0 && f[1] == 0.25));
        assert!(ring.push(&input[..count / 2]));
        assert_eq!(ring.available(), 0);
        ring.active.store(false, Ordering::SeqCst);
        let consumed = ring.consumed.load(Ordering::Acquire);
        ring.render_samples(&mut output, |s| s);
        assert!(output.iter().all(|s| *s == 0.0));
        assert_eq!(ring.consumed.load(Ordering::Acquire), consumed);
        ring.clear();
        assert_eq!(ring.queued(), 0);
        assert_eq!(ring.available(), count);
    }
}
