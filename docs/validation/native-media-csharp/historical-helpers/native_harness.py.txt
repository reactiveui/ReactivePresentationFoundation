"""Run only at root's native execution gate. Real FFmpeg fixtures, no mock sink.
Usage: python3 native_harness.py /absolute/librpf_media.so /absolute/fixtures
Audio acceptance is separately reported; --require-audio makes absence fatal.
"""
import argparse
import ctypes as C
import os
import pathlib
import threading
import time
import zlib

U32=C.c_uint32;U64=C.c_uint64;I64=C.c_int64;F64=C.c_double;PTR=C.c_void_p
HEADER=[('byte_size',U32),('abi_version',U32)]
def structure(name,fields):
    return type(name,(C.Structure,),{'_fields_':HEADER+fields})
Create=structure('Create',[('video_bytes',U64),('video_frames',U32),('audio_milliseconds',U32),('decode_threads',U32),('reserved',U32)])
Open=structure('Open',[('source_generation',U64),('source',PTR),('source_length',U64),('desired_state',U32),('scrubbing',U32),('rate',F64),('volume',F64),('balance',F64),('muted',U32),('reserved',U32)])
Command=structure('Command',[('source_generation',U64),('serial',U64),('kind',U32),('reserved',U32),('position',I64),('value',F64),('aux',F64),('flag',U32),('padding',U32)])
State=structure('State',[('source_generation',U64),('accepted_serial',U64),('actual_state',U32),('desired_state',U32),('flags',U32),('duration_kind',U32),('position',I64),('duration',I64),('width',U32),('height',U32),('display_aspect',F64),('dropped_frames',U64),('audio_underruns',U64),('retained_video_bytes',U64),('queued_audio_frames',U64),('pending_commands',U32),('reserved',U32)])
Event=structure('Event',[('source_generation',U64),('serial',U64),('kind',U32),('status',U32),('position',I64),('message_length',U32),('reserved',U32),('message',C.c_uint8*512)])
Frame=structure('Frame',[('lease',U64),('session',U64),('source_generation',U64),('sequence',U64),('pts',I64),('duration',I64),('width',U32),('height',U32),('pixel_format',U32),('color_flags',U32),('stride',U64),('byte_length',U64),('pixels',PTR)])
def packet(packet_type,**fields):
    result=packet_type();result.byte_size=C.sizeof(packet_type);result.abi_version=1
    for key,value in fields.items():setattr(result,key,value)
    return result
def rss():
    if pathlib.Path('/proc/self/status').exists():
        for line in pathlib.Path('/proc/self/status').read_text().splitlines():
            if line.startswith('VmRSS:'):return int(line.split()[1])*1024
    return None
def threads():
    path=pathlib.Path('/proc/self/task')
    return len(list(path.iterdir())) if path.exists() else None
