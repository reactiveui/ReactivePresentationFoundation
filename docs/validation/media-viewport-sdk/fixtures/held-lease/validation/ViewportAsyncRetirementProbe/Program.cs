// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Presentation;
using RPF.Viewport.Rust;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

/// <summary>Checks actual lazy and held-frame viewport async retirement in an independent fresh process.</summary>
internal static class Program
{
    private const int Dimension = 64;
    private const int PixelBytes = 4;
    private const int DeadlineSeconds = 15;
    private const int HoldObservationMilliseconds = 100;
    private const int PollMilliseconds = 5;

    /// <summary>Runs unused, or held NATIVE_LIBRARY OUTPUT_JSON using the genuine adjacent native resolver input.</summary>
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 1 && args[0] == "unused")
            {
                using var unused = new RustViewportProvider();
                Require(unused.ActiveNativeClientThreads == 0, "Construction started a native actor.");
                var retirement = unused.DisposeAsync().AsTask();
                Require(retirement.IsCompletedSuccessfully, "Unused provider retirement is not immediately complete.");
                retirement.GetAwaiter().GetResult();
                Require(unused.DisposeAsync().AsTask().IsCompletedSuccessfully && unused.ActiveNativeClientThreads == 0, "Repeated unused retirement changed ownership.");
                Console.WriteLine("PASS: genuine unused provider stays lazy and async retirement completes without native module/device.");
                return 0;
            }

            Require(args.Length == 3 && args[0] == "held", "Usage: unused, or held NATIVE_LIBRARY OUTPUT_JSON.");
            Held(Path.GetFullPath(args[1]), Path.GetFullPath(args[2]));
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Exercises genuine native pixels, cached session reuse and delayed async retirement until independent final release.</summary>
    private static void Held(string native, string output)
    {
        var providerPath = typeof(RustViewportProvider).Assembly.Location;
        var name = OperatingSystem.IsWindows() ? "rpf_viewport_native.dll" : OperatingSystem.IsMacOS() ? "librpf_viewport_native.dylib" : "librpf_viewport_native.so";
        var deployed = Path.Combine(Path.GetDirectoryName(providerPath)!, name);
        Require(File.Exists(native) && File.Exists(deployed) && Hash(native) == Hash(deployed), "Selected actual native input must match the adjacent production resolver asset.");
        var dispatcher = Dispatcher.CurrentDispatcher;
        using var provider = new RustViewportProvider();
        var visual = Scene();
        using var drawing = new DrawingContext();
        visual.RenderDrawing(drawing);
        var source = ((ViewportDrawCommand)drawing.Commands[0]).Source;
        IViewportFrameLease? first = null;
        IViewportFrameLease? held = null;
        ExceptionDispatchInfo? failure = null;
        object? report = null;
        try
        {
            Until(dispatcher, () => (first = provider.AcquireFrame(source, 1, 1)) is not null, "Actual native frame");
            var actual = first ?? throw new InvalidOperationException("Native frame vanished.");
            var before = Pixels(actual);
            using (var cached = provider.AcquireFrame(source, 1, 1))
            {
                Require(cached is not null && ReferenceEquals(cached.CacheIdentity, actual.CacheIdentity), "Unchanged public source acquisition lost actual cached frame identity.");
            }

            held = actual.Retain();
            actual.Dispose();
            first = null;
            var statisticsBefore = provider.Statistics;
            var retirement = provider.DisposeAsync().AsTask();
            var elapsed = Stopwatch.StartNew();
            while (elapsed.ElapsedMilliseconds < HoldObservationMilliseconds)
            {
                dispatcher.Pump();
                Require(!retirement.IsCompleted && provider.ActiveNativeClientThreads == 1, "Retirement completed while actual independent native frame ownership was still retained.");
                Require(Pixels(held) == before, "Independent native pixels changed during actual retirement.");
                Thread.Sleep(PollMilliseconds);
            }

            var released = held ?? throw new InvalidOperationException("Independent frame vanished before its real final release.");
            held = null;
            Task.Run(released.Dispose).WaitAsync(TimeSpan.FromSeconds(DeadlineSeconds)).GetAwaiter().GetResult();
            Until(dispatcher, () => retirement.IsCompleted, "Actual context/frame retirement after final cross-thread release");
            retirement.GetAwaiter().GetResult();
            Require(provider.ActiveNativeClientThreads == 0 && provider.DisposeAsync().AsTask().IsCompletedSuccessfully, "Completed actual retirement did not retire its managed actor or preserve idempotence.");
            report = new
            {
                passed = true,
                native = new { path = native, sha256 = Hash(native) },
                provider = new { path = providerPath, sha256 = Hash(providerPath) },
                core = new { path = typeof(Viewport3DVisual).Assembly.Location, sha256 = Hash(typeof(Viewport3DVisual).Assembly.Location) },
                actualFrameSha256 = before,
                heldObservationMilliseconds = elapsed.ElapsedMilliseconds,
                statisticsBefore,
                statisticsAfter = provider.Statistics,
                activeNativeClientThreadsAfter = provider.ActiveNativeClientThreads,
                limits = "Actual native module and independent frame/context lifetime. No FPS, hardware, desktop/window presentation or physical OS-thread join claim.",
            };
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            Cleanup(() => first?.Dispose(), ref failure);
            Cleanup(() => held?.Dispose(), ref failure);
            Cleanup(() =>
            {
                var retirement = provider.DisposeAsync().AsTask();
                Until(dispatcher, () => retirement.IsCompleted, "Mandatory actual provider cleanup");
                retirement.GetAwaiter().GetResult();
            }, ref failure);
            Cleanup(dispatcher.InvokeShutdown, ref failure);
        }

        failure?.Throw();
        Require(report is not null, "Actual native observations were not completed.");
        File.WriteAllText(output, JsonSerializer.Serialize(report));
        Console.WriteLine("PASS: actual retained native pixels stayed readable, async retirement waited for final release and actual actor count retired to zero.");
    }

    /// <summary>Creates an independently authored public red quad and orthographic camera.</summary>
    private static Viewport3DVisual Scene()
    {
        const double HalfExtent = 0.8;
        const double CameraDistance = 2;
        const double CameraWidth = 2;
        const double Near = 0.1;
        const double Far = 10;
        var mesh = new MeshGeometry3D
        {
            Positions = [new(-HalfExtent, -HalfExtent, 0), new(HalfExtent, -HalfExtent, 0), new(HalfExtent, HalfExtent, 0), new(-HalfExtent, HalfExtent, 0)],
            Normals = [new(0, 0, 1), new(0, 0, 1), new(0, 0, 1), new(0, 0, 1)],
            TriangleIndices = [0, 1, 2, 0, 2, 3],
        };
        mesh.Freeze();
        var material = new EmissiveMaterial(new SolidColorBrush(Colors.Red));
        material.Freeze();
        var visual = new Viewport3DVisual
        {
            Viewport = new(0, 0, Dimension, Dimension),
            Camera = new OrthographicCamera { Position = new(0, 0, CameraDistance), LookDirection = new(0, 0, -1), UpDirection = new(0, 1, 0), Width = CameraWidth, NearPlaneDistance = Near, FarPlaneDistance = Far },
        };
        visual.Children.Add(new ModelVisual3D { Content = new GeometryModel3D(mesh, material) });
        return visual;
    }

    /// <summary>Reads only an actually retained native image and validates the independent red center.</summary>
    private static string Pixels(IViewportFrameLease lease)
    {
        Require(lease.PixelWidth == Dimension && lease.PixelHeight == Dimension && lease.RowBytes == Dimension * PixelBytes && lease.ByteLength == Dimension * Dimension * PixelBytes && lease.PixelAddress != 0, "Actual native frame extent is invalid.");
        var bytes = new byte[checked((int)lease.ByteLength)];
        Marshal.Copy(lease.PixelAddress, bytes, 0, bytes.Length);
        var center = (Dimension / 2 * lease.RowBytes) + (Dimension / 2 * PixelBytes);
        Require(bytes[center] == 0 && bytes[center + 1] == 0 && bytes[center + 2] == byte.MaxValue && bytes[center + 3] == byte.MaxValue, "Actual native BGRA center is not the independently expected opaque red quad.");
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>Processes genuine owner callbacks with a fixed deadline.</summary>
    private static void Until(Dispatcher dispatcher, Func<bool> condition, string phase)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            dispatcher.Pump();
            if (condition()) return;
            if (elapsed.Elapsed > TimeSpan.FromSeconds(DeadlineSeconds)) throw new TimeoutException($"{phase} exceeded {DeadlineSeconds} seconds.");
            Thread.Sleep(PollMilliseconds);
        }
    }

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    /// <summary>Independently attempts every real release while preserving the original failure.</summary>
    private static void Cleanup(Action action, ref ExceptionDispatchInfo? failure)
    {
        try { action(); }
        catch (Exception error) { failure ??= ExceptionDispatchInfo.Capture(error); }
    }
}
