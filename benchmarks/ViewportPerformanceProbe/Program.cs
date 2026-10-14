// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Threading;
using RPF.Presentation;
using RPF.Viewport.Rust;

namespace ViewportPerformanceProbe;

/// <summary>Measures one bounded workload in a fresh process against actual optional adapter/native binaries.</summary>
internal static partial class Program
{
    /// <summary>The finite native completion deadline in milliseconds.</summary>
    private const int TimeoutMilliseconds = 15_000;

    /// <summary>The polling interval used by real owner-thread completion waits.</summary>
    private const int PollMilliseconds = 1;

    /// <summary>The number of changing-frame warmup operations.</summary>
    private const int WarmupFrames = 4;

    /// <summary>The number of unchanged-operation warmup calls.</summary>
    private const int WarmupUnchangedOperations = 64;

    /// <summary>The shared result options, initialized outside all measured intervals.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>Runs one bounded real-provider workload and emits its observations.</summary>
    /// <param name="args">Workload, iteration count, idle milliseconds and case label, or --compare with explicit comparison flags.</param>
    /// <returns>Zero only after actual image validation and complete provider retirement.</returns>
    [SuppressMessage(
        "Style",
        "SST1449",
        Justification = "This standalone measurement tool emits actual measured results and explicit failures to its caller.")]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 0 && string.Equals(args[0], "--compare", StringComparison.Ordinal))
            {
                var comparison = ComparisonRunner.Run(args[1..]).GetAwaiter().GetResult();
                Console.WriteLine(JsonSerializer.Serialize(comparison, JsonOptions));
                return 0;
            }

            const int ArgumentCount = 4;
            if (args.Length != ArgumentCount)
            {
                throw new ArgumentException("Expected workload, iterations, idle milliseconds and case label.");
            }

            const int MaximumIterations = 100_000;
            const int MaximumIdleMilliseconds = 2_000;
            var workload = Enum.Parse<ProbeWorkload>(args[0], ignoreCase: true);
            var iterations = int.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture);
            var idleMilliseconds = int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture);
            if (!Enum.IsDefined(workload) || iterations is <= 0 or > MaximumIterations || idleMilliseconds is <= 0 or > MaximumIdleMilliseconds)
            {
                throw new ArgumentOutOfRangeException(nameof(args));
            }

            var report = Run(workload, iterations, idleMilliseconds, args[3]);
            Console.WriteLine(JsonSerializer.Serialize(report, JsonOptions));
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Measures one workload after real native startup and warmup, then drains native ownership.</summary>
    /// <param name="workload">The selected independent workload.</param>
    /// <param name="iterations">The bounded operation count.</param>
    /// <param name="idleMilliseconds">The bounded idle observation interval.</param>
    /// <param name="label">The external binary-set label.</param>
    /// <returns>Observed measurements and actual counter validation.</returns>
    private static object Run(ProbeWorkload workload, int iterations, int idleMilliseconds, string label)
    {
        var nativeName = NativeName();
        var adapterPath = typeof(RustViewportProvider).Assembly.Location;
        var nativePath = Path.Combine(Path.GetDirectoryName(adapterPath)!, nativeName);
        var adapterSha256 = HashFile(adapterPath);
        var nativeSha256 = HashFile(nativePath);
        var nativeModule = NativeLibrary.Load(nativePath);
        try
        {
            return RunLoaded(workload, iterations, idleMilliseconds, label, adapterSha256, nativeSha256);
        }
        finally
        {
            NativeLibrary.Free(nativeModule);
        }
    }

    /// <summary>Selects the actual platform's standard first-party native filename.</summary>
    /// <returns>The standard native name beside the adapter assembly.</returns>
    private static string NativeName()
    {
        if (OperatingSystem.IsWindows())
        {
            return "rpf_viewport_native.dll";
        }

        return OperatingSystem.IsMacOS() ? "librpf_viewport_native.dylib" : "librpf_viewport_native.so";
    }

    /// <summary>Measures through the actual provider after the exact supplied native module loads successfully.</summary>
    /// <param name="workload">The selected independent workload.</param>
    /// <param name="iterations">The bounded operation count.</param>
    /// <param name="idleMilliseconds">The bounded idle observation interval.</param>
    /// <param name="label">The external binary-set label.</param>
    /// <param name="adapterSha256">The hash of the actual referenced adapter.</param>
    /// <param name="nativeSha256">The hash of the successfully loaded native module file.</param>
    /// <returns>Actual observations only after provider retirement completes.</returns>
    private static object RunLoaded(
        ProbeWorkload workload,
        int iterations,
        int idleMilliseconds,
        string label,
        string adapterSha256,
        string nativeSha256)
    {
        const uint CpuDeviceKind = 4;
        using var provider = new RustViewportProvider();
        var scene = new ProbeScene(workload == ProbeWorkload.GeometryBuffers);
        IViewportFrameLease current = Acquire(provider, scene.Source, 0);
        object report;
        try
        {
            RequireOriginalPixel(current);
            Warmup(provider, scene, workload, ref current);
            WaitUntil(() => provider.Statistics.RenderedFrames != 0);
            const int ExpectedInstances = 2;
            var initial = scene.Source.Prepare(1, 1)!;
            if (initial.Meshes.Length != 1 || initial.Instances.Length != ExpectedInstances)
            {
                throw new InvalidOperationException("The workload must use two actual instances of one shared mesh.");
            }

            var before = provider.Statistics;
            var metrics = Measure(provider, scene, workload, iterations, idleMilliseconds, initial, ref current);
            WaitUntil(() => provider.Statistics.RenderedFrames >= before.RenderedFrames + metrics.CompletedImages);
            var after = provider.Statistics;
            ValidateCounters(workload, before, after, metrics.CompletedImages);
            using var process = Process.GetCurrentProcess();
            process.Refresh();
            report = new
            {
                Schema = "rpf-viewport-provider-microprobe-v1", Label = label, Workload = workload.ToString(), Iterations = iterations,
                ImageDimension = ProbeScene.Dimension, WarmupOperations = WarmupCount(workload),
                OwnerManagedThreadId = Environment.CurrentManagedThreadId, OwnerManagedThreadCount = 1,
                AdapterSha256 = adapterSha256, NativeSha256 = nativeSha256, Runtime = RuntimeInformation.FrameworkDescription,
                after.Backend, after.DeviceKind, SoftwareDevice = after.DeviceKind == CpuDeviceKind,
                BackendLabel = after.DeviceKind == CpuDeviceKind ? "native-reported CPU/software device" : "native-reported non-CPU device",
                Measurements = metrics, NativeBefore = before, NativeAfter = after,
                MeshUploadBytesDelta = after.MeshUploadBytes - before.MeshUploadBytes,
                RenderedFramesDelta = after.RenderedFrames - before.RenderedFrames,
                ProcessPeakWorkingSetSinceStart = process.PeakWorkingSet64,
                RetirementDrainVerifiedOnSuccessfulExit = true,
                Limits = "Completed offscreen readbacks, not displayed images or FPS. CPU includes real waits/pumps and validation. RSS peak includes startup.",
            };
        }
        finally
        {
            current.Dispose();
            provider.Dispose();
            WaitUntil(() => provider.ActiveNativeClientThreads == 0);
            GC.KeepAlive(scene);
        }

        return report;
    }

    /// <summary>Warms native pipelines and the same changing workload without including startup in measured intervals.</summary>
    /// <param name="provider">The real provider.</param>
    /// <param name="scene">The actual owner-thread scene.</param>
    /// <param name="workload">The selected workload.</param>
    /// <param name="current">The independently retained newest actual frame.</param>
    private static void Warmup(RustViewportProvider provider, ProbeScene scene, ProbeWorkload workload, ref IViewportFrameLease current)
    {
        if (workload == ProbeWorkload.Idle)
        {
            return;
        }

        if (workload is not (ProbeWorkload.Camera or ProbeWorkload.Transform or ProbeWorkload.GeometryBuffers))
        {
            var initial = scene.Source.Prepare(1, 1)!;
            for (var index = 0; index < WarmupUnchangedOperations; index++)
            {
                MeasureUnchanged(provider, scene.Source, workload, initial, current);
            }

            return;
        }

        for (var index = 0; index < WarmupFrames; index++)
        {
            scene.Update(workload, index);
            var next = Acquire(provider, scene.Source, current.Sequence);
            current.Dispose();
            current = next;
            RequireOriginalPixel(next);
        }

        WaitUntil(() => provider.Statistics.RenderedFrames >= WarmupFrames + 1);
    }

    /// <summary>Reports the actual number of workload-specific calls excluded as warmup.</summary>
    /// <param name="workload">The selected workload.</param>
    /// <returns>The actual excluded call count.</returns>
    private static int WarmupCount(ProbeWorkload workload) => workload switch
    {
        ProbeWorkload.Idle => 0,
        ProbeWorkload.Camera or ProbeWorkload.Transform or ProbeWorkload.GeometryBuffers => WarmupFrames,
        _ => WarmupUnchangedOperations,
    };

    /// <summary>Validates native upload/submission changes against actual completed-image work.</summary>
    /// <param name="workload">The selected workload.</param>
    /// <param name="before">The synchronized initial native counters.</param>
    /// <param name="after">The synchronized final native counters.</param>
    /// <param name="completed">The independently acquired changed-image count.</param>
    private static void ValidateCounters(ProbeWorkload workload, RustViewportStatistics before, RustViewportStatistics after, ulong completed)
    {
        if (after.DeviceGeneration != before.DeviceGeneration || after.RenderedFrames - before.RenderedFrames != completed)
        {
            throw new InvalidOperationException("The workload changed native generation or submitted unexpected native frames.");
        }

        var uploaded = after.MeshUploadBytes - before.MeshUploadBytes;
        if (workload == ProbeWorkload.GeometryBuffers ? uploaded != 0 : uploaded == 0)
        {
            return;
        }

        throw new InvalidOperationException("Geometry replacements must transfer real mesh bytes; every other workload must reuse them.");
    }

    /// <summary>Acquires a changed native image while retaining its predecessor until replacement exists.</summary>
    /// <param name="provider">The actual provider.</param>
    /// <param name="source">The actual prepared source.</param>
    /// <param name="previous">The prior completed sequence.</param>
    /// <returns>The independently retained completed image.</returns>
    private static IViewportFrameLease Acquire(RustViewportProvider provider, ViewportSceneSource source, ulong previous)
    {
        IViewportFrameLease? result = null;
        WaitUntil(() =>
        {
            var frame = provider.AcquireFrame(source, 1, 1);
            if (frame is not null && frame.Sequence != previous)
            {
                result = frame;
                return true;
            }

            frame?.Dispose();
            return false;
        });
        return result!;
    }

    /// <summary>Verifies that completion exposes the original fixture's actual opaque red center pixel.</summary>
    /// <param name="frame">The actual native image lease.</param>
    private static void RequireOriginalPixel(IViewportFrameLease frame)
    {
        const int PixelBytes = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int CenterDivisor = 2;
        var offset = checked(((frame.PixelHeight / CenterDivisor) * frame.RowBytes) + ((frame.PixelWidth / CenterDivisor) * PixelBytes));
        var pointer = frame.PixelAddress;
        if (Marshal.ReadByte(pointer, offset) == 0 && Marshal.ReadByte(pointer, offset + 1) == 0
            && Marshal.ReadByte(pointer, offset + RedOffset) == byte.MaxValue && Marshal.ReadByte(pointer, offset + AlphaOffset) == byte.MaxValue)
        {
            return;
        }

        throw new InvalidOperationException("The actual completed image did not contain the original opaque red triangle.");
    }

    /// <summary>Waits only for actual owner-thread/native completion with the finite correctness-probe deadline.</summary>
    /// <param name="ready">The observable completion condition.</param>
    private static void WaitUntil(Func<bool> ready)
    {
        var started = Environment.TickCount64;
        while (!ready())
        {
            if (Environment.TickCount64 - started >= TimeoutMilliseconds)
            {
                throw new TimeoutException("The real provider/native workload did not complete.");
            }

            Dispatcher.CurrentDispatcher.Pump();
            Thread.Sleep(PollMilliseconds);
        }
    }

    /// <summary>Hashes actual binary bytes with bounded streaming storage outside measured intervals.</summary>
    /// <param name="path">The actual managed/native binary.</param>
    /// <returns>The exact binary SHA256.</returns>
    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }
}
