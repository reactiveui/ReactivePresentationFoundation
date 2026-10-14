// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace NativeMediaProbe;

/// <summary>Exercises genuine FFmpeg color, transport, ownership, replay, backpressure and native retirement.</summary>
internal static class CorrectnessProbe
{
    /// <summary>Runs all published correctness cases without substituting an audio sink or native implementation.</summary>
    /// <param name="native">The explicitly supplied genuine library.</param>
    /// <param name="options">The fixture directory and explicit audio/delay gate options.</param>
    internal static void Run(NativeApi native, Options options)
    {
        var directory = options.Fixture;
        Colors(native, directory);
        OwnershipAndSeek(native, Path.Combine(directory, "video.mkv"));
        WithSession(native, handle =>
        {
            native.Open(handle, Path.Combine(directory, "video.mkv"), desired: 3);
            native.Wait(handle, observed => observed.Kind == 1);
            native.Wait(handle, observed => observed.Kind == 2);
            ProbeSupport.Require(native.State(handle).Actual == 6, "Actual playback did not reach Ended.");
            NativeApi.Success(native.Command(handle, 1, 1), "replay");
            native.Wait(handle, observed => observed.Kind == 4 && observed.Serial == 1);
            native.Wait(handle, observed => observed.Kind == 2);
        });
        WithSession(native, handle =>
        {
            native.Open(handle, Path.Combine(directory, "long-video.mkv"));
            native.Wait(handle, observed => observed.Kind == 1);
            using (var first = native.WaitFrame(handle))
            {
                ProbeSupport.Require(first.Pixels.Length != 0, "High-rate fixture has no pixels.");
            }

            NativeApi.Success(native.Command(handle, 1, 5, value: 16), "high rate");
            native.Wait(handle, observed => observed.Kind == 4 && observed.Serial == 1);
            NativeApi.Success(native.Command(handle, 2, 1), "high-rate play");
            native.Wait(handle, observed => observed.Kind == 2, 3);
            ProbeSupport.Require(native.State(handle).DroppedFrames != 0, "High-rate decoding did not exercise actual stale-frame drops.");
            using var final = native.WaitFrame(handle);
            ProbeSupport.Require(final.Info.Pts >= 49_000_000, "High-rate drops lost the genuine final frame.");
        });
        WithSession(native, handle =>
        {
            native.Open(handle, Path.Combine(directory, "corrupt.bin"));
            var error = native.Wait(handle, observed => observed.Kind == 3);
            ProbeSupport.Require(error.Status == 7 && error.MessageLength <= NativeApi.MessageCapacity, "Corrupt input lacked bounded asynchronous Failure.");
        });
        var audio = Audio(native, Path.Combine(directory, "audio.wav"), options.Flag("require-audio"));
        WithSession(native, handle =>
        {
            native.Open(handle, Path.Combine(directory, "long-video.mkv"), desired: 3);
            native.Wait(handle, observed => observed.Kind == 1);
            for (var index = 0; index < 50; index++)
            {
                var state = native.State(handle);
                ProbeSupport.Require(state.RetainedBytes <= 16 * 1024 * 1024 && state.PendingCommands <= 16, "Unconsumed native queues exceeded their actual bounded limits.");
                Thread.Sleep(10);
            }
        });
        Retirement(native, Path.Combine(directory, "video.mkv"), audio);
        if (options.Flag("check-late-preview"))
        {
            LatePreviewProcess.Run(native.LibraryPath, Path.Combine(directory, "video.mkv"));
        }
    }

    /// <summary>Checks the exact independently generated straight-alpha and limited-range BT.709 samples.</summary>
    /// <param name="native">The genuine library.</param>
    /// <param name="directory">The generated fixture directory.</param>
    private static void Colors(NativeApi native, string directory)
    {
        byte[][] rgba = [[255, 0, 0, 255], [0, 255, 0, 128], [0, 0, 255, 0], [17, 33, 65, 77]];
        byte[][] limited = [[0, 0, 0, 255], [255, 255, 255, 255], [255, 0, 0, 255], [0, 255, 0, 255]];
        CheckColor(native, Path.Combine(directory, "rgba.mkv"), rgba, 0);
        CheckColor(native, Path.Combine(directory, "limited709.mkv"), limited, 3);
    }

