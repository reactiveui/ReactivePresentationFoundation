use crate::{abi::*, audio, decode};
use std::{
    collections::VecDeque,
    sync::{
        atomic::{AtomicBool, AtomicU64, Ordering},
        Arc, Condvar, Mutex,
    },
    thread::{self, ThreadId},
    time::{Duration, Instant},
};
pub const COMMANDS: usize = 16;
pub const EVENTS: usize = 64;
pub fn lock<T>(m: &Mutex<T>) -> std::sync::MutexGuard<'_, T> {
    m.lock().unwrap_or_else(|e| e.into_inner())
}
#[derive(Clone)]
pub struct OpenWork {
    pub path: String,
    pub generation: u64,
    pub epoch: u64,
    pub desired: u32,
    pub scrub: bool,
    pub rate: f64,
    pub volume: f64,
    pub balance: f64,
    pub muted: bool,
}
pub enum Work {
    Open(OpenWork),
    Command(Command, u64),
}
pub struct Pixels {
    pub bytes: Vec<u8>,
    pub width: u32,
    pub height: u32,
    pub pts: i64,
    pub duration: i64,
    pub generation: u64,
    pub sequence: u64,
    pub late_preview: bool,
    pub accounting: Arc<AtomicU64>,
}
impl Drop for Pixels {
    fn drop(&mut self) {
        self.accounting
            .fetch_sub(self.bytes.len() as u64, Ordering::AcqRel);
    }
}
pub struct Shared {
    pub state: State,
    pub current: Option<Arc<Pixels>>,
    pub events: VecDeque<Event>,
}
pub struct Queue {
    pub commands: VecDeque<Work>,
    pub last_serial: u64,
}
pub struct Session {
    pub owner: ThreadId,
    pub budget: Create,
    pub generation: AtomicU64,
    pub epoch: Arc<AtomicU64>,
    pub released: AtomicBool,
    pub shared: Mutex<Shared>,
    pub queue: Mutex<Queue>,
    pub wake: Condvar,
    pub bytes: Arc<AtomicU64>,
}
impl Session {
    pub fn new(budget: Create) -> Arc<Self> {
        Arc::new(Self {
            owner: thread::current().id(),
            budget,
            generation: AtomicU64::new(0),
            epoch: Arc::new(AtomicU64::new(0)),
            released: AtomicBool::new(false),
            shared: Mutex::new(Shared {
                state: initialized(),
                current: None,
                events: VecDeque::with_capacity(EVENTS),
            }),
            queue: Mutex::new(Queue {
                commands: VecDeque::with_capacity(COMMANDS),
                last_serial: 0,
            }),
            wake: Condvar::new(),
            bytes: Arc::new(AtomicU64::new(0)),
        })
    }
    pub fn owner(&self) -> bool {
        self.owner == thread::current().id()
    }
    pub fn valid(&self, generation: u64) -> bool {
        !self.released.load(Ordering::Acquire)
            && self.generation.load(Ordering::Acquire) == generation
    }
    pub fn event(&self, event: Event) {
        // Only the worker waits. Owner polling never waits for queue space.
        loop {
            if !self.valid(event.source_generation) {
                return;
            }
            let mut shared = lock(&self.shared);
            if shared.state.actual_state == CLOSED && event.kind != CLOSED_EVENT {
                return;
            }
            if shared.events.len() < EVENTS {
                shared.events.push_back(event);
                return;
            }
            drop(shared);
            let queue = lock(&self.queue);
            let _ = self.wake.wait_timeout(queue, Duration::from_millis(5));
        }
    }
    pub fn state_update(&self, generation: u64, f: impl FnOnce(&mut State)) {
        let mut shared = lock(&self.shared);
        if self.valid(generation) && shared.state.actual_state != CLOSED {
            f(&mut shared.state);
        }
    }
}
pub fn start(session: Arc<Session>) -> Result<(), String> {
    thread::Builder::new()
        .name("rpf-media-decode".into())
        .spawn(move || {
            let result = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| {
                Worker::new(session.clone()).run()
            }));
            if result.is_err() {
                let generation = session.generation.load(Ordering::Acquire);
                session.state_update(generation, |s| s.actual_state = FAILED);
                session.event(Event::new(
                    generation,
                    0,
                    ERROR,
                    PANIC,
                    0,
                    "Native media worker panicked",
                ));
            }
        })
        .map(|_| ())
        .map_err(|_| "Cannot start media worker".into())
}
struct Worker {
    session: Arc<Session>,
    decoder: Option<decode::Decoder>,
    output: Option<audio::Output>,
    generation: u64,
    desired: u32,
    rate: f64,
    scrub: bool,
    volume: f64,
    balance: f64,
    muted: bool,
    position: i64,
    anchor_position: i64,
    anchor_wall: Instant,
    audio_anchor: Option<i64>,
    pending_pcm: Option<decode::Pcm>,
    frames: VecDeque<Arc<Pixels>>,
    sequence: u64,
    seeking: Option<(i64, u64)>,
    preroll: bool,
    eof: bool,
    ended: bool,
    tail_deadline: Option<Instant>,
    last_video_end: i64,
}
// A detached clock sample lets FFmpeg call back into timing after decoding a
// frame, without borrowing the worker or touching managed/native owner locks.
struct ClockSample {
    fixed: Option<i64>,
    anchor_position: i64,
    anchor_wall: Instant,
    rate: f64,
    audio: Option<(Arc<audio::Ring>, i64)>,
}
impl ClockSample {
    fn position(&self) -> i64 {
        if let Some(position) = self.fixed {
            return position;
        }
        if let Some((ring, anchor)) = &self.audio {
            let samples = ring
                .consumed
                .load(Ordering::Acquire)
                .saturating_sub(ring.latency.load(Ordering::Relaxed));
            return anchor.saturating_add(
                (samples as i128 * decode::TICKS as i128 / ring.rate as i128).min(i64::MAX as i128)
                    as i64,
            );
        }
        self.anchor_position.saturating_add(
            (self.anchor_wall.elapsed().as_secs_f64() * decode::TICKS as f64 * self.rate)
                .min(i64::MAX as f64) as i64,
        )
    }
}
impl Worker {
    fn new(session: Arc<Session>) -> Self {
        Self {
            session,
            decoder: None,
            output: None,
            generation: 0,
            desired: PAUSED,
            rate: 1.0,
            scrub: false,
            volume: 0.5,
            balance: 0.0,
            muted: false,
            position: 0,
            anchor_position: 0,
            anchor_wall: Instant::now(),
            audio_anchor: None,
            pending_pcm: None,
            frames: VecDeque::new(),
            sequence: 0,
            seeking: None,
            preroll: false,
            eof: false,
            ended: false,
            tail_deadline: None,
            last_video_end: 0,
        }
    }
    fn run(mut self) {
        while !self.session.released.load(Ordering::Acquire) {
            let work = lock(&self.session.queue).commands.pop_front();
            if let Some(work) = work {
                match work {
                    Work::Open(open) => {
                        if self.session.valid(open.generation) {
                            self.open(open);
                        }
                    }
                    Work::Command(command, epoch) => {
                        if self.session.valid(command.source_generation)
                            && command.source_generation == self.generation
                            && (!matches!(command.kind, SEEK | STOP | RATE)
                                || epoch == self.session.epoch.load(Ordering::Acquire))
                        {
                            self.command(command, epoch);
                        }
                    }
                }
                continue;
            }
            if self.decoder.is_some() && self.session.valid(self.generation) {
                if let Err(error) = self.step() {
                    if self.session.valid(self.generation) {
                        self.fail(&error);
                    }
                }
            } else if !self.session.valid(self.generation) {
                self.clear();
            }
            let queue = lock(&self.session.queue);
            if queue.commands.is_empty() && !self.session.released.load(Ordering::Acquire) {
                let _ = self
                    .session
                    .wake
                    .wait_timeout(queue, Duration::from_millis(3));
            }
        }
        self.clear();
    }
    fn clear(&mut self) {
        if let Some(output) = self.output.take() {
            let _ = output.pause();
            drop(output);
        }
        self.decoder = None;
        self.frames.clear();
        self.pending_pcm = None;
        self.audio_anchor = None;
        self.seeking = None;
        self.preroll = false;
        self.eof = false;
        self.ended = false;
        self.tail_deadline = None;
        self.last_video_end = 0;
    }
    fn open(&mut self, open: OpenWork) {
        self.clear();
        self.generation = open.generation;
        self.desired = open.desired;
        self.scrub = open.scrub;
        self.rate = open.rate;
        self.volume = open.volume;
        self.balance = open.balance;
        self.muted = open.muted;
        self.position = 0;
        self.anchor_position = 0;
        self.anchor_wall = Instant::now();
        let mut decoder = match decode::Decoder::open(
            &open.path,
            self.session.epoch.clone(),
            open.epoch,
            self.session.budget.decode_threads,
            self.session.budget.video_bytes,
        ) {
            Ok(decoder) => decoder,
            Err(error) => {
                if self.session.valid(open.generation)
                    && (open.epoch == self.session.epoch.load(Ordering::Acquire)
                        || lock(&self.session.queue).commands.is_empty())
                {
                    self.fail(&error);
                }
                return;
            }
        };
        if !self.session.valid(open.generation) {
            return;
        }
        if decoder.metadata.audio {
            let output = match audio::Output::open(self.session.budget.audio_milliseconds) {
                Ok(output) => output,
                Err(error) => {
                    self.fail(&error);
                    return;
                }
            };
            decoder.configure_audio(output.ring.rate, output.ring.channels);
            output.ring.mix(self.volume, self.balance, self.muted);
            self.output = Some(output);
        }
        let meta = &decoder.metadata;
        let flags = (if meta.video { VIDEO } else { 0 })
            | (if meta.audio {
                AUDIO | AUDIO_DEVICE | ESTIMATED_AUDIO_CLOCK
            } else {
                0
            })
            | (if meta.seekable { CAN_SEEK } else { 0 })
            | CAN_PAUSE;
        self.session.state_update(self.generation, |state| {
            state.flags = flags;
            state.duration_kind = u32::from(meta.duration.is_some());
            state.duration = meta.duration.unwrap_or(0);
            state.width = meta.width;
            state.height = meta.height;
            state.display_aspect = meta.aspect;
            state.actual_state = if self.desired == PLAYING {
                PLAYING
            } else {
                self.desired
            };
            state.desired_state = self.desired;
        });
        self.decoder = Some(decoder);
        self.preroll = true;
        // Metadata is committed before the lifecycle event is visible.
        self.session
            .event(Event::new(self.generation, 0, OPENED, OK, 0, ""));
    }
    fn fail(&mut self, error: &str) {
        self.clear();
        {
            let mut shared = lock(&self.session.shared);
            if self.session.valid(self.generation) {
                shared.current = None;
            }
        }
        self.session.state_update(self.generation, |state| {
            state.actual_state = FAILED;
            state.flags &= !(AUDIO_DEVICE);
        });
        self.session.event(Event::new(
            self.generation,
            0,
            ERROR,
            FAILURE,
            self.position,
            error,
        ));
    }
    fn clock_sample(&self) -> ClockSample {
        ClockSample {
            fixed: if self.desired != PLAYING || self.rate == 0.0 || self.preroll || self.ended {
                Some(self.position)
            } else {
                None
            },
            anchor_position: self.anchor_position,
            anchor_wall: self.anchor_wall,
            rate: self.rate,
            audio: if self.rate == 1.0 && self.tail_deadline.is_none() {
                self.output
                    .as_ref()
                    .zip(self.audio_anchor)
                    .map(|(output, anchor)| (output.ring.clone(), anchor))
            } else {
                None
            },
        }
    }
    fn clock(&self) -> i64 {
        self.clock_sample().position()
    }
    fn command(&mut self, command: Command, epoch: u64) {
        self.position = self.clock();
        self.anchor_position = self.position;
        self.anchor_wall = Instant::now();
        let result: Result<(), String> = (|| {
            match command.kind {
                PLAY => {
                    if self.ended {
                        self.seek(0, command.serial, epoch)?;
                    } else if let Some(decoder) = &mut self.decoder {
                        // Owner acceptance can advance the epoch while a preceding seek
                        // finished internally but has not published its new shared state.
                        // Adopt PLAY's accepted epoch without rewinding that completed seek.
                        decoder.resume_io(epoch);
                    }
                    self.desired = PLAYING;
                    if self.rate == 1.0 && !self.preroll {
                        if let Some(output) = &self.output {
                            output.play()?;
                        }
                    }
                }
                PAUSE => {
                    self.desired = PAUSED;
                    if let Some(output) = &self.output {
                        output.pause()?;
                    }
                }
                STOP => {
                    self.desired = STOPPED;
                    self.seek(0, command.serial, epoch)?;
                }
                SEEK => {
                    self.seek(command.position, command.serial, epoch)?;
                }
                RATE => {
                    if let Some(output) = &self.output {
                        output.pause()?;
                    }
                    self.rate = command.value;
                    // Re-anchor and refill audio on returning to unit rate, avoiding stale samples.
                    if self.decoder.is_some() {
                        self.seek(self.position, command.serial, epoch)?;
                    }
                }
                MIX => {
                    self.volume = command.value;
                    self.balance = command.aux;
                    self.muted = command.flag != 0;
                    if let Some(output) = &self.output {
                        output.ring.mix(self.volume, self.balance, self.muted);
                    }
                }
                SCRUB => {
                    self.scrub = command.flag != 0;
                }
                CLOSE => {
                    self.clear();
                    self.desired = CLOSED;
                    self.position = 0;
                    self.session.state_update(self.generation, |s| {
                        let generation = s.source_generation;
                        *s = initialized();
                        s.source_generation = generation;
                    });
                    self.session.event(Event::new(
                        self.generation,
                        command.serial,
                        CLOSED_EVENT,
                        OK,
                        0,
                        "",
                    ));
                }
                _ => return Err("Unsupported media command".into()),
            }
            Ok(())
        })();
        if let Err(error) = result {
            // A newer seek/close can interrupt the older seek after it started. Preserve
            // the decoder for the replacement command instead of poisoning the source.
            if self.session.valid(self.generation)
                && (epoch == self.session.epoch.load(Ordering::Acquire)
                    || lock(&self.session.queue).commands.is_empty())
            {
                self.fail(&error);
            }
            return;
        }
        self.session.state_update(self.generation, |state| {
            state.accepted_serial = command.serial;
            state.desired_state = self.desired;
            state.position = self.position;
            if state.actual_state != FAILED {
                state.actual_state = if self.decoder.is_some() {
                    self.desired
                } else {
                    CLOSED
                };
            }
        });
    }
    fn seek(&mut self, target: i64, serial: u64, epoch: u64) -> Result<(), String> {
        let decoder = self.decoder.as_mut().ok_or("Media is not open")?;
        if let Some(output) = &self.output {
            output.pause()?;
            output.ring.clear();
        }
        decoder.seek(target, epoch)?;
        self.frames.clear();
        self.pending_pcm = None;
        self.audio_anchor = None;
        self.eof = false;
        self.ended = false;
        self.tail_deadline = None;
        self.last_video_end = target;
        self.position = target;
        self.anchor_position = target;
        self.anchor_wall = Instant::now();
        self.seeking = Some((target, serial));
        self.preroll = true;
        Ok(())
    }
    fn present(&mut self, frame: Arc<Pixels>) {
        self.position = self.clock();
        let mut shared = lock(&self.session.shared);
        if self.session.valid(frame.generation) && shared.state.actual_state != CLOSED {
            // Position and current pixels are one publication. GetState after acquiring
            // this frame cannot return an older playback position than its due time.
            shared.state.position = self.position;
            shared.state.width = frame.width;
            shared.state.height = frame.height;
            shared.current = Some(frame);
        }
    }
    fn finish_preroll(&mut self) {
        self.preroll = false;
        self.anchor_position = self.position;
        self.anchor_wall = Instant::now();
        if let Some((_, serial)) = self.seeking.take() {
            self.session.event(Event::new(
                self.generation,
                serial,
                SEEKED,
                OK,
                self.position,
                "",
            ));
        }
    }
    fn step(&mut self) -> Result<(), String> {
        if self
            .output
            .as_ref()
            .is_some_and(|output| output.ring.error.load(Ordering::Acquire))
        {
            return Err("Desktop audio device failed".into());
        }
        self.position = self.clock();
        if let Some(frame) = self.frames.front() {
            if self.desired == PLAYING && frame.pts <= self.position {
                let mut due = self.frames.pop_front().unwrap();
                while self.frames.front().is_some_and(|f| f.pts <= self.position) {
                    due = self.frames.pop_front().unwrap();
                    self.session
                        .state_update(self.generation, |s| s.dropped_frames += 1);
                }
                self.present(due);
            }
        }
        let pending = self.pending_pcm.take();
        if let Some(pcm) = pending {
            if self.rate != 1.0 { /* documented muted audio at non-unit speed */
            } else if let Some(output) = &self.output {
                if pcm.samples.len() > output.ring.available() {
                    self.pending_pcm = Some(pcm);
                } else {
                    if self.audio_anchor.is_none() {
                        self.audio_anchor = Some(pcm.pts);
                    }
                    output.ring.push(&pcm.samples);
                    if self.preroll
                        && (!self.decoder.as_ref().unwrap().metadata.video
                            || !self.frames.is_empty()
                            || lock(&self.session.shared).current.is_some())
                    {
                        self.finish_preroll();
                    }
                }
            }
        }
        if self.desired == PLAYING && self.rate == 1.0 && !self.preroll {
            if let Some(output) = &self.output {
                if !output.ring.active.load(Ordering::Acquire) {
                    output.play()?;
                }
            }
        }
        let video_room = self.frames.len() < self.session.budget.video_frames as usize;
        let video_size = self
            .decoder
            .as_ref()
            .map(|d| d.metadata.width as u64 * d.metadata.height as u64 * 4)
            .unwrap_or(0);
        let byte_room = self
            .session
            .bytes
            .load(Ordering::Acquire)
            .saturating_add(video_size)
            <= self.session.budget.video_bytes;
        let should_decode = (self.desired == PLAYING && self.rate > 0.0) || self.preroll;
        if should_decode && !self.eof && self.pending_pcm.is_none() && video_room && byte_room {
            // A bounded batch avoids one-packet-per-timer throughput and checks commands often.
            for _ in 0..32 {
                if !lock(&self.session.queue).commands.is_empty() {
                    break;
                }
                let clock = self.clock_sample();
                let discard_late = self.desired == PLAYING && !self.preroll && !self.ended;
                let item = self.decoder.as_mut().unwrap().next(|| {
                    if discard_late {
                        Some(clock.position().saturating_sub(decode::TICKS / 10))
                    } else {
                        None
                    }
                })?;
                match item {
                    decode::Item::NeedInput => continue,
                    decode::Item::Interrupted => {
                        if lock(&self.session.queue).commands.is_empty() {
                            return Err("Media IO cancelled".into());
                        }
                        break;
                    }
                    decode::Item::End => {
                        self.eof = true;
                        break;
                    }
                    decode::Item::DroppedVideo {
                        pts,
                        duration,
                        replaced,
                    } => {
                        self.last_video_end = self.last_video_end.max(pts.saturating_add(duration));
                        if replaced {
                            self.session
                                .state_update(self.generation, |s| s.dropped_frames += 1);
                        }
                        continue;
                    }
                    decode::Item::Video(video) => {
                        if video.discarded_late {
                            self.session
                                .state_update(self.generation, |s| s.dropped_frames += 1);
                        }
                        if let Some((target, _)) = self.seeking {
                            if video.pts.saturating_add(video.duration) <= target {
                                continue;
                            }
                        }
                        self.last_video_end = self
                            .last_video_end
                            .max(video.pts.saturating_add(video.duration));
                        let count = video.pixels.len() as u64;
                        if self
                            .session
                            .bytes
                            .load(Ordering::Acquire)
                            .saturating_add(count)
                            > self.session.budget.video_bytes
                        {
                            return Err("Retained frame byte limit reached".into());
                        }
                        self.sequence = self
                            .sequence
                            .checked_add(1)
                            .ok_or("Frame sequence exhausted")?;
                        self.session.bytes.fetch_add(count, Ordering::AcqRel);
                        let frame = Arc::new(Pixels {
                            bytes: video.pixels,
                            width: video.width,
                            height: video.height,
                            pts: video.pts,
                            duration: video.duration,
                            generation: self.generation,
                            sequence: self.sequence,
                            late_preview: video.late_preview,
                            accounting: self.session.bytes.clone(),
                        });
                        if self.preroll && (self.desired != PLAYING || frame.pts <= self.position) {
                            if self.seeking.is_none() || self.scrub || self.desired == PLAYING {
                                self.present(frame);
                            } else {
                                self.frames.push_back(frame);
                            }
                            if !self.decoder.as_ref().unwrap().metadata.audio
                                || self.rate != 1.0
                                || self.audio_anchor.is_some()
                            {
                                self.finish_preroll();
                            }
                        } else {
                            self.frames.push_back(frame);
                            if self.preroll
                                && (!self.decoder.as_ref().unwrap().metadata.audio
                                    || self.rate != 1.0)
                            {
                                self.finish_preroll();
                            }
                        }
                        break;
                    }
                    decode::Item::Audio(mut pcm) => {
                        let target = self.seeking.map(|s| s.0).unwrap_or(0);
                        {
                            if pcm.pts < target {
                                let trim_frames =
                                    (((target as i128 - pcm.pts as i128) * pcm.rate as i128
                                        + decode::TICKS as i128
                                        - 1)
                                        / decode::TICKS as i128)
                                        .max(0) as usize;
                                let trim = trim_frames
                                    .saturating_mul(pcm.channels as usize)
                                    .min(pcm.samples.len());
                                let removed_frames = trim / pcm.channels as usize;
                                pcm.samples.drain(..trim);
                                pcm.pts = pcm.pts.saturating_add(
                                    removed_frames as i64 * decode::TICKS / pcm.rate as i64,
                                );
                            }
                        }
                        if pcm.samples.is_empty() {
                            continue;
                        }
                        if let Some(output) = &self.output {
                            if pcm.samples.len()
                                > output.ring.available()
                                    + output.ring.queued() as usize * output.ring.channels as usize
                            {
                                return Err("Decoded PCM frame exceeds ring capacity".into());
                            }
                        }
                        self.pending_pcm = Some(pcm);
                        break;
                    }
                }
            }
        }
        if self.eof && self.preroll {
            self.finish_preroll();
        }
        let audio_empty = self
            .output
            .as_ref()
            .map(|o| o.ring.queued() == 0)
            .unwrap_or(true)
            || self.rate != 1.0;
        if self.eof
            && self.pending_pcm.is_none()
            && audio_empty
            && self.desired == PLAYING
            && !self.ended
            && self.tail_deadline.is_none()
        {
            let delay = self
                .output
                .as_ref()
                .filter(|_| self.rate == 1.0)
                .map(|o| {
                    (o.ring.latency.load(Ordering::Relaxed)
                        + o.ring.callback_frames.load(Ordering::Relaxed)) as f64
                        / o.ring.rate as f64
                })
                .unwrap_or(0.0);
            self.anchor_position = self.position;
            self.anchor_wall = Instant::now();
            self.tail_deadline = Some(self.anchor_wall + Duration::from_secs_f64(delay.min(5.0)));
        }
        if self.eof
            && self.frames.is_empty()
            && self.pending_pcm.is_none()
            && audio_empty
            && self.desired == PLAYING
            && !self.ended
            && self.position >= self.last_video_end
            && self.tail_deadline.is_some_and(|t| Instant::now() >= t)
        {
            if let Some(output) = &self.output {
                output.pause()?;
            }
            self.ended = true;
            self.session
                .state_update(self.generation, |s| s.actual_state = ENDED);
            self.session
                .event(Event::new(self.generation, 0, END, OK, self.position, ""));
        }
        let output = self.output.as_ref();
        self.session.state_update(self.generation, |state| {
            state.position = self.position;
            state.retained_video_bytes = self.session.bytes.load(Ordering::Acquire);
            state.queued_audio_frames = output.map(|o| o.ring.queued()).unwrap_or(0);
            state.audio_underruns = output
                .map(|o| o.ring.underruns.load(Ordering::Relaxed))
                .unwrap_or(0);
        });
        Ok(())
    }
}

