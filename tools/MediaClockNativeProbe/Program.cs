// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Text.Json;
using RPF.Media;
using RPF.Media.Rust;
using System.Windows.Threading;

namespace MediaClockNativeProbe;

/// <summary>Runs bounded public clock/player operations against the actual optional Rust provider.</summary>
internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        ProbeReceipt? receipt = null;
        ProbeOptions? options = null;
        ExceptionDispatchInfo? failure = null;
        try
        {
            options = ProbeOptions.Parse(args);
            receipt = new(options);
            await Run(options, receipt).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }

        if (receipt is not null && options is not null)
        {
            receipt.Status = failure is null ? "passed" : "failed";
            receipt.Failure = failure?.SourceException.ToString();
            try
            {
                var directory = Path.GetDirectoryName(options.Output);
                if (!string.IsNullOrEmpty(directory))
                {
                    _ = Directory.CreateDirectory(directory);
                }

                await File.WriteAllTextAsync(options.Output, JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true })).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }
        }

        if (failure is null)
        {
            return 0;
        }

        Console.Error.WriteLine(failure.SourceException);
        return 1;
    }

    private static async Task Run(ProbeOptions options, ProbeReceipt receipt)
    {
        var previous = MediaServices.Provider;
        if (previous is not null)
        {
            throw new InvalidOperationException("Run this probe in a fresh process with no caller-owned provider registration.");
        }

        var provider = new RustMediaProvider();
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var scenario = new NativeScenario(options, receipt, provider, dispatcher);
        ExceptionDispatchInfo? failure = null;
        try
        {
            MediaServices.Provider = provider;
            scenario.Execute();
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            scenario.CleanupOwner(ref failure);
            MediaServices.Provider = previous;
        }

        try
        {
            await provider.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(ProbeOptions.TimeoutSeconds)).ConfigureAwait(false);
            receipt.ActorThreadsAfterDispose = provider.ActiveNativeClientThreads;
            ProbeChecks.Require(receipt.ActorThreadsAfterDispose == 0, "The actual native-client actor did not retire.");
            scenario.CheckRetainedPixelsAfterActorDispose();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            scenario.ReleaseRetainedFrame(ref failure);
        }

        try
        {
            await WaitForNativeWorkers(receipt).ConfigureAwait(false);
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }

        failure?.Throw();
    }

    private static async Task WaitForNativeWorkers(ProbeReceipt receipt)
    {
        if (receipt.DecoderThreadsBefore is not { } before)
        {
            receipt.NativeWorkerRetirement = "Not observed: Linux /proc task names unavailable.";
            return;
        }

        var deadline = Environment.TickCount64 + (ProbeOptions.TimeoutSeconds * 1000L);
        while (ProbeChecks.DecoderThreads() != before)
        {
            if (Environment.TickCount64 >= deadline)
            {
                throw new TimeoutException("Actual named native decoder workers did not return to the pre-open count.");
            }

            await Task.Delay(ProbeOptions.PollMilliseconds).ConfigureAwait(false);
        }

        receipt.DecoderThreadsAfter = ProbeChecks.DecoderThreads();
        receipt.NativeWorkerRetirement = "Actual Linux rpf-media-decode task count returned to the pre-open count.";
    }
}

