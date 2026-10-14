// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text.RegularExpressions;

namespace NativeMediaProbe;

/// <summary>Checks genuine old/new UHD budget acceptance, independent leases and decoded progress.</summary>
internal static partial class BudgetProbe
{
    /// <summary>The exact converted UHD frame size.</summary>
    private const ulong FrameBytes = 3840 * 2160 * 4;

    /// <summary>The deliberately insufficient custom budget.</summary>
    private const ulong CustomBytes = 32 * 1024 * 1024;

    /// <summary>Runs the original budget protocol against one explicitly supplied native revision.</summary>
    /// <param name="native">The actual old or new library.</param>
    /// <param name="options">The explicit fixture, audited default and expected protocol.</param>
    /// <returns>The original output record.</returns>
    internal static object Run(NativeApi native, Options options)
    {
        var mode = options.Required("mode");
        var expect = options.Required("expect");
        var timeout = options.Double("timeout", 15);
        var stallSeconds = options.Double("stall-seconds", 2);
        ProbeSupport.Require(mode is "custom" or "default" && expect is "error" or "stall" or "progress", "Unknown budget mode/expectation.");
        ProbeSupport.Require((mode == "default") == (expect == "progress") && timeout > 0 && stallSeconds > 0, "Budget mode/deadline combination is invalid.");
        var match = DefaultBudgetRegex().Match(File.ReadAllText(options.Value("default-source", "src/RPF.PresentationCore/Media/MediaResourceBudget.cs")));
        ProbeSupport.Require(match.Success, "Default budget constant was not found in audited C# source.");
        var defaultBytes = ulong.Parse(match.Groups[1].Value.Replace("_", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
        ProbeSupport.Require(FrameBytes <= CustomBytes && CustomBytes < FrameBytes * 2, "UHD custom budget does not isolate one converted frame.");
        ProbeSupport.Require(mode != "default" || defaultBytes >= FrameBytes * 3, "Default must support controller/actor overlap plus replacement.");
        var budget = mode == "custom" ? CustomBytes : defaultBytes;
        var handle = native.Create(budget, 2);
        NativeFrame? held = null;
        NativeFrame? current = null;
        try
        {
            native.Open(handle, options.Fixture);
            if (expect == "error")
            {
                return Rejection(native, handle, budget, timeout);
            }

            native.Wait(handle, observed => observed.Kind == 1, timeout);
            held = native.WaitFrame(handle, timeout);
            ProbeSupport.Require(held.Info.Width == 3840 && held.Info.Height == 2160 && held.Info.ByteLength == FrameBytes, "Use the actual 3840x2160 converted fixture.");
            var state = native.State(handle);
            ProbeSupport.Require((state.Flags & 1) != 0 && (state.Flags & 2) == 0, "Use a real video-only UHD fixture.");
            var marker = held.Pixels[..16].ToArray();
            var lastSequence = held.Info.Sequence;
            current = native.Frame(handle);
            ProbeSupport.Require(current is not null && current.Info.Sequence == lastSequence, "Initial independent leases do not identify the same real frame.");
            if (expect == "stall")
            {
                current!.Dispose();
                held.Dispose();
                current = null;
                held = null;
            }

            NativeApi.Success(native.Command(handle, 1, 1), "play");
            var deadline = ProbeSupport.Now + (expect == "stall" ? stallSeconds : (state.Duration / ProbeSupport.TicksPerSecond) + timeout);
            var ended = false;
            var changes = 0;
            ulong peak = 0;
            while (ProbeSupport.Now < deadline)
            {
                var observed = native.Event(handle);
                ProbeSupport.Require(observed is not { Kind: 3 }, observed?.Text ?? "Native error.");
                var snapshot = native.State(handle);
                peak = Math.Max(peak, snapshot.RetainedBytes);
                ProbeSupport.Require(snapshot.RetainedBytes <= budget, "Native retained video exceeded the actual configured budget.");
                if (native.Frame(handle) is { } next)
                {
                    if (next.Info.Sequence != lastSequence)
                    {
                        changes = checked(changes + 1);
                        lastSequence = next.Info.Sequence;
                        current?.Dispose();
                        current = next;
                    }
                    else
                    {
                        next.Dispose();
                    }
                }

                ProbeSupport.Require(held is null || held.Pixels[..16].SequenceEqual(marker), "Independent original pixels were invalidated.");
                if (observed is { Kind: 2 })
                {
                    ended = true;
                    break;
                }

                Thread.Sleep(ProbeSupport.PollMilliseconds);
            }

            if (expect == "stall")
            {
                ProbeSupport.Require(!ended && changes == 0, "Custom one-frame budget no longer exhibits the old stall.");
                ProbeSupport.Require(native.State(handle).Actual == 3, "The old stall must remain accepted Playing.");
            }
            else
            {
                ProbeSupport.Require(ended && changes > 0, "Default traversal must deliver replacements and genuine Ended.");
            }

            return new
            {
                outcome = expect == "stall" ? "old_one_frame_stall" : "default_progress",
                video_bytes = budget, frame_bytes = FrameBytes, replacement_changes = changes,
                retained_video_peak_observed = peak, ended, independent_old_lease_held = expect == "progress",
                limits = "Protocol check only; no throughput claim and byte peak is sampled.",
            };
        }
        finally
        {
            try
            {
                current?.Dispose();
            }
            finally
            {
                try
                {
                    held?.Dispose();
                }
                finally
                {
                    NativeApi.Success(native.Release(handle), "release");
                }
            }
        }
    }

    /// <summary>Requires the real asynchronous insufficient-budget error before Opened or pixels.</summary>
    /// <param name="native">The actual library.</param>
    /// <param name="handle">The actual session.</param>
    /// <param name="budget">The submitted budget.</param>
    /// <param name="timeout">The bounded error deadline.</param>
    /// <returns>The original rejection record.</returns>
    private static object Rejection(NativeApi native, ulong handle, ulong budget, double timeout)
    {
        var deadline = ProbeSupport.Now + timeout;
        while (ProbeSupport.Now < deadline)
        {
            if (native.Event(handle) is { } observed)
            {
                if (observed.Kind == 3)
                {
                    var message = observed.Text;
                    ProbeSupport.Require(message.Contains("at least two converted frames", StringComparison.Ordinal), message);
                    using var rejectedFrame = native.Frame(handle);
                    ProbeSupport.Require(rejectedFrame is null, "Rejected source published pixels.");
                    return new { outcome = "bounded_async_error", video_bytes = budget, message };
                }

                ProbeSupport.Require(observed.Kind != 1, "One-frame budget was accepted instead of failing before preroll.");
            }

            Thread.Sleep(ProbeSupport.PollMilliseconds);
        }

        throw new TimeoutException("Insufficient budget produced neither bounded failure nor opening.");
    }

    /// <summary>Generates the exact original audited default-budget pattern at compile time.</summary>
    /// <returns>The exact original invariant pattern.</returns>
    [GeneratedRegex(@"DefaultVideoBytes\s*=\s*([\d_]+)\s*;")]
    private static partial Regex DefaultBudgetRegex();
}
