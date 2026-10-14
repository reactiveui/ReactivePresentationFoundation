// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace NativeMediaProbe;

/// <summary>Measures one genuine video-only traversal with the historical protocol and honest managed-tool overhead.</summary>
internal static class TraversalProbe
{
    /// <summary>Runs one actual fixture in this fresh CLI process.</summary>
    /// <param name="native">The supplied actual library.</param>
    /// <param name="options">The actual fixture and sample/decode/deadline settings.</param>
    /// <returns>The historical traversal output field protocol.</returns>
    internal static object Run(NativeApi native, Options options)
    {
        var decodeThreads = options.Int("decode-threads", 2);
        var sampling = options.Int("sample-milliseconds", 5);
        var timeout = options.Double("timeout", 30);
        ProbeSupport.Require(decodeThreads is 1 or 2 or 4 && sampling is >= 1 and <= 100 && timeout > 0, "Traversal decode/sample/deadline options are invalid.");
        var baselineRss = ProbeSupport.Rss();
        var baselineThreads = ProbeSupport.Threads();
        using var sampler = new ProcessSampler(sampling);
        var opened = ProbeSupport.Now;
        NativeSessionOwner? owner = null;
        double? accepted = null;
        double? playing = null;
        double? ended = null;
        var wallLower = new List<double>();
        var wallUpper = new List<double>();
        var snapshots = new List<double>();
        var seen = new HashSet<ulong>();
        var previews = 0;
        var preroll = 0.0;
        var traversalCpu = 0.0;
        var releaseSeconds = 0.0;
        StatePacket final = default;
        try
        {
            owner = new(native, 160 * 1024 * 1024, checked((uint)decodeThreads));
            var handle = owner.Handle;
            native.Open(handle, options.Fixture);
            native.Wait(handle, observed => observed.Kind == 1, 30);
            using (var first = native.WaitFrame(handle, 30))
            {
                ProbeSupport.Require(first.Info.ByteLength != 0, "Preroll frame was empty.");
            }

            var initial = native.State(handle);
            ProbeSupport.Require((initial.Flags & 1) != 0 && (initial.Flags & 2) == 0, "Traversal supports only real video-only fixtures.");
            preroll = ProbeSupport.Now - opened;
            var initialCpu = ProbeSupport.Cpu;
            accepted = ProbeSupport.Now;
            NativeApi.Success(native.Command(handle, 1, 1), "play");
            var deadline = accepted.Value + timeout;
            while (ProbeSupport.Now < deadline)
            {
                var observed = native.Event(handle);
                ProbeSupport.Require(observed is not { Kind: 3 }, observed?.Text ?? "Native error.");
                var before = native.State(handle);
                if (playing is null && before.Actual == 3 && before.AcceptedSerial >= 1)
                {
                    playing = ProbeSupport.Now;
                }

                using (var frame = native.Frame(handle))
                {
                    if (frame is not null)
                    {
                        var acquisition = ProbeSupport.Now;
                        var after = native.State(handle);
                        if (seen.Add(frame.Info.Sequence))
                        {
                            if ((frame.Info.ColorFlags & 2) != 0)
                            {
                                previews = checked(previews + 1);
                            }

                            ProbeSupport.Require(after.Position >= frame.Info.Pts, "Native frame/state publication invariant failed.");
                            snapshots.Add(Math.Max(0, after.Position - frame.Info.Pts) / ProbeSupport.TicksPerSecond);
                            if (playing is { } anchor)
                            {
                                var pts = frame.Info.Pts / ProbeSupport.TicksPerSecond;
                                var position = initial.Position / ProbeSupport.TicksPerSecond;
                                wallLower.Add(Math.Max(0, position + acquisition - anchor - pts));
                                wallUpper.Add(Math.Max(0, position + acquisition - accepted.Value - pts));
                            }
                        }
                    }
                }

                if (observed is { Kind: 2 })
                {
                    ended = ProbeSupport.Now;
                    break;
                }

                Thread.Sleep(ProbeSupport.PollMilliseconds);
            }

            ProbeSupport.Require(ended is not null && playing is not null, "Traversal did not finish with actual accepted Playing and Ended.");
            traversalCpu = ProbeSupport.Cpu - initialCpu;
            final = native.State(handle);
            var releaseStart = ProbeSupport.Now;
            owner.Dispose();
            releaseSeconds = ProbeSupport.Now - releaseStart;
            var retirementDeadline = ProbeSupport.Now + 3;
            while (ProbeSupport.Threads() is { } threads && baselineThreads is { } baseline && threads > baseline + 1 && ProbeSupport.Now < retirementDeadline)
            {
                Thread.Sleep(5);
            }
        }
        finally
        {
            try
            {
                owner?.Dispose();
            }
            finally
            {
                sampler.Dispose();
            }
        }