    /// <summary>Reads real decoder output samples at the original stripe coordinates.</summary>
    /// <param name="native">The real native API.</param>
    /// <param name="path">The fixture.</param>
    /// <param name="expected">The independent expected RGBA samples.</param>
    /// <param name="tolerance">The original exact or conversion tolerance.</param>
    private static void CheckColor(NativeApi native, string path, byte[][] expected, int tolerance) => WithSession(native, handle =>
    {
        native.Open(handle, path);
        native.Wait(handle, observed => observed.Kind == 1);
        using var frame = native.WaitFrame(handle);
        ProbeSupport.Require(frame.Info.Width == 64 && frame.Info.Height == 16, "Known-color fixture dimensions differ.");
        for (var stripe = 0; stripe < expected.Length; stripe++)
        {
            var offset = checked((int)((8 * frame.Info.Stride) + (ulong)((stripe * 16 + 8) * 4)));
            for (var channel = 0; channel < 4; channel++)
            {
                ProbeSupport.Require(Math.Abs(frame.Pixels[offset + channel] - expected[stripe][channel]) <= tolerance, $"Known-color sample differs: {Path.GetFileName(path)}, stripe {stripe}, channel {channel}.");
            }
        }
    });

    /// <summary>Preserves owner-thread/stale generation checks, overlapping seeks and session-independent native pixels.</summary>
    /// <param name="native">The actual library.</param>
    /// <param name="path">The actual video-only transport fixture.</param>
    private static void OwnershipAndSeek(NativeApi native, string path)
    {
        var handle = native.Create();
        var released = false;
        NativeFrame? first = null;
        try
        {
            ProbeSupport.Require(native.Command(handle, 1, 4, position: -1) == 3, "Negative seek did not return Invalid.");
            uint wrongThread = uint.MaxValue;
            var thread = new Thread(() => wrongThread = native.StateStatus(handle)) { IsBackground = true };
            thread.Start();
            ProbeSupport.Require(thread.Join(TimeSpan.FromSeconds(4)), "Wrong-thread probe did not finish.");
            ProbeSupport.Require(wrongThread == 5, "Native owner-thread state call was not rejected on another OS thread.");
            native.Open(handle, path);
            native.Wait(handle, observed => observed.Kind == 1);
            var state = native.State(handle);
            ProbeSupport.Require(state.Width == 96 && state.Height == 64 && (state.Flags & 1) != 0 && (state.Flags & 2) == 0, "Transport fixture is not the expected real video-only input.");
            first = native.WaitFrame(handle);
            ProbeSupport.Require(first.Info.PixelFormat == 1 && first.Info.Stride == first.Info.Width * 4 && first.Info.ByteLength == first.Info.Stride * first.Info.Height, "Decoded frame is not exact packed straight RGBA.");
            var oldBytes = first.Pixels.ToArray();
            ProbeSupport.Require(first.Pixels.IndexOfAnyExcept((byte)0) >= 0, "Decoded image contains no nonzero bytes.");
            NativeApi.Success(native.Command(handle, 1, 1), "play");
            Thread.Sleep(150);
            NativeApi.Success(native.Command(handle, 2, 2), "pause");
            Thread.Sleep(40);
            var paused = native.State(handle).Position;
            Thread.Sleep(80);
            ProbeSupport.Require(Math.Abs(native.State(handle).Position - paused) < 10_000, "Paused native clock continued advancing.");
            NativeApi.Success(native.Command(handle, 3, 4, position: 7_500_000), "seek");
            native.Wait(handle, observed => observed.Kind == 4 && observed.Serial == 3);
            using (var sought = native.WaitFrame(handle))
            {
                ProbeSupport.Require(sought.Info.Pts <= 7_500_000 + sought.Info.Duration && sought.Info.Pts + sought.Info.Duration > 7_500_000, "Seek preroll frame does not bracket the actual requested timestamp.");
            }

            ulong serial = 4;
            for (var index = 0; index < 32; index++)
            {
                ProbeSupport.Require(native.Command(handle, serial, 4, position: (index % 8) * 100_000) is 0 or 2, "Overlapping seek returned neither accepted nor Busy.");
                serial = checked(serial + 1);
            }

            var deadline = ProbeSupport.Now + 4;
            uint status;
            while ((status = native.Command(handle, serial, 4, position: 5_000_000)) == 2)
            {
                ProbeSupport.Require(ProbeSupport.Now < deadline, "Final overlapping seek remained Busy beyond four seconds.");
                Thread.Sleep(ProbeSupport.PollMilliseconds);
            }

            NativeApi.Success(status, "final overlapping seek");
            native.Wait(handle, observed => observed.Kind == 4 && observed.Serial == serial);
            native.Open(handle, path, generation: 2);
            native.Wait(handle, observed => observed.Kind == 1 && observed.Generation == 2);
            ProbeSupport.Require(native.Command(handle, serial + 1, 1, generation: 1) == 4, "Old source generation did not return Stale.");
            ProbeSupport.Require(first.Pixels.SequenceEqual(oldBytes), "Replacement invalidated independent old bytes.");
            NativeApi.Success(native.Release(handle), "release held-frame session");
            released = true;
            ProbeSupport.Require(first.Pixels.SequenceEqual(oldBytes), "Session release invalidated independent old bytes.");
            ProbeSupport.Require(native.ReleaseFrame(handle + 1, first.Info.Lease) == 4, "Foreign session released another owner's lease.");
            first.Dispose();
            ProbeSupport.Require(native.ReleaseFrame(handle, first.Info.Lease) == 4, "Duplicate frame release did not return Stale.");
        }
        finally
        {
            try
            {
                first?.Dispose();
            }
            finally
            {
                if (!released)
                {
                    NativeApi.Success(native.Release(handle), "release");
                }
            }
        }
    }

