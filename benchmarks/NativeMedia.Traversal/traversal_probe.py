"""Measure one native video-only traversal in a fresh process.
From the repository root:
python3 benchmarks/NativeMedia.Traversal/traversal_probe.py LIBRARY FIXTURE \
    --harness-directory native/rpf-media/tests --decode-threads 2
The current native_harness module supplies the independently authored C ABI bindings.
Initial pause/preroll precedes the measured speed-one traversal; no seeks or stops.
"""
import argparse
import ctypes as C
import json
import pathlib
import sys
import threading
import time

def distribution(values):
    if not values:return None
    values=sorted(values)
    return {'min':values[0],'median':values[len(values)//2],'p95':values[min(len(values)-1,int(len(values)*.95))],'max':values[-1]}

def measure(args):
    sys.path.insert(0,str(args.harness_directory.resolve()))
    from native_harness import Native,Create,packet,U64,rss,threads
    native=Native(args.library.resolve());handle=U64()
    request=packet(Create,video_bytes=160*1024*1024,video_frames=3,audio_milliseconds=250,decode_threads=args.decode_threads)
    baseline_rss=rss();baseline_threads=threads();samples=[];stop=threading.Event()
    def sample_process():
        while not stop.wait(args.sample_milliseconds/1000):
            samples.append((time.monotonic(),rss(),threads()))
    sampler=threading.Thread(target=sample_process,name='rpf-evidence-sampler',daemon=True)
    sampler.start();opened=time.monotonic();accepted=None;first_playing=None;ended=None
    frame_age_lower=[];frame_age_upper=[];snapshot_ages=[];seen=set();previews=0;cpu_at_start=None
    try:
        assert native.call('create',C.byref(request),C.byref(handle))==0
        native.open(handle.value,args.fixture.resolve(),desired=4)
        native.wait(handle.value,lambda event:event.kind==1,seconds=30)
        frame=native.wait_frame(handle.value,seconds=30)
        assert native.call('release_frame',handle.value,frame.lease)==0
        initial=native.state(handle.value);assert initial.flags&1 and not initial.flags&2,'Probe supports video-only fixtures'
        open_preroll=time.monotonic()-opened
        cpu_at_start=time.process_time();accepted=time.monotonic()
        assert native.command(handle.value,1,1)==0
        deadline=accepted+args.timeout
        while time.monotonic()<deadline:
            event=native.event(handle.value)
            if event and event.kind==3:raise AssertionError(bytes(event.message[:event.message_length]).decode())
            before=native.state(handle.value)
            if first_playing is None and before.actual_state==3 and before.accepted_serial>=1:first_playing=time.monotonic()
            frame=native.frame(handle.value)
            if frame:
                try:
                    acquisition=time.monotonic();after=native.state(handle.value)
                    if frame.sequence not in seen:
                        seen.add(frame.sequence)
                        if frame.color_flags&2:previews+=1
                        assert after.position>=frame.pts,'Native frame/state publication invariant failed'
                        snapshot_ages.append(max(0,after.position-frame.pts)/10_000_000)
                        if first_playing is not None:
                            # Video-only monotonic clock anchor occurred between
                            # Play submission and the first observed accepted Playing.
                            pts=frame.pts/10_000_000;initial_seconds=initial.position/10_000_000
                            frame_age_lower.append(max(0,initial_seconds+acquisition-first_playing-pts))
                            frame_age_upper.append(max(0,initial_seconds+acquisition-accepted-pts))
                finally:assert native.call('release_frame',handle.value,frame.lease)==0
            if event and event.kind==2:ended=time.monotonic();break
            time.sleep(.002)
        assert ended is not None and first_playing is not None,'Traversal did not finish'
        traversal_cpu=time.process_time()-cpu_at_start
        final=native.state(handle.value);release_started=time.monotonic()
        assert native.call('release',handle.value)==0;handle.value=0
        release_call=time.monotonic()-release_started
        retirement_deadline=time.monotonic()+3
        while threads() is not None and threads()>baseline_threads+1 and time.monotonic()<retirement_deadline:time.sleep(.005)
    finally:
        if handle.value:native.call('release',handle.value)
        stop.set();sampler.join(timeout=1)
    observed_threads=[s[2] for s in samples if s[2] is not None]
    observed_rss=[s[1] for s in samples if s[1] is not None]
    return {'fixture':args.fixture.name,'decode_threads_per_player':args.decode_threads,'players':1,
            'sampling_interval_milliseconds':args.sample_milliseconds,'sampler_thread_count':1,
            'open_preroll_seconds_excluded_from_traversal':open_preroll,
            'play_submission_to_ended_event_seconds':ended-accepted,
            'observed_accepted_playing_to_ended_event_seconds':ended-first_playing,
            'play_anchor_uncertainty_seconds':first_playing-accepted,
            'traversal_process_cpu_seconds_including_sampler':traversal_cpu,
            'sampled_frame_age_wall_anchor_lower_seconds':distribution(frame_age_lower),
            'sampled_frame_age_wall_anchor_upper_seconds':distribution(frame_age_upper),
            'sampled_frame_age_published_state_seconds':distribution(snapshot_ages),
            'sampled_distinct_frames':len(seen),'sampled_late_previews':previews,'native_dropped_frames':final.dropped_frames,
            'native_rgba_bytes_at_end':final.retained_video_bytes,
            'process_rss_before_open':baseline_rss,'sampled_process_rss_peak':max(observed_rss) if observed_rss else None,'process_rss_after_release':rss(),
            'process_threads_before_open':baseline_threads,'sampled_process_threads_peak_including_sampler':max(observed_threads) if observed_threads else None,
            'process_threads_after_sampler_and_release':threads(),'release_call_seconds':release_call,
            'limits':'Video-only wall-clock anchor model; process sampler adds overhead. Peaks are sampled, not exact. New-process repetition and host isolation required.'}

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('library',type=pathlib.Path);parser.add_argument('fixture',type=pathlib.Path)
    parser.add_argument('--harness-directory',required=True,type=pathlib.Path);parser.add_argument('--decode-threads',type=int,choices=(1,2,4),default=2)
    parser.add_argument('--sample-milliseconds',type=int,default=5);parser.add_argument('--timeout',type=float,default=30)
    args=parser.parse_args();assert 1<=args.sample_milliseconds<=100
    print(json.dumps(measure(args),indent=2))