        return new
        {
            fixture = Path.GetFileName(options.Fixture), decode_threads_per_player = decodeThreads, players = 1,
            sampling_interval_milliseconds = sampling, sampler_thread_count = 1,
            open_preroll_seconds_excluded_from_traversal = preroll,
            play_submission_to_ended_event_seconds = ended!.Value - accepted!.Value,
            observed_accepted_playing_to_ended_event_seconds = ended.Value - playing!.Value,
            play_anchor_uncertainty_seconds = playing.Value - accepted.Value,
            traversal_process_cpu_seconds_including_sampler = traversalCpu,
            sampled_frame_age_wall_anchor_lower_seconds = ProbeSupport.Distribution(wallLower),
            sampled_frame_age_wall_anchor_upper_seconds = ProbeSupport.Distribution(wallUpper),
            sampled_frame_age_published_state_seconds = ProbeSupport.Distribution(snapshots),
            sampled_distinct_frames = seen.Count, sampled_late_previews = previews, native_dropped_frames = final.DroppedFrames,
            native_rgba_bytes_at_end = final.RetainedBytes, process_rss_before_open = baselineRss,
            sampled_process_rss_peak = sampler.PeakRss, process_rss_after_release = ProbeSupport.Rss(),
            process_threads_before_open = baselineThreads, sampled_process_threads_peak_including_sampler = sampler.PeakThreads,
            process_threads_after_sampler_and_release = ProbeSupport.Threads(), release_call_seconds = releaseSeconds,
            limits = "Video-only wall-clock anchor model; managed CLI/CLR and one process sampler add overhead. Peaks are sampled, not exact. New-process repetition and host isolation required.",
        };
    }
}

/// <summary>Samples real process observations on exactly one explicit background sampler thread.</summary>
internal sealed class ProcessSampler : IDisposable
{
    /// <summary>The shutdown signal.</summary>
    private readonly ManualResetEventSlim _stop = new(false);

    /// <summary>The one explicit sampler thread.</summary>
    private readonly Thread _thread;

    /// <summary>The first genuine sample failure, observed after join.</summary>
    private Exception? _failure;

    /// <summary>Whether this sampler has joined.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="ProcessSampler"/> class.</summary>
    /// <param name="milliseconds">The actual wait interval.</param>
    internal ProcessSampler(int milliseconds)
    {
        _thread = new Thread(() =>
        {
            try
            {
                while (!_stop.Wait(milliseconds))
                {
                    var rss = ProbeSupport.Rss();
                    var threads = ProbeSupport.Threads();
                    if (rss is { } observedRss)
                    {
                        PeakRss = Math.Max(PeakRss ?? observedRss, observedRss);
                    }

                    if (threads is { } observedThreads)
                    {
                        PeakThreads = Math.Max(PeakThreads ?? observedThreads, observedThreads);
                    }
                }
            }
            catch (Exception error)
            {
                _failure = error;
            }
        }) { IsBackground = true, Name = "rpf-evidence-sampler" };
        _thread.Start();
    }

    /// <summary>Gets the real sampled peak RSS after join.</summary>
    internal long? PeakRss { get; private set; }

    /// <summary>Gets the real sampled whole-process peak thread count after join.</summary>
    internal int? PeakThreads { get; private set; }

    /// <summary>Signals and joins within the original one-second sampler deadline.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _stop.Set();
        ProbeSupport.Require(_thread.Join(TimeSpan.FromSeconds(1)), "Process sampler did not finish within one second.");
        _disposed = true;
        _stop.Dispose();
        if (_failure is { } failure)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}

/// <summary>Owns one genuine native session until its real release succeeds.</summary>
internal sealed class NativeSessionOwner : IDisposable
{
    /// <summary>The real native library owner.</summary>
    private readonly NativeApi _native;

    /// <summary>Whether native session release has completed successfully.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="NativeSessionOwner"/> class.</summary>
    /// <param name="native">The actual native library.</param>
    /// <param name="bytes">The unchanged real video budget.</param>
    /// <param name="decodeThreads">The unchanged decoder setting.</param>
    internal NativeSessionOwner(NativeApi native, ulong bytes, uint decodeThreads)
    {
        _native = native;
        Handle = native.Create(bytes, decodeThreads);
    }

    /// <summary>Gets the nonzero genuine native handle returned by create.</summary>
    internal ulong Handle { get; }

    /// <summary>Signals real native release once, preserving retry cleanup if release itself fails.</summary>
    public void Dispose()
    {
        if (_released)
        {
            return;
        }

        NativeApi.Success(_native.Release(Handle), "release");
        _released = true;
    }
}