    /// <summary>Exercises the actual audio device or reports its genuine asynchronous absence.</summary>
    /// <param name="native">The actual native API.</param>
    /// <param name="path">The generated PCM fixture.</param>
    /// <param name="required">Whether device absence fails this separate gate.</param>
    /// <returns>The original honest device result.</returns>
    private static string Audio(NativeApi native, string path, bool required)
    {
        var result = "unavailable";
        WithSession(native, handle =>
        {
            native.Open(handle, path, desired: 3);
            var observed = native.Wait(handle, item => item.Kind is 1 or 3);
            if (observed.Kind == 1)
            {
                ProbeSupport.Require((native.State(handle).Flags & 16) != 0, "Opened audio did not report an actual device.");
                native.Wait(handle, item => item.Kind == 2, 5);
                result = "actual device stream exercised; audibility/loopback unverified";
                return;
            }

            ProbeSupport.Require(!required, observed.Text);
        });
        return result;
    }

    /// <summary>Races real FFmpeg startup against cross-thread cancel/release and observes bounded native retirement.</summary>
    /// <param name="native">The actual native API.</param>
    /// <param name="path">The genuine FFmpeg video.</param>
    /// <param name="audio">The actual device result.</param>
    private static void Retirement(NativeApi native, string path, string audio)
    {
        Thread.Sleep(150);
        var baselineThreads = ProbeSupport.Threads();
        var baselineRss = ProbeSupport.Rss();
        var maximum = 0.0;
        for (var index = 0; index < 100; index++)
        {
            var handle = native.Create();
            native.Open(handle, path);
            var start = ProbeSupport.Now;
            uint cancel = uint.MaxValue;
            uint release = uint.MaxValue;
            var thread = new Thread(() =>
            {
                cancel = native.Cancel(handle);
                release = native.Release(handle);
            }) { IsBackground = true };
            thread.Start();
            ProbeSupport.Require(thread.Join(TimeSpan.FromMilliseconds(500)), "Cross-thread cancel/release exceeded 0.5 seconds.");
            ProbeSupport.Require(cancel == 0 && release == 0, "Cross-thread cancel/release failed.");
            maximum = Math.Max(maximum, ProbeSupport.Now - start);
        }

        var deadline = ProbeSupport.Now + 3;
        while (ProbeSupport.Threads() is { } threads && baselineThreads is { } baseline && threads > baseline && ProbeSupport.Now < deadline)
        {
            Thread.Sleep(10);
        }

        var finalThreads = ProbeSupport.Threads();
        var finalRss = ProbeSupport.Rss();
        ProbeSupport.Require(baselineThreads is null || finalThreads <= baselineThreads, "Native startup race threads did not retire to the measured baseline.");
        ProbeSupport.Require(baselineRss is null || finalRss - baselineRss < 64 * 1024 * 1024, "Native startup race RSS growth exceeded 64 MiB.");
        ProbeSupport.Write(new { audio, cancel_release_max_seconds = maximum, native_threads_baseline = baselineThreads, native_threads_final = finalThreads, rss_delta_bytes = finalRss - baselineRss });
    }