#[cfg(test)]
mod replay_epoch_tests {
    use super::*;

    #[test]
    fn play_adopts_epoch_after_seek_completed_before_shared_state_publication() {
        let path = std::env::var("RPF_MEDIA_VIDEO_FIXTURE").expect(
            "Set RPF_MEDIA_VIDEO_FIXTURE to independently generated finite video-only media",
        );
        let session = Session::new(Create {
            byte_size: u32::try_from(std::mem::size_of::<Create>()).unwrap(),
            abi_version: ABI,
            video_bytes: 100_000_000,
            video_frames: 3,
            audio_milliseconds: 250,
            decode_threads: 2,
            reserved: 0,
        });
        session.generation.store(1, Ordering::Release);
        session.epoch.store(1, Ordering::Release);
        let decoder = decode::Decoder::open(
            &path,
            session.epoch.clone(),
            1,
            session.budget.decode_threads,
            session.budget.video_bytes,
        )
        .expect("The real native fixture must open");
        assert!(decoder.metadata.video && !decoder.metadata.audio);
        let mut worker = Worker::new(session.clone());
        worker.generation = 1;
        worker.decoder = Some(decoder);
        worker.desired = PLAYING;
        worker.ended = true;
        {
            let mut shared = lock(&session.shared);
            shared.state.source_generation = 1;
            shared.state.actual_state = ENDED;
        }

        // Stop precisely between a real seek finishing and the prior SEEK command's
        // shared-state publication. The caller still observes ENDED and advances PLAY's epoch.
        worker
            .seek(0, 1, 1)
            .expect("The real decoder seek must finish");
        assert!(!worker.ended);
        assert_eq!(lock(&session.shared).state.actual_state, ENDED);
        session.epoch.store(2, Ordering::Release);
        worker.command(
            Command {
                byte_size: u32::try_from(std::mem::size_of::<Command>()).unwrap(),
                abi_version: ABI,
                source_generation: 1,
                serial: 2,
                kind: PLAY,
                reserved: 0,
                position: 0,
                value: 0.0,
                aux: 0.0,
                flag: 0,
                padding: 0,
            },
            2,
        );
        let state = lock(&session.shared).state;
        assert_eq!(state.accepted_serial, 2);
        assert_eq!(state.actual_state, PLAYING);

        // Genuine decoding must resume; acknowledging PLAY without correcting FFmpeg's
        // interrupt identity would immediately return Interrupted on the old implementation.
        let mut decoded = false;
        for _ in 0..128 {
            match worker.decoder.as_mut().unwrap().next(|| None).unwrap() {
                decode::Item::Video(video) => {
                    assert!(video.width > 0 && video.height > 0 && !video.pixels.is_empty());
                    decoded = true;
                    break;
                }
                decode::Item::Interrupted => {
                    panic!("PLAY left the decoder on a superseded IO epoch")
                }
                decode::Item::End => panic!("The replay fixture ended before a real frame decoded"),
                decode::Item::Audio(_) => panic!("The regression fixture must be video-only"),
                decode::Item::NeedInput | decode::Item::DroppedVideo { .. } => {}
            }
        }
        assert!(
            decoded,
            "The bounded native replay must decode an actual video frame"
        );
    }
}
