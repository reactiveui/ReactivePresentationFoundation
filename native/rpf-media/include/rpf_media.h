#ifndef RPF_MEDIA_H
#define RPF_MEDIA_H
#include <stdint.h>
#ifdef __cplusplus
extern "C" {
#endif
/* Little-endian 64-bit desktop ABI. All reserved fields must be zero.
   Control/poll/state/acquire belong to create's thread. Cancel, release session,
   and release frame are cross-thread safe. Calls never run managed callbacks. */
enum { RPF_MEDIA_ABI=1 };
enum { RPF_OK=0, RPF_EMPTY=1, RPF_BUSY=2, RPF_INVALID=3, RPF_STALE=4,
       RPF_THREAD=5, RPF_UNSUPPORTED=6, RPF_FAILURE=7, RPF_PANIC=8 };
enum { RPF_CLOSED=0, RPF_OPENING=1, RPF_READY=2, RPF_PLAYING=3,
       RPF_PAUSED=4, RPF_STOPPED=5, RPF_ENDED=6, RPF_FAILED=7 };
enum { RPF_PLAY=1,RPF_PAUSE=2,RPF_STOP=3,RPF_SEEK=4,RPF_RATE=5,
       RPF_MIX=6,RPF_SCRUB=7,RPF_CLOSE=8 };
enum { RPF_OPENED=1,RPF_END=2,RPF_ERROR=3,RPF_SEEKED=4,RPF_CLOSED_EVENT=5 };
enum { RPF_VIDEO=1,RPF_AUDIO=2,RPF_CAN_SEEK=4,RPF_CAN_PAUSE=8,
       RPF_AUDIO_DEVICE=16,RPF_ESTIMATED_AUDIO_CLOCK=32 };
/* Additive descriptor bits, no layout change: a preview is the newest decoded
   frame available while codec decoding remains late. It is not a future frame.
   Presented previews are not counted as dropped; superseded candidates are. */
enum { RPF_RGBA_SDR=1, RPF_FRAME_LATE_PREVIEW=2 };
typedef struct { uint32_t byte_size,abi_version; uint64_t flags;
 uint32_t avformat_major,avcodec_major,avutil_major,swscale_major,swresample_major,reserved;
} RpfMediaCapabilities;
typedef struct { uint32_t byte_size,abi_version; uint64_t video_bytes;
 uint32_t video_frames,audio_milliseconds,decode_threads,reserved;
} RpfMediaCreate;
typedef struct { uint32_t byte_size,abi_version; uint64_t source_generation;
 const uint8_t *source; uint64_t source_length; uint32_t desired_state,scrubbing;
 double rate,volume,balance; uint32_t muted,reserved;
} RpfMediaOpen;
typedef struct { uint32_t byte_size,abi_version; uint64_t source_generation,serial;
 uint32_t kind,reserved; int64_t position; double value,aux; uint32_t flag,padding;
} RpfMediaCommand;
typedef struct { uint32_t byte_size,abi_version; uint64_t source_generation,accepted_serial;
 uint32_t actual_state,desired_state,flags,duration_kind; int64_t position,duration;
 uint32_t width,height; double display_aspect; uint64_t dropped_frames,audio_underruns,
 retained_video_bytes,queued_audio_frames; uint32_t pending_commands,reserved;
} RpfMediaState;
typedef struct { uint32_t byte_size,abi_version; uint64_t source_generation,serial;
 uint32_t kind,status; int64_t position; uint32_t message_length,reserved;
 uint8_t message[512];
} RpfMediaEvent;
typedef struct { uint32_t byte_size,abi_version; uint64_t lease,session,source_generation,sequence;
 int64_t pts,duration; uint32_t width,height,pixel_format,color_flags;
 uint64_t stride,byte_length; const uint8_t *pixels;
} RpfMediaFrame;
uint32_t rpf_media_capabilities(RpfMediaCapabilities*);
uint32_t rpf_media_create(const RpfMediaCreate*,uint64_t*);
uint32_t rpf_media_open(uint64_t,const RpfMediaOpen*);
uint32_t rpf_media_command(uint64_t,const RpfMediaCommand*);
uint32_t rpf_media_state(uint64_t,RpfMediaState*);
uint32_t rpf_media_poll_event(uint64_t,RpfMediaEvent*);
uint32_t rpf_media_acquire_frame(uint64_t,RpfMediaFrame*);
uint32_t rpf_media_release_frame(uint64_t,uint64_t);
uint32_t rpf_media_cancel(uint64_t);
uint32_t rpf_media_release(uint64_t);
#ifdef __cplusplus
}
#endif
#endif
