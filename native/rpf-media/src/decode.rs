//! FFmpeg ownership and decode. Authored from the public avformat/avcodec API.
use ffmpeg_sys_next as av;
use std::io::Write;
use std::{
    ffi::CString,
    ptr,
    sync::{
        atomic::{AtomicU64, Ordering},
        Arc,
    },
    time::{Duration, Instant},
};
pub const TICKS: i64 = 10_000_000;
// libswscale's stable C ABI flag, exposed as a macro before FFmpeg 9 and an enum since 9.
const SWS_BILINEAR_FLAG: i32 = 1 << 1;
pub fn rational_ticks(value: i64, time_base: av::AVRational) -> Option<i64> {
    if time_base.den <= 0 {
        return None;
    }
    i64::try_from(
        (value as i128)
            .checked_mul(time_base.num as i128)?
            .checked_mul(TICKS as i128)?
            / time_base.den as i128,
    )
    .ok()
}
pub struct Interrupt {
    pub epoch: Arc<AtomicU64>,
    pub expected: u64,
    origin: Instant,
    deadline: AtomicU64,
}
impl Interrupt {
    fn new(epoch: Arc<AtomicU64>, expected: u64) -> Box<Self> {
        Box::new(Self {
            epoch,
            expected,
            origin: Instant::now(),
            deadline: AtomicU64::new(30_000),
        })
    }
    fn deadline(&self, millis: u64) {
        self.deadline.store(
            self.origin.elapsed().as_millis() as u64 + millis,
            Ordering::Release,
        );
    }
    fn interrupted(&self) -> bool {
        self.epoch.load(Ordering::Acquire) != self.expected
    }
}
unsafe extern "C" fn interrupt(opaque: *mut std::ffi::c_void) -> i32 {
    let state = &*(opaque as *const Interrupt);
    i32::from(
        state.interrupted()
            || state.origin.elapsed().as_millis() as u64 >= state.deadline.load(Ordering::Acquire),
    )
}
pub enum Item {
    Video(Video),
    Audio(Pcm),
    DroppedVideo {
        pts: i64,
        duration: i64,
        replaced: bool,
    },
    NeedInput,
    End,
    Interrupted,
}
pub struct Video {
    pub pixels: Vec<u8>,
    pub width: u32,
    pub height: u32,
    pub pts: i64,
    pub duration: i64,
    pub discarded_late: bool,
    pub late_preview: bool,
}
#[derive(Default)]
struct Profile {
    send_packet_ns: u128,
    receive_video_ns: u128,
    receive_audio_ns: u128,
    read_frame_ns: u128,
    rgba_allocation_conversion_ns: u128,
    rgba_bytes: u64,
    converted_frames: u64,
    late_candidates: u64,
    late_previews: u64,
}
pub struct Pcm {
    pub samples: Vec<f32>,
    pub pts: i64,
    pub rate: u32,
    pub channels: u32,
}
pub struct Metadata {
    pub width: u32,
    pub height: u32,
    pub aspect: f64,
    pub duration: Option<i64>,
    pub audio: bool,
    pub video: bool,
    pub seekable: bool,
}
pub struct Decoder {
    format: *mut av::AVFormatContext,
    video: *mut av::AVCodecContext,
    audio: *mut av::AVCodecContext,
    packet: *mut av::AVPacket,
    frame: *mut av::AVFrame,
    late_frame: *mut av::AVFrame,
    late_timing: Option<(i64, i64)>,
    scaler: *mut av::SwsContext,
    resampler: *mut av::SwrContext,
    video_index: i32,
    audio_index: i32,
    video_tb: av::AVRational,
    audio_tb: av::AVRational,
    interrupt: Box<Interrupt>,
    pub metadata: Metadata,
    start_ticks: i64,
    packet_pending: bool,
    eof: bool,
    video_flush: bool,
    audio_flush: bool,
    video_drained: bool,
    audio_drained: bool,
    resampler_drained: bool,
    output_rate: u32,
    output_channels: u32,
    input_rate: i32,
    input_format: i32,
    input_layout: av::AVChannelLayout,
    fallback_video: i64,
    fallback_audio: i64,
    max_video_bytes: u64,
    max_pcm_samples: usize,
    profile: Profile,
    profile_enabled: bool,
    late_preview_deadline: Instant,
    #[cfg(feature = "test-instrumentation")]
    test_delay: Duration,
}
impl Decoder {
    pub fn open(
        path: &str,
        epoch: Arc<AtomicU64>,
        expected: u64,
        threads: u32,
        video_bytes: u64,
    ) -> Result<Self, String> {
        unsafe {
            // Blocking FIFOs/devices are outside the local regular-file source capability.
            if !std::fs::metadata(path)
                .map_err(|_| "Cannot inspect local media source")?
                .is_file()
            {
                return Err("Provider v1 accepts local regular files only".into());
            }
            let source = CString::new(path).map_err(|_| "Media path contains NUL")?;
            let mut decoder = Self {
                format: av::avformat_alloc_context(),
                video: ptr::null_mut(),
                audio: ptr::null_mut(),
                packet: ptr::null_mut(),
                frame: ptr::null_mut(),
                late_frame: ptr::null_mut(),
                late_timing: None,
                scaler: ptr::null_mut(),
                resampler: ptr::null_mut(),
                video_index: -1,
                audio_index: -1,
                video_tb: av::AVRational { num: 0, den: 1 },
                audio_tb: av::AVRational { num: 0, den: 1 },
                interrupt: Interrupt::new(epoch, expected),
                metadata: Metadata {
                    width: 0,
                    height: 0,
                    aspect: 0.0,
                    duration: None,
                    audio: false,
                    video: false,
                    seekable: false,
                },
                start_ticks: 0,
                packet_pending: false,
                eof: false,
                video_flush: false,
                audio_flush: false,
                video_drained: false,
                audio_drained: false,
                resampler_drained: false,
                output_rate: 48000,
                output_channels: 2,
                input_rate: 0,
                input_format: -1,
                input_layout: std::mem::zeroed(),
                fallback_video: 0,
                fallback_audio: 0,
                max_video_bytes: video_bytes,
                max_pcm_samples: 192000 * 8 * 2,
                profile: Profile::default(),
                profile_enabled: std::env::var_os("RPF_MEDIA_PROFILE").is_some(),
                late_preview_deadline: Instant::now() + Duration::from_millis(100),
                #[cfg(feature = "test-instrumentation")]
                test_delay: Duration::from_millis(
                    std::env::var("RPF_MEDIA_TEST_VIDEO_DELAY_MS")
                        .ok()
                        .and_then(|s| s.parse::<u64>().ok())
                        .unwrap_or(0)
                        .min(200),
                ),
            };
            if decoder.format.is_null() {
                return Err("Cannot allocate media demuxer".into());
            }
            // The cancellation callback is installed on the allocated context BEFORE open/probe.
            (*decoder.format).interrupt_callback = av::AVIOInterruptCB {
                callback: Some(interrupt),
                opaque: (&mut *decoder.interrupt as *mut Interrupt).cast(),
            };
            let mut options = ptr::null_mut();
            av::av_dict_set(
                &mut options,
                c"protocol_whitelist".as_ptr(),
                c"file".as_ptr(),
                0,
            );
            let opened = av::avformat_open_input(
                &mut decoder.format,
                source.as_ptr(),
                ptr::null_mut(),
                &mut options,
            );
            av::av_dict_free(&mut options);
            if opened < 0 {
                return Err(if decoder.interrupt.interrupted() {
                    "Media open cancelled"
                } else {
                    "Cannot open local media"
                }
                .into());
            }
            if av::avformat_find_stream_info(decoder.format, ptr::null_mut()) < 0 {
                return Err("Cannot probe local media".into());
            }
            decoder.start_ticks = if (*decoder.format).start_time == av::AV_NOPTS_VALUE {
                0
            } else {
                (*decoder.format).start_time.saturating_mul(10)
            };
            decoder.metadata.duration = if (*decoder.format).duration >= 0 {
                (*decoder.format).duration.checked_mul(10)
            } else {
                None
            };
            decoder.metadata.seekable = !(*decoder.format).pb.is_null()
                && ((*(*decoder.format).pb).seekable & av::AVIO_SEEKABLE_NORMAL) != 0;
            decoder.video_index = av::av_find_best_stream(
                decoder.format,
                av::AVMediaType::AVMEDIA_TYPE_VIDEO,
                -1,
                -1,
                ptr::null_mut(),
                0,
            );
            decoder.audio_index = av::av_find_best_stream(
                decoder.format,
                av::AVMediaType::AVMEDIA_TYPE_AUDIO,
                -1,
                -1,
                ptr::null_mut(),
                0,
            );
            if decoder.video_index >= 0 {
                let stream = *(*decoder.format).streams.add(decoder.video_index as usize);
                decoder.video = Self::codec(stream, threads)?;
                decoder.video_tb = (*stream).time_base;
                let width = (*decoder.video).width;
                let height = (*decoder.video).height;
                decoder.validate_video(width, height)?;
                let parameters = (*stream).codecpar;
                let rotation = av::av_packet_side_data_get(
                    (*parameters).coded_side_data,
                    (*parameters).nb_coded_side_data,
                    av::AVPacketSideDataType::AV_PKT_DATA_DISPLAYMATRIX,
                );
                if !rotation.is_null()
                    && (*rotation).size >= 36
                    && !(*rotation).data.is_null()
                    && av::av_display_rotation_get((*rotation).data.cast()).abs() > 0.01
                {
                    return Err("Rotated media requires an orientation converter unavailable in provider v1".into());
                }
                let sar = av::av_guess_sample_aspect_ratio(decoder.format, stream, ptr::null_mut());
                decoder.metadata.width = width as u32;
                decoder.metadata.height = height as u32;
                decoder.metadata.aspect = width as f64 / height as f64
                    * if sar.num > 0 && sar.den > 0 {
                        sar.num as f64 / sar.den as f64
                    } else {
                        1.0
                    };
                decoder.metadata.video = true;
            } else {
                decoder.video_drained = true;
                decoder.video_flush = true;
            }
            if decoder.audio_index >= 0 {
                let stream = *(*decoder.format).streams.add(decoder.audio_index as usize);
                decoder.audio = Self::codec(stream, threads)?;
                decoder.audio_tb = (*stream).time_base;
                decoder.metadata.audio = true;
            } else {
                decoder.audio_drained = true;
                decoder.audio_flush = true;
                decoder.resampler_drained = true;
            }
            if !decoder.metadata.video && !decoder.metadata.audio {
                return Err("No supported audio/video stream".into());
            }
            decoder.packet = av::av_packet_alloc();
            decoder.frame = av::av_frame_alloc();
            decoder.late_frame = av::av_frame_alloc();
            if decoder.packet.is_null() || decoder.frame.is_null() || decoder.late_frame.is_null() {
                return Err("Cannot allocate media decode buffers".into());
            }
            Ok(decoder)
        }
    }
    unsafe fn codec(
        stream: *mut av::AVStream,
        threads: u32,
    ) -> Result<*mut av::AVCodecContext, String> {
        let codec = av::avcodec_find_decoder((*(*stream).codecpar).codec_id);
        if codec.is_null() {
            return Err("Unsupported media codec".into());
        }
        let mut context = av::avcodec_alloc_context3(codec);
        if context.is_null() {
            return Err("Cannot allocate codec context".into());
        }
        (*context).thread_count = threads as i32;
        (*context).max_pixels = 8192 * 8192;
        if av::avcodec_parameters_to_context(context, (*stream).codecpar) < 0
            || av::avcodec_open2(context, codec, ptr::null_mut()) < 0
        {
            av::avcodec_free_context(&mut context);
            return Err("Cannot initialize media decoder".into());
        }
        Ok(context)
    }
    fn validate_video(&self, width: i32, height: i32) -> Result<(), String> {
        if width <= 0
            || height <= 0
            || width > 8192
            || height > 8192
            || (width as u64 * height as u64 * 4) > self.max_video_bytes
        {
            return Err("Decoded video exceeds configured dimensions/byte budget".into());
        }
        // The published current frame remains alive until its decoded replacement
        // exists, even when no client holds a lease. Require that intrinsic overlap
        // up front instead of accepting a source that can never make progress.
        let replacement_bytes = width as u64 * height as u64 * 4 * 2;
        if replacement_bytes > self.max_video_bytes {
            return Err("Video byte budget must retain at least two converted frames".into());
        }
        Ok(())
    }
    pub fn configure_audio(&mut self, rate: u32, channels: u32) {
        self.output_rate = rate;
        self.output_channels = channels;
    }
    pub fn resume_io(&mut self, epoch: u64) {
        self.interrupt.expected = epoch;
        self.interrupt.deadline(10_000);
    }
    pub fn seek(&mut self, position: i64, epoch: u64) -> Result<(), String> {
        unsafe {
            self.resume_io(epoch);
            if !self.metadata.seekable {
                return Err("Media source does not support seeking".into());
            }
            let target = (position as i128 + self.start_ticks as i128) / 10;
            let target = i64::try_from(target).map_err(|_| "Seek timestamp overflow")?;
            if av::avformat_seek_file(
                self.format,
                -1,
                i64::MIN,
                target,
                target,
                av::AVSEEK_FLAG_BACKWARD,
            ) < 0
            {
                return Err("Media seek failed".into());
            }
            if !self.video.is_null() {
                av::avcodec_flush_buffers(self.video);
            }
            if !self.audio.is_null() {
                av::avcodec_flush_buffers(self.audio);
            }
            av::av_packet_unref(self.packet);
            av::av_frame_unref(self.frame);
            av::av_frame_unref(self.late_frame);
            self.late_timing = None;
            self.late_preview_deadline = Instant::now() + Duration::from_millis(100);
            self.packet_pending = false;
            av::swr_free(&mut self.resampler);
            av::av_channel_layout_uninit(&mut self.input_layout);
            self.input_rate = 0;
            self.input_format = -1;
            self.eof = false;
            self.video_flush = self.video.is_null();
            self.audio_flush = self.audio.is_null();
            self.video_drained = self.video.is_null();
            self.audio_drained = self.audio.is_null();
            self.resampler_drained = self.audio.is_null();
            self.fallback_audio = position;
            self.fallback_video = position;
            Ok(())
        }
    }
    pub fn next(&mut self, mut stale_cutoff: impl FnMut() -> Option<i64>) -> Result<Item, String> {
        unsafe {
            if self.interrupt.interrupted() {
                return Ok(Item::Interrupted);
            }
            if !self.video_drained {
                let started = Instant::now();
                let got = av::avcodec_receive_frame(self.video, self.frame);
                self.profile.receive_video_ns += started.elapsed().as_nanos();
                if got == 0 {
                    #[cfg(feature = "test-instrumentation")]
                    std::thread::sleep(self.test_delay);
                    let (pts, duration) = self.video_timing()?;
                    if stale_cutoff().is_some_and(|cutoff| pts.saturating_add(duration) < cutoff) {
                        self.profile.late_candidates += 1;
                        if Instant::now() >= self.late_preview_deadline {
                            let discarded_late = self.late_timing.take().is_some();
                            av::av_frame_unref(self.late_frame);
                            self.late_preview_deadline =
                                Instant::now() + Duration::from_millis(100);
                            self.profile.late_previews += 1;
                            let item = self.video_frame(pts, duration, discarded_late, true);
                            av::av_frame_unref(self.frame);
                            return item.map(Item::Video);
                        }
                        // Keep one decoder reference, not an RGBA copy. The final late frame still
                        // has to be presented when EOF proves there is no newer replacement.
                        let replaced = self.late_timing.is_some();
                        av::av_frame_unref(self.late_frame);
                        av::av_frame_move_ref(self.late_frame, self.frame);
                        self.late_timing = Some((pts, duration));
                        return Ok(Item::DroppedVideo {
                            pts,
                            duration,
                            replaced,
                        });
                    }
                    let discarded_late = self.late_timing.take().is_some();
                    av::av_frame_unref(self.late_frame);
                    self.late_preview_deadline = Instant::now() + Duration::from_millis(100);
                    let item = self.video_frame(pts, duration, discarded_late, false);
                    av::av_frame_unref(self.frame);
                    return item.map(Item::Video);
                }
                if got == av::AVERROR_EOF {
                    self.video_drained = true;
                    if let Some((pts, duration)) = self.late_timing.take() {
                        av::av_frame_move_ref(self.frame, self.late_frame);
                        let item = self.video_frame(pts, duration, false, true);
                        av::av_frame_unref(self.frame);
                        return item.map(Item::Video);
                    }
                } else if got != av::AVERROR(libc_eagain()) {
                    return Err("Video decoder receive failed".into());
                }
            }
            if !self.audio_drained {
                let started = Instant::now();
                let got = av::avcodec_receive_frame(self.audio, self.frame);
                self.profile.receive_audio_ns += started.elapsed().as_nanos();
                if got == 0 {
                    let item = self.audio_frame();
                    av::av_frame_unref(self.frame);
                    return item.map(Item::Audio);
                }
                if got == av::AVERROR_EOF {
                    self.audio_drained = true;
                } else if got != av::AVERROR(libc_eagain()) {
                    return Err("Audio decoder receive failed".into());
                }
            }
            if self.eof {
                if !self.video_flush {
                    let result = av::avcodec_send_packet(self.video, ptr::null());
                    if result >= 0 || result == av::AVERROR_EOF {
                        self.video_flush = true;
                    } else if result != av::AVERROR(libc_eagain()) {
                        return Err("Video EOF drain failed".into());
                    }
                }
                if !self.audio_flush {
                    let result = av::avcodec_send_packet(self.audio, ptr::null());
                    if result >= 0 || result == av::AVERROR_EOF {
                        self.audio_flush = true;
                    } else if result != av::AVERROR(libc_eagain()) {
                        return Err("Audio EOF drain failed".into());
                    }
                }
                if self.audio_drained && !self.resampler_drained {
                    if !self.resampler.is_null() {
                        if let Some(pcm) = self.drain_audio()? {
                            return Ok(Item::Audio(pcm));
                        }
                    }
                    self.resampler_drained = true;
                }
                return Ok(
                    if self.video_drained && self.audio_drained && self.resampler_drained {
                        Item::End
                    } else {
                        Item::NeedInput
                    },
                );
            }
            if !self.packet_pending {
                self.interrupt.deadline(10_000);
                let started = Instant::now();
                let read = av::av_read_frame(self.format, self.packet);
                self.profile.read_frame_ns += started.elapsed().as_nanos();
                if read == av::AVERROR_EOF {
                    self.eof = true;
                    return Ok(Item::NeedInput);
                }
                if read < 0 {
                    return if self.interrupt.interrupted() {
                        Ok(Item::Interrupted)
                    } else {
                        Err("Media read failed or exceeded deadline".into())
                    };
                }
                self.packet_pending = true;
            }
            let index = (*self.packet).stream_index;
            let context = if index == self.video_index {
                self.video
            } else if index == self.audio_index {
                self.audio
            } else {
                ptr::null_mut()
            };
            if !context.is_null() {
                let started = Instant::now();
                let sent = av::avcodec_send_packet(context, self.packet);
                self.profile.send_packet_ns += started.elapsed().as_nanos();
                if sent == av::AVERROR(libc_eagain()) {
                    return Ok(Item::NeedInput);
                }
                if sent < 0 {
                    av::av_packet_unref(self.packet);
                    self.packet_pending = false;
                    return Err("Media decoder send failed".into());
                }
            }
            av::av_packet_unref(self.packet);
            self.packet_pending = false;
            Ok(Item::NeedInput)
        }
    }
    unsafe fn video_timing(&mut self) -> Result<(i64, i64), String> {
        let pts = if (*self.frame).best_effort_timestamp == av::AV_NOPTS_VALUE {
            self.fallback_video
        } else {
            rational_ticks((*self.frame).best_effort_timestamp, self.video_tb)
                .ok_or("Video timestamp overflow")?
                .saturating_sub(self.start_ticks)
        };
        let duration = rational_ticks((*self.frame).duration, self.video_tb)
            .filter(|d| *d > 0)
            .unwrap_or(TICKS / 30);
        self.fallback_video = pts.saturating_add(duration);
        Ok((pts, duration))
    }
    unsafe fn video_frame(
        &mut self,
        pts: i64,
        duration: i64,
        discarded_late: bool,
        late_preview: bool,
    ) -> Result<Video, String> {
        let started = Instant::now();
        let transfer = if (*self.frame).color_trc
            == av::AVColorTransferCharacteristic::AVCOL_TRC_UNSPECIFIED
        {
            (*self.video).color_trc
        } else {
            (*self.frame).color_trc
        };
        if transfer == av::AVColorTransferCharacteristic::AVCOL_TRC_SMPTE2084
            || transfer == av::AVColorTransferCharacteristic::AVCOL_TRC_ARIB_STD_B67
        {
            return Err("HDR requires tone mapping unavailable in provider v1".into());
        }
        if av::av_frame_apply_cropping(self.frame, 0) < 0 {
            return Err("Invalid decoded video crop".into());
        }
        let width = (*self.frame).width;
        let height = (*self.frame).height;
        self.validate_video(width, height)?;
        // FFmpeg owns and validates the input pixel-format enum. Never transmute caller input.
        if (*self.frame).format < 0
            || (*self.frame).format >= av::AVPixelFormat::AV_PIX_FMT_NB as i32
        {
            return Err("Unsupported decoded pixel format".into());
        }
        let format: av::AVPixelFormat = std::mem::transmute((*self.frame).format);
        self.scaler = av::sws_getCachedContext(
            self.scaler,
            width,
            height,
            format,
            width,
            height,
            av::AVPixelFormat::AV_PIX_FMT_RGBA,
            SWS_BILINEAR_FLAG,
            ptr::null_mut(),
            ptr::null_mut(),
            ptr::null(),
        );
        if self.scaler.is_null() {
            return Err("Cannot initialize video converter".into());
        }
        // Some decoders omit frame color metadata even though the container's codec
        // parameters supplied it. Frame overrides win; unspecified fields fall back
        // to the configured video codec instead of silently assuming BT.601/range.
        let colorspace = if (*self.frame).colorspace == av::AVColorSpace::AVCOL_SPC_UNSPECIFIED {
            (*self.video).colorspace
        } else {
            (*self.frame).colorspace
        };
        let color_range = if (*self.frame).color_range == av::AVColorRange::AVCOL_RANGE_UNSPECIFIED
        {
            (*self.video).color_range
        } else {
            (*self.frame).color_range
        };
        let matrix = match colorspace {
            av::AVColorSpace::AVCOL_SPC_BT709 => av::SWS_CS_ITU709,
            av::AVColorSpace::AVCOL_SPC_BT2020_NCL | av::AVColorSpace::AVCOL_SPC_BT2020_CL => {
                av::SWS_CS_BT2020
            }
            _ => av::SWS_CS_ITU601,
        };
        let coefficients = av::sws_getCoefficients(matrix);
        if av::sws_setColorspaceDetails(
            self.scaler,
            coefficients,
            i32::from(color_range == av::AVColorRange::AVCOL_RANGE_JPEG),
            coefficients,
            1,
            0,
            1 << 16,
            1 << 16,
        ) < 0
        {
            return Err("Unsupported video color conversion".into());
        }
        let stride = width as usize * 4;
        let length = stride * height as usize;
        // sws_scale writes every byte of tightly packed RGBA when it returns height.
        // Allocate uninitialized storage rather than clearing a full 4K frame first.
        let mut storage: Vec<std::mem::MaybeUninit<u8>> = Vec::new();
        storage
            .try_reserve_exact(length)
            .map_err(|_| "Cannot allocate bounded RGBA frame")?;
        storage.resize_with(length, std::mem::MaybeUninit::uninit);
        let mut dest = [
            storage.as_mut_ptr().cast::<u8>(),
            ptr::null_mut(),
            ptr::null_mut(),
            ptr::null_mut(),
        ];
        let lines = [stride as i32, 0, 0, 0];
        if av::sws_scale(
            self.scaler,
            (*self.frame).data.as_ptr() as *const *const u8,
            (*self.frame).linesize.as_ptr(),
            0,
            height,
            dest.as_mut_ptr(),
            lines.as_ptr(),
        ) != height
        {
            return Err("Video conversion failed".into());
        }
        let mut storage = std::mem::ManuallyDrop::new(storage);
        let pixels = Vec::from_raw_parts(
            storage.as_mut_ptr().cast::<u8>(),
            storage.len(),
            storage.capacity(),
        );
        self.profile.rgba_allocation_conversion_ns += started.elapsed().as_nanos();
        self.profile.rgba_bytes += length as u64;
        self.profile.converted_frames += 1;
        Ok(Video {
            pixels,
            width: width as u32,
            height: height as u32,
            pts,
            duration,
            discarded_late,
            late_preview,
        })
    }
    unsafe fn ensure_resampler(&mut self) -> Result<(), String> {
        if (*self.frame).sample_rate <= 0
            || (*self.frame).sample_rate > 384000
            || (*self.frame).ch_layout.nb_channels <= 0
            || (*self.frame).ch_layout.nb_channels > 64
        {
            return Err("Invalid decoded audio format".into());
        }
        let changed = self.resampler.is_null()
            || self.input_rate != (*self.frame).sample_rate
            || self.input_format != (*self.frame).format
            || av::av_channel_layout_compare(&self.input_layout, &(*self.frame).ch_layout) != 0;
        if changed {
            // Explicitly reject midstream audio format changes rather than drop converter tail.
            if !self.resampler.is_null() {
                return Err("Midstream audio format change unsupported in provider v1".into());
            }
            let mut output_layout: av::AVChannelLayout = std::mem::zeroed();
            av::av_channel_layout_default(&mut output_layout, self.output_channels as i32);
            if (*self.frame).format < 0
                || (*self.frame).format >= av::AVSampleFormat::AV_SAMPLE_FMT_NB as i32
            {
                return Err("Unsupported decoded sample format".into());
            }
            let format: av::AVSampleFormat = std::mem::transmute((*self.frame).format);
            let result = av::swr_alloc_set_opts2(
                &mut self.resampler,
                &output_layout,
                av::AVSampleFormat::AV_SAMPLE_FMT_FLT,
                self.output_rate as i32,
                &(*self.frame).ch_layout,
                format,
                (*self.frame).sample_rate,
                0,
                ptr::null_mut(),
            );
            av::av_channel_layout_uninit(&mut output_layout);
            if result < 0 || self.resampler.is_null() || av::swr_init(self.resampler) < 0 {
                return Err("Cannot initialize audio converter".into());
            }
            self.input_rate = (*self.frame).sample_rate;
            self.input_format = (*self.frame).format;
            if av::av_channel_layout_copy(&mut self.input_layout, &(*self.frame).ch_layout) < 0 {
                return Err("Cannot retain audio channel layout".into());
            }
        }
        Ok(())
    }
    unsafe fn convert_audio(
        &mut self,
        input: *mut *const u8,
        count: i32,
        pts: i64,
    ) -> Result<Option<Pcm>, String> {
        let samples = av::swr_get_out_samples(self.resampler, count);
        if samples < 0 || samples as usize * self.output_channels as usize > self.max_pcm_samples {
            return Err("Audio conversion exceeds frame budget".into());
        }
        let mut output = vec![0f32; samples as usize * self.output_channels as usize];
        let mut pointer = output.as_mut_ptr().cast::<u8>();
        // Older FFmpeg headers expose a mutable channel-array pointer; newer ones accept const.
        let produced = av::swr_convert(self.resampler, &raw mut pointer, samples, input, count);
        if produced < 0 {
            return Err("Audio conversion failed".into());
        }
        if produced == 0 {
            return Ok(None);
        }
        output.truncate(produced as usize * self.output_channels as usize);
        self.fallback_audio = pts.saturating_add(produced as i64 * TICKS / self.output_rate as i64);
        Ok(Some(Pcm {
            samples: output,
            pts,
            rate: self.output_rate,
            channels: self.output_channels,
        }))
    }
    unsafe fn audio_frame(&mut self) -> Result<Pcm, String> {
        self.ensure_resampler()?;
        let pts = if (*self.frame).best_effort_timestamp == av::AV_NOPTS_VALUE {
            self.fallback_audio
        } else {
            rational_ticks((*self.frame).best_effort_timestamp, self.audio_tb)
                .ok_or("Audio timestamp overflow")?
                .saturating_sub(self.start_ticks)
                .saturating_sub(
                    av::swr_get_delay(self.resampler, self.input_rate as i64) * TICKS
                        / self.input_rate as i64,
                )
        };
        let input = (*self.frame).extended_data as *mut *const u8;
        Ok(self
            .convert_audio(input, (*self.frame).nb_samples, pts)?
            .unwrap_or(Pcm {
                samples: Vec::new(),
                pts,
                rate: self.output_rate,
                channels: self.output_channels,
            }))
    }
    unsafe fn drain_audio(&mut self) -> Result<Option<Pcm>, String> {
        self.convert_audio(ptr::null_mut(), 0, self.fallback_audio)
    }
}
impl Drop for Decoder {
    fn drop(&mut self) {
        unsafe {
            if self.profile_enabled {
                let p = &self.profile;
                let _=writeln!(std::io::stderr(),"{{\"rpf_native_profile\":true,\"send_packet_ns\":{},\"receive_video_ns\":{},\"receive_audio_ns\":{},\"read_frame_ns\":{},\"rgba_allocation_conversion_ns\":{},\"rgba_bytes\":{},\"converted_frames\":{},\"late_candidates\":{},\"late_previews\":{}}}",p.send_packet_ns,p.receive_video_ns,p.receive_audio_ns,p.read_frame_ns,p.rgba_allocation_conversion_ns,p.rgba_bytes,p.converted_frames,p.late_candidates,p.late_previews);
            }
            av::swr_free(&mut self.resampler);
            av::av_channel_layout_uninit(&mut self.input_layout);
            if !self.scaler.is_null() {
                av::sws_freeContext(self.scaler);
            }
            av::av_frame_free(&mut self.frame);
            av::av_frame_free(&mut self.late_frame);
            av::av_packet_free(&mut self.packet);
            av::avcodec_free_context(&mut self.video);
            av::avcodec_free_context(&mut self.audio);
            if !self.format.is_null() {
                av::avformat_close_input(&mut self.format);
            }
        }
    }
}
// Darwin uses errno 35; Linux/Windows use 11. No dependency on errno TLS.
#[cfg(target_os = "macos")]
fn libc_eagain() -> i32 {
    35
}
#[cfg(not(target_os = "macos"))]
fn libc_eagain() -> i32 {
    11
}
