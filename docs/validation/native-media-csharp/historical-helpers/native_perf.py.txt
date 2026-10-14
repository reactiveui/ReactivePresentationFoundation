"""Optional real native performance gate; descriptive measurements, no invented targets.
Usage: python3 native_perf.py LIBRARY PERF_FIXTURE_DIRECTORY [--players 1] [--decode-threads 1]
Produces JSON open/seek latency, sampled video age, CPU, native bytes and RSS.
No audible output, GPU transfer or managed rendering performance is inferred.
"""
import argparse
import ctypes as C
import json
import pathlib
import statistics
import time
from native_harness import Native,Create,packet,U64,rss,threads

def report(native,path,players,decode_threads):
    handles=[];opened=[];seeks=[];ages_lower=[];ages_upper=[];sample_spans=[];peak_bytes=0;peak_rss=rss();late_previews=0
    initial_threads=threads();initial_rss=rss();initial_cpu=time.process_time()
    wall=time.monotonic();max_sequence={};seen_frames=0
    try:
        for _ in range(players):
            request=packet(Create,video_bytes=160*1024*1024,video_frames=3,audio_milliseconds=250,decode_threads=decode_threads)
            handle=U64();assert native.call('create',C.byref(request),C.byref(handle))==0
            handles.append(handle.value)
            started=time.monotonic();native.open(handle.value,path)
            native.wait(handle.value,lambda event:event.kind==1,seconds=15)
            frame=native.wait_frame(handle.value,seconds=15);native.call('release_frame',handle.value,frame.lease)
            opened.append(time.monotonic()-started)
        for handle in handles:
            for serial,target in enumerate((20_000_000,5_000_000,15_000_000),1):
                started=time.monotonic();assert native.command(handle,serial,4,position=target)==0
                native.wait(handle,lambda event:event.kind==4 and event.serial==serial,seconds=15)
                seeks.append(time.monotonic()-started)
            assert native.command(handle,4,3)==0
            native.wait(handle,lambda event:event.kind==4 and event.serial==4,seconds=15)
            assert native.command(handle,5,1)==0
        ended=set();deadline=time.monotonic()+30
        while len(ended)<len(handles) and time.monotonic()<deadline:
            for handle in handles:
                event=native.event(handle)
                if event and event.kind==2:ended.add(handle)
                if event and event.kind==3:raise AssertionError(bytes(event.message[:event.message_length]).decode())
                before=native.state(handle);peak_bytes=max(peak_bytes,before.retained_video_bytes)
                frame=native.frame(handle)
                if frame:
                    after=native.state(handle)
                    if max_sequence.get(handle)!=frame.sequence:
                        seen_frames+=1;max_sequence[handle]=frame.sequence
                        if frame.color_flags&2:late_previews+=1
                        # Two independent ABI calls cannot form an atomic pair.
                        # Report an acquisition interval, not fabricated negative age.
                        assert after.position>=before.position
                        assert after.position>=frame.pts, 'Presented frame is ahead of the published playing clock'
                        ages_lower.append(max(0,before.position-frame.pts)/10_000_000)
                        ages_upper.append((after.position-frame.pts)/10_000_000)
                        sample_spans.append((after.position-before.position)/10_000_000)
                    native.call('release_frame',handle,frame.lease)
            if rss() is not None:peak_rss=max(peak_rss,rss())
            time.sleep(.004)
        assert len(ended)==len(handles),'Native traversal did not finish within 30 seconds'
        snapshots=[native.state(handle) for handle in handles]
    finally:
        for handle in handles:native.call('release',handle)
    time.sleep(.1)
    def distribution(values):
        if not values:return None
        ordered=sorted(values);return {'min':ordered[0],'median':statistics.median(ordered),'p95':ordered[min(len(ordered)-1,int(len(ordered)*.95))],'max':ordered[-1]}
    return {'fixture':path.name,'players':players,'decode_threads_per_player':decode_threads,'open_first_frame_seconds':distribution(opened),
            'seek_preroll_seconds':distribution(seeks),
            'sampled_presented_frame_age_lower_seconds':distribution(ages_lower),
            'sampled_presented_frame_age_upper_seconds':distribution(ages_upper),
            'sample_clock_bracket_width_seconds':distribution(sample_spans),
            'sampled_distinct_frames':seen_frames,'sampled_late_previews':late_previews,'dropped_frames':sum(s.dropped_frames for s in snapshots),
            'native_peak_retained_rgba_bytes_per_player':peak_bytes,
            'process_rss_initial':initial_rss,'process_rss_peak':peak_rss,'process_rss_after_release':rss(),
            'process_cpu_seconds':time.process_time()-initial_cpu,'wall_seconds':time.monotonic()-wall,
            'process_threads_initial':initial_threads,'process_threads_after_release':threads()}

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('library',type=pathlib.Path);parser.add_argument('fixtures',type=pathlib.Path)
    parser.add_argument('--players',type=int,default=1)
    parser.add_argument('--decode-threads',type=int,default=1)
    parser.add_argument('--codec',choices=('ffv1','h264','both'),default='both');args=parser.parse_args()
    assert 1<=args.players<=8
    assert 1<=args.decode_threads<=4
    native=Native(args.library.resolve())
    extensions=('mkv','mp4') if args.codec=='both' else ('mkv',) if args.codec=='ffv1' else ('mp4',)
    print(json.dumps([report(native,args.fixtures.resolve()/f'{geometry}.{extension}',args.players,args.decode_threads)
                     for extension in extensions for geometry in ('1280x720','1920x1080','3840x2160')],indent=2))