class Native:
    def __init__(self,path):
        self.lib=C.CDLL(str(path))
        for name,types in {
            'create':[C.POINTER(Create),C.POINTER(U64)],'open':[U64,C.POINTER(Open)],
            'command':[U64,C.POINTER(Command)],'state':[U64,C.POINTER(State)],
            'poll_event':[U64,C.POINTER(Event)],'acquire_frame':[U64,C.POINTER(Frame)],
            'release_frame':[U64,U64],'cancel':[U64],'release':[U64]}.items():
            function=getattr(self.lib,'rpf_media_'+name);function.argtypes=types;function.restype=U32
    def call(self,name,*args):return getattr(self.lib,'rpf_media_'+name)(*args)
    def create(self):
        request=packet(Create,video_bytes=16*1024*1024,video_frames=3,audio_milliseconds=250,decode_threads=1)
        handle=U64();assert self.call('create',C.byref(request),C.byref(handle))==0;return handle.value
    def open(self,handle,path,generation=1,desired=4,scrub=True):
        text=os.fsencode(str(path.resolve()));buffer=C.create_string_buffer(text)
        request=packet(Open,source_generation=generation,source=C.cast(buffer,PTR),source_length=len(text),desired_state=desired,scrubbing=scrub,rate=1,volume=.5,balance=0)
        assert self.call('open',handle,C.byref(request))==0
    def command(self,handle,serial,kind,generation=1,**args):
        request=packet(Command,source_generation=generation,serial=serial,kind=kind,**args)
        return self.call('command',handle,C.byref(request))
    def state(self,handle):
        state=packet(State);assert self.call('state',handle,C.byref(state))==0;return state
    def event(self,handle):
        event=packet(Event);status=self.call('poll_event',handle,C.byref(event));assert status in (0,1)
        return event if status==0 else None
    def wait(self,handle,predicate,seconds=4):
        deadline=time.monotonic()+seconds
        while time.monotonic()<deadline:
            event=self.event(handle)
            if event and predicate(event):return event
            if event and event.kind==3:
                raise AssertionError(bytes(event.message[:event.message_length]).decode())
            time.sleep(.002)
        raise AssertionError('Timed out waiting for media event')
    def frame(self,handle):
        frame=packet(Frame);status=self.call('acquire_frame',handle,C.byref(frame));assert status in (0,1,2)
        return frame if status==0 else None
    def wait_frame(self,handle,seconds=4):
        deadline=time.monotonic()+seconds
        while time.monotonic()<deadline:
            frame=self.frame(handle)
            if frame:return frame
            time.sleep(.002)
        raise AssertionError('Timed out waiting for decoded video frame')