    /// <summary>Runs the actual test-instrumentation delay hook while keeping genuine FFmpeg decoding and pixel checks.</summary>
    /// <param name="native">The explicitly instrumented native library.</param>
    /// <param name="path">The real fixture.</param>
    internal static void LatePreview(NativeApi native, string path)
    {
        LatePreviewProcess.VerifyNativeHook();
        WithSession(native, handle =>
        {
            var samples = new List<(long Pts, uint Crc, double Time)>();
            var sequences = new HashSet<ulong>();
            native.Open(handle, path, desired: 3);
            native.Wait(handle, observed => observed.Kind == 1);
            var ended = false;
            var deadline = ProbeSupport.Now + 8;
            while (ProbeSupport.Now < deadline)
            {
                var observed = native.Event(handle);
                ProbeSupport.Require(observed is not { Kind: 3 }, observed?.Text ?? "Native error.");
                using (var frame = native.Frame(handle))
                {
                    if (frame is not null)
                    {
                        var state = native.State(handle);
                        ProbeSupport.Require(state.Position >= frame.Info.Pts, "Presented preview is ahead of the native clock.");
                        if ((frame.Info.ColorFlags & 2) != 0 && sequences.Add(frame.Info.Sequence))
                        {
                            ProbeSupport.Require(frame.Info.Pts + frame.Info.Duration < state.Position, "Late preview is not genuinely behind playback.");
                            samples.Add((frame.Info.Pts, ProbeSupport.Crc32(frame.Pixels), ProbeSupport.Now));
                        }
                    }
                }

                if (observed is { Kind: 2 })
                {
                    ended = true;
                    break;
                }

                Thread.Sleep(4);
            }

            ProbeSupport.Require(ended && samples.Count >= 3, $"Slow real decoder did not drain with at least three late previews: ended={ended}, late_preview_count={samples.Count}.");
            var checksums = new HashSet<uint>();
            foreach (var sample in samples)
            {
                _ = checksums.Add(sample.Crc);
            }

            ProbeSupport.Require(checksums.Count >= 2, "Late preview pixels did not visibly change.");
            for (var index = 1; index < samples.Count; index++)
            {
                ProbeSupport.Require(samples[index - 1].Pts < samples[index].Pts, "Late preview timestamps did not advance.");
                ProbeSupport.Require(samples[index].Time - samples[index - 1].Time < 1, "Visible preview froze during persistent lag.");
            }

            using var final = native.WaitFrame(handle);
            ProbeSupport.Require(final.Info.Pts >= 10_000_000 && native.State(handle).DroppedFrames != 0, "Persistent lag lost final frame or did not exercise drops.");
            ProbeSupport.Write(new { persistent_lag_previews = samples.Count, persistent_lag_unique_pixel_checksums = checksums.Count });
        });
    }

    /// <summary>Releases the real session after each independent case; the process keeps its native module loaded.</summary>
    /// <param name="native">The native API.</param>
    /// <param name="action">The genuine fixture case.</param>
    private static void WithSession(NativeApi native, Action<ulong> action)
    {
        var handle = native.Create();
        try
        {
            action(handle);
        }
        finally
        {
            NativeApi.Success(native.Release(handle), "release");
        }
    }
}
