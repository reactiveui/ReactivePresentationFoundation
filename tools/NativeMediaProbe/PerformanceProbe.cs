// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace NativeMediaProbe;

/// <summary>Preserves the older whole-scenario native performance workload and its descriptive output protocol.</summary>
internal static class PerformanceProbe
{
    /// <summary>Runs the selected codec/resolution cases sequentially, exactly as the historical perf helper did.</summary>
    /// <param name="native">The actual supplied library.</param>
    /// <param name="options">The fixture/player/decode/codec settings.</param>
    /// <returns>The original array of scenario records.</returns>
    internal static object Run(NativeApi native, Options options)
    {
        var players = options.Int("players", 1);
        var decoderThreads = options.Int("decode-threads", 1);
        var codec = options.Value("codec", "both");
        ProbeSupport.Require(players is >= 1 and <= 8 && decoderThreads is >= 1 and <= 4 && codec is "ffv1" or "h264" or "both", "Invalid perf player/decode/codec selection.");
        string[] extensions = codec == "both" ? ["mkv", "mp4"] : codec == "ffv1" ? ["mkv"] : ["mp4"];
        string[] geometries = ["1280x720", "1920x1080", "3840x2160"];
        var results = new List<object>();
        foreach (var extension in extensions)
        {
            foreach (var geometry in geometries)
            {
                results.Add(Scenario(native, Path.Combine(options.Fixture, $"{geometry}.{extension}"), players, checked((uint)decoderThreads)));
            }
        }

        return results;
    }

    /// <summary>Measures actual open/seeks/stop/play/end/retirement rather than a manufactured throughput target.</summary>
    /// <param name="native">The actual native library.</param>
    /// <param name="path">The actual fixture.</param>
    /// <param name="players">The independent session count.</param>
    /// <param name="decodeThreads">The actual per-session decoder setting.</param>
    /// <returns>The historical scenario record.</returns>
    private static object Scenario(NativeApi native, string path, int players, uint decodeThreads)
    {
        var handles = new List<ulong>();
        var opened = new List<double>();
        var seeks = new List<double>();
        var lower = new List<double>();
        var upper = new List<double>();
        var spans = new List<double>();
        ulong peakBytes = 0;
        var peakRss = ProbeSupport.Rss();
        var initialThreads = ProbeSupport.Threads();
        var initialRss = ProbeSupport.Rss();
        var initialCpu = ProbeSupport.Cpu;
        var wall = ProbeSupport.Now;
        var sequence = new Dictionary<ulong, ulong>();
        var seen = 0;
        var previews = 0;
        var snapshots = new List<StatePacket>();
        try
        {
            for (var index = 0; index < players; index++)
            {
                var handle = native.Create(160 * 1024 * 1024, decodeThreads);
                handles.Add(handle);
                var start = ProbeSupport.Now;
                native.Open(handle, path);
                native.Wait(handle, observed => observed.Kind == 1, 15);
                using (var first = native.WaitFrame(handle, 15))
                {
                    ProbeSupport.Require(first.Info.ByteLength != 0, "Perf preroll image was empty.");
                }

                opened.Add(ProbeSupport.Now - start);
            }

            foreach (var handle in handles)
            {
                long[] targets = [20_000_000, 5_000_000, 15_000_000];
                for (var index = 0; index < targets.Length; index++)
                {
                    var serial = checked((ulong)index + 1);
                    var start = ProbeSupport.Now;
                    NativeApi.Success(native.Command(handle, serial, 4, position: targets[index]), "perf seek");
                    native.Wait(handle, observed => observed.Kind == 4 && observed.Serial == serial, 15);
                    seeks.Add(ProbeSupport.Now - start);
                }

                NativeApi.Success(native.Command(handle, 4, 3), "stop");
                native.Wait(handle, observed => observed.Kind == 4 && observed.Serial == 4, 15);
                NativeApi.Success(native.Command(handle, 5, 1), "play");
            }

            var ended = new HashSet<ulong>();
            var deadline = ProbeSupport.Now + 30;
            while (ended.Count < handles.Count && ProbeSupport.Now < deadline)
            {
                foreach (var handle in handles)
                {
                    var observed = native.Event(handle);
                    if (observed is { Kind: 2 })
                    {
                        _ = ended.Add(handle);
                    }

                    ProbeSupport.Require(observed is not { Kind: 3 }, observed?.Text ?? "Native error.");
                    var before = native.State(handle);
                    peakBytes = Math.Max(peakBytes, before.RetainedBytes);
                    using var frame = native.Frame(handle);
                    if (frame is null)
                    {
                        continue;
                    }

                    var after = native.State(handle);
                    if (sequence.TryGetValue(handle, out var previous) && previous == frame.Info.Sequence)
                    {
                        continue;
                    }

                    seen = checked(seen + 1);
                    sequence[handle] = frame.Info.Sequence;
                    if ((frame.Info.ColorFlags & 2) != 0)
                    {
                        previews = checked(previews + 1);
                    }

                    ProbeSupport.Require(after.Position >= before.Position && after.Position >= frame.Info.Pts, "Native clock/acquisition bracket is invalid.");
                    lower.Add(Math.Max(0, before.Position - frame.Info.Pts) / ProbeSupport.TicksPerSecond);
                    upper.Add((after.Position - frame.Info.Pts) / ProbeSupport.TicksPerSecond);
                    spans.Add((after.Position - before.Position) / ProbeSupport.TicksPerSecond);
                }

                if (ProbeSupport.Rss() is { } rss)
                {
                    peakRss = Math.Max(peakRss ?? rss, rss);
                }

                Thread.Sleep(4);
            }

            ProbeSupport.Require(ended.Count == handles.Count, "Native traversal did not finish within 30 seconds.");
            foreach (var handle in handles)
            {
                snapshots.Add(native.State(handle));
            }
        }
        finally
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
            foreach (var handle in handles)
            {
                try
                {
                    NativeApi.Success(native.Release(handle), "release");
                }
                catch (Exception error)
                {
                    failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
                }
            }

            failure?.Throw();
        }

        Thread.Sleep(100);
        ulong drops = 0;
        foreach (var snapshot in snapshots)
        {
            drops = checked(drops + snapshot.DroppedFrames);
        }

        return new
        {
            fixture = Path.GetFileName(path), players, decode_threads_per_player = decodeThreads,
            open_first_frame_seconds = ProbeSupport.Distribution(opened, true), seek_preroll_seconds = ProbeSupport.Distribution(seeks, true),
            sampled_presented_frame_age_lower_seconds = ProbeSupport.Distribution(lower, true), sampled_presented_frame_age_upper_seconds = ProbeSupport.Distribution(upper, true),
            sample_clock_bracket_width_seconds = ProbeSupport.Distribution(spans, true), sampled_distinct_frames = seen, sampled_late_previews = previews, dropped_frames = drops,
            native_peak_retained_rgba_bytes_per_player = peakBytes, process_rss_initial = initialRss, process_rss_peak = peakRss, process_rss_after_release = ProbeSupport.Rss(),
            process_cpu_seconds = ProbeSupport.Cpu - initialCpu, wall_seconds = ProbeSupport.Now - wall,
            process_threads_initial = initialThreads, process_threads_after_release = ProbeSupport.Threads(),
        };
    }
}