def run(native,fixtures,require_audio):
    assert C.sizeof(Create)==32 and C.sizeof(Open)==72 and C.sizeof(Command)==64
    assert C.sizeof(State)==112 and C.sizeof(Event)==560 and C.sizeof(Frame)==96
    # Independent lossless fixtures validate channel order, straight alpha and
    # matrix/range conversion with known samples, beyond nonzero-pixel checks.
    for filename,expected,tolerance in (
        ('rgba.mkv',((255,0,0,255),(0,255,0,128),(0,0,255,0),(17,33,65,77)),0),
        ('limited709.mkv',((0,0,0,255),(255,255,255,255),(255,0,0,255),(0,255,0,255)),3)):
        handle=native.create()
        try:
            native.open(handle,fixtures/filename)
            native.wait(handle,lambda event:event.kind==1)
            frame=native.wait_frame(handle)
            assert (frame.width,frame.height)==(64,16)
            pixels=C.string_at(frame.pixels,frame.byte_length)
            try:
                for index,target in enumerate(expected):
                    offset=8*frame.stride+(index*16+8)*4
                    actual=tuple(pixels[offset:offset+4])
                    assert all(abs(a-b)<=tolerance for a,b in zip(actual,target)),(filename,index,actual,target)
            finally:assert native.call('release_frame',handle,frame.lease)==0
        finally:native.call('release',handle)
    handle=native.create()
    try:
        invalid=packet(Command,source_generation=1,serial=1,kind=4,position=-1)
        assert native.call('command',handle,C.byref(invalid))==3
        wrong=[]
        thread=threading.Thread(target=lambda:wrong.append(native.call('state',handle,C.byref(packet(State)))))
        thread.start();thread.join();assert wrong==[5]
        native.open(handle,fixtures/'video.mkv')
        native.wait(handle,lambda e:e.kind==1)
        state=native.state(handle);assert state.width==96 and state.height==64 and state.flags&1 and not state.flags&2
        first=native.wait_frame(handle)
        assert first.pixel_format==1 and first.stride==first.width*4 and first.byte_length==first.stride*first.height
        assert any(C.string_at(first.pixels,first.byte_length))
        old_bytes=C.string_at(first.pixels,first.byte_length)
        assert native.command(handle,1,1)==0
        time.sleep(.15)
        assert native.command(handle,2,2)==0
        time.sleep(.04);paused=native.state(handle).position;time.sleep(.08)
        assert abs(native.state(handle).position-paused)<10_000
        assert native.command(handle,3,4,position=7_500_000)==0
        native.wait(handle,lambda e:e.kind==4 and e.serial==3)
        sought=native.wait_frame(handle)
        assert sought.pts<=7_500_000+sought.duration and sought.pts+sought.duration>7_500_000
        assert native.call('release_frame',handle,sought.lease)==0
        # Overlap seek requests. Only the most recent accepted seek must finish.
        serial=4
        for index in range(32):
            assert native.command(handle,serial,4,position=(index%8)*100_000) in (0,2);serial+=1
        while native.command(handle,serial,4,position=5_000_000)==2:time.sleep(.002)
        native.wait(handle,lambda e:e.kind==4 and e.serial==serial)
        native.open(handle,fixtures/'video.mkv',generation=2)
        native.wait(handle,lambda e:e.kind==1 and e.source_generation==2)
        assert native.command(handle,serial+1,1,generation=1)==4
        assert C.string_at(first.pixels,first.byte_length)==old_bytes
        assert native.call('release',handle)==0
        assert C.string_at(first.pixels,first.byte_length)==old_bytes
        assert native.call('release_frame',handle+1,first.lease)==4
        assert native.call('release_frame',handle,first.lease)==0
        assert native.call('release_frame',handle,first.lease)==4
        handle=None
    finally:
        if handle is not None:native.call('release',handle)
    # Genuine playback traversal and drained End; decoding does not shell out.
    handle=native.create()
    try:
        native.open(handle,fixtures/'video.mkv',desired=3)
        native.wait(handle,lambda e:e.kind==1)
        native.wait(handle,lambda e:e.kind==2,seconds=4)
        assert native.state(handle).actual_state==6
        assert native.command(handle,1,1)==0
        native.wait(handle,lambda e:e.kind==4 and e.serial==1)
        native.wait(handle,lambda e:e.kind==2,seconds=4)
    finally:native.call('release',handle)
    # High-rate real decoding forces stale-frame backpressure without relying on
    # a machine being slow. Dropped RGBA work must still deliver the final frame.
    handle=native.create()
    try:
        native.open(handle,fixtures/'long-video.mkv')
        native.wait(handle,lambda event:event.kind==1)
        frame=native.wait_frame(handle);native.call('release_frame',handle,frame.lease)
        assert native.command(handle,1,5,value=16)==0
        native.wait(handle,lambda event:event.kind==4 and event.serial==1)
        assert native.command(handle,2,1)==0
        native.wait(handle,lambda event:event.kind==2,seconds=3)
        state=native.state(handle);assert state.dropped_frames>0
        final_frame=native.wait_frame(handle)
        try:assert final_frame.pts>=49_000_000
        finally:assert native.call('release_frame',handle,final_frame.lease)==0
    finally:native.call('release',handle)
    # Corrupt data must fail asynchronously with bounded diagnostics.
    handle=native.create()
    try:
        native.open(handle,fixtures/'corrupt.bin')
        event=native.wait(handle,lambda e:e.kind==3)
        assert event.status==7 and event.message_length<=512
    finally:native.call('release',handle)
    # Audio uses the actual desktop device or fails. No null sink is substituted.
    handle=native.create();audio_result='unavailable'
    try:
        native.open(handle,fixtures/'audio.wav',desired=3)
        result=native.wait(handle,lambda e:e.kind in (1,3))
        if result.kind==1:
            assert native.state(handle).flags&16
            native.wait(handle,lambda e:e.kind==2,seconds=5);audio_result='actual device stream exercised; audibility/loopback unverified'
        elif require_audio:
            raise AssertionError(bytes(result.message[:result.message_length]).decode())
    finally:native.call('release',handle)
    # UI deliberately does not consume frames. Queue and bytes must plateau.
    handle=native.create()
    try:
        native.open(handle,fixtures/'long-video.mkv',desired=3)
        native.wait(handle,lambda e:e.kind==1)
        for _ in range(50):
            state=native.state(handle);assert state.retained_video_bytes<=16*1024*1024
            assert state.pending_commands<=16;time.sleep(.01)
    finally:native.call('release',handle)
    time.sleep(.15);base_threads=threads();base_rss=rss()
    # Close/release races with real FFmpeg open/probe. Cross-thread cancel/release.
    latencies=[]
    for index in range(100):
        handle=native.create();native.open(handle,fixtures/'video.mkv')
        started=time.monotonic()
        result=[]
        thread=threading.Thread(target=lambda:result.extend([native.call('cancel',handle),native.call('release',handle)]))
        thread.start();thread.join(timeout=.5);assert not thread.is_alive() and result==[0,0]
        latencies.append(time.monotonic()-started)
    deadline=time.monotonic()+3
    while threads() is not None and threads()>base_threads and time.monotonic()<deadline:time.sleep(.01)
    if base_threads is not None:assert threads()<=base_threads
    final_rss=rss()
    if base_rss is not None:assert final_rss-base_rss<64*1024*1024
    print({'audio':audio_result,'cancel_release_max_seconds':max(latencies),
           'native_threads_baseline':base_threads,'native_threads_final':threads(),
           'rss_delta_bytes':None if base_rss is None else final_rss-base_rss})

def check_late_preview(native,fixtures):
    # This hook exists only with Cargo feature test-instrumentation. Real FFmpeg
    # decoding is retained; delay models a decoder that stays behind continuously.
    previous=os.environ.get('RPF_MEDIA_TEST_VIDEO_DELAY_MS')
    os.environ['RPF_MEDIA_TEST_VIDEO_DELAY_MS']='80'
    handle=native.create();previews={};ended=False
    try:
        native.open(handle,fixtures/'video.mkv',desired=3)
        native.wait(handle,lambda event:event.kind==1)
        deadline=time.monotonic()+8
        while time.monotonic()<deadline:
            event=native.event(handle)
            if event and event.kind==3:raise AssertionError(bytes(event.message[:event.message_length]).decode())
            frame=native.frame(handle)
            if frame:
                try:
                    state=native.state(handle)
                    assert state.position>=frame.pts
                    if frame.color_flags&2 and frame.sequence not in previews:
                        assert frame.pts+frame.duration<state.position
                        previews[frame.sequence]=(frame.pts,zlib.crc32(C.string_at(frame.pixels,frame.byte_length)),time.monotonic())
                finally:native.call('release_frame',handle,frame.lease)
            if event and event.kind==2:ended=True;break
            time.sleep(.004)
        assert ended,'Slow real decoder did not drain'
        samples=list(previews.values());assert len(samples)>=3,previews
        assert len({sample[1] for sample in samples})>=2,'Late previews did not visibly change'
        assert all(a[0]<b[0] for a,b in zip(samples,samples[1:]))
        assert max(b[2]-a[2] for a,b in zip(samples,samples[1:]))<1,'Visible preview froze during persistent lag'
        final_frame=native.wait_frame(handle)
        try:assert final_frame.pts>=10_000_000
        finally:native.call('release_frame',handle,final_frame.lease)
        assert native.state(handle).dropped_frames>0
        print({'persistent_lag_previews':len(samples),'persistent_lag_unique_pixel_checksums':len({sample[1] for sample in samples})})
    finally:
        native.call('release',handle)
        if previous is None:os.environ.pop('RPF_MEDIA_TEST_VIDEO_DELAY_MS',None)
        else:os.environ['RPF_MEDIA_TEST_VIDEO_DELAY_MS']=previous

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('library',type=pathlib.Path);parser.add_argument('fixtures',type=pathlib.Path);parser.add_argument('--require-audio',action='store_true');parser.add_argument('--check-late-preview',action='store_true')
    args=parser.parse_args();native=Native(args.library.resolve());fixtures=args.fixtures.resolve()
    run(native,fixtures,args.require_audio)
    if args.check_late_preview:check_late_preview(native,fixtures)
