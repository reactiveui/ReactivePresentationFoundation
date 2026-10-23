// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace ViewportDesktopProbe;

/// <summary>Runs real desktop, native image, managed picking and independent lease-retirement observations.</summary>
[SuppressMessage("Style", "SST1449", Justification = "This standalone CLI proof reports runtime observations and capture readiness to its invoking process.")]
internal static class Program
{
    /// <summary>Executes the bounded probe and returns a failing process status for any unmet observation.</summary>
    /// <param name="args">The output directory and optional external-capture acknowledgment switch.</param>
    /// <returns>Zero only after every actual runtime observation completes.</returns>
    private static int Main(string[] args)
    {
        try
        {
            ProbeChecks.Require(args.Length is 1 or ProbeScene.MaximumArguments, "Usage: ViewportDesktopProbe OUTPUT_DIRECTORY [--capture-acks]");
            var acknowledged = args.Length == ProbeScene.MaximumArguments;
            ProbeChecks.Require(!acknowledged || args[1] == "--capture-acks", "The only optional argument is --capture-acks.");
            var directory = Path.GetFullPath(args[0]);
            _ = Directory.CreateDirectory(directory);
            Run(directory, acknowledged);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Initializes explicit providers and the genuine desktop application without automatic SDK registration.</summary>
    /// <param name="directory">The observation output directory.</param>
    /// <param name="acknowledged">Whether root captures the X11 window before acknowledging each phase.</param>
    private static void Run(string directory, bool acknowledged)
    {
        RPF.Platform.Linux.LinuxWpfBootstrap.Initialize();
        var originalFactory = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Native bootstrap did not register a host factory.");
        var factory = new RetainingHostFactory(originalFactory);
        PresentationRuntime.HostFactory = factory;
        using var provider = new SoftwareViewportProvider();
        ViewportServices.Provider = provider;
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(application);
        var scene = new ProbeScene();
        try
        {
            scene.Window.Show();
            var host = factory.Host ?? throw new InvalidOperationException("Showing the real window did not create a native host.");
            ProbeChecks.Require(ReferenceEquals(scene.Window.NativeHost, host), "Window.NativeHost is not the original PlatformWpfWindow.");
            Observe(directory, acknowledged, provider, application, scene, host);
        }
        finally
        {
            application.Shutdown();
            ViewportServices.Provider = null;
            PresentationRuntime.HostFactory = originalFactory;
            Dispatcher.CurrentDispatcher.Pump();
        }
    }

    /// <summary>Checks the displayed scenes, real window close and independently held native leases.</summary>
    /// <param name="directory">The observation output directory.</param>
    /// <param name="acknowledged">Whether root must acknowledge external capture.</param>
    /// <param name="provider">The actual native viewport provider.</param>
    /// <param name="application">The genuine application owning the shown window.</param>
    /// <param name="scene">The actual displayed tree.</param>
    /// <param name="host">The actual retained native host.</param>
    private static void Observe(string directory, bool acknowledged, SoftwareViewportProvider provider, Application application, ProbeScene scene, PlatformWpfWindow host)
    {
        var source = scene.GetSource();
        var context = new ProbeContext(directory, acknowledged, provider, application, scene, host);
        var loop = context.Loop;
        source.TargetRetired += (_, args) =>
        {
            ProbeChecks.Require(args.SourceId == source.SourceId, "Retirement event reported a foreign source.");
            context.Counters.Retirements = checked(context.Counters.Retirements + 1);
        };
        var renderer = context.Renderer;
        using var first = loop.Acquire(provider, source, 0, false);
        ProbeChecks.Baseline(first);
        ProbeChecks.Picking(scene);
        loop.Until(() => provider.Statistics.MeshUploadBytes != 0 && provider.Statistics.RenderedFrames != 0);
        var baselineStatistics = provider.Statistics;
        Phase(context, "baseline", false);
        scene.Camera.Position = new(ProbeScene.CameraShift, 0, ProbeScene.CameraDistance);
        using var moved = loop.Acquire(provider, source, first.Sequence, true);
        ProbeChecks.Moved(moved);
        var movedStatistics = provider.Statistics;
        ProbeChecks.Require(movedStatistics.MeshUploadBytes == baselineStatistics.MeshUploadBytes, "Camera-only movement uploaded mesh geometry again.");
        Phase(context, "camera", true);
        Complete(context, new(first, moved, context.Counters.Retirements, baselineStatistics, movedStatistics));
        GC.KeepAlive(renderer);
    }

    /// <summary>Writes actual tree pixels and publishes a bounded external X11 capture opportunity.</summary>
    /// <param name="context">The real desktop owner and capture configuration.</param>
    /// <param name="name">The phase name.</param>
    /// <param name="moved">Whether the camera has moved.</param>
    private static void Phase(ProbeContext context, string name, bool moved)
    {
        var scene = context.Scene;
        var host = context.Host;
        var png = Path.Combine(context.Directory, $"{name}.png");
        ProbeChecks.Capture(context.Renderer, scene, png, moved);
        var before = host.PresentedFrames;
        host.Invalidate();
        context.Loop.Until(() => host.PresentedFrames > before);
        var acknowledgment = Path.Combine(context.Directory, $"ack-{name}-{Guid.NewGuid():N}");
        Write(Path.Combine(context.Directory, $"ready-{name}.json"), new
        {
            phase = name, processId = Environment.ProcessId, windowTitle = scene.Window.Title,
            png, acknowledgment, acknowledgmentRequired = context.Acknowledged, deadlineMilliseconds = ProbeScene.DeadlineMilliseconds,
            presentedFrames = host.PresentedFrames,
            viewport = new { x = scene.Control.Bounds.X, y = scene.Control.Bounds.Y, width = scene.Control.ActualWidth, height = scene.Control.ActualHeight },
            client = new { width = scene.Window.ActualWidth, height = scene.Window.ActualHeight },
        });
        Console.WriteLine($"Ready {name}: {scene.Window.Title}; PNG {png}; acknowledgment {acknowledgment}");
        if (!context.Acknowledged)
        {
            return;
        }

        context.Loop.Until(() => File.Exists(acknowledgment));
    }

    /// <summary>Closes the real window before retiring the provider, checks held memory, then awaits actual actor exit.</summary>
    /// <param name="context">The actual owner, provider, host and callback observations.</param>
    /// <param name="frames">The independent leases and actual historical counter samples.</param>
    private static void Complete(ProbeContext context, FrameObservations frames)
    {
        var scene = context.Scene;
        var host = context.Host;
        var provider = context.Provider;
        var counters = context.Counters;
        var firstSequence = frames.First.Sequence;
        var movedSequence = frames.Moved.Sequence;
        scene.GetSource().TargetRetired += (_, _) => counters.ClosingRetirements = checked(counters.ClosingRetirements + 1);
        scene.Window.Closed += (_, _) => counters.Closed = checked(counters.Closed + 1);
        scene.Window.Close();
        ProbeChecks.Require(
            counters.Closed == 1 && !host.IsOpen && !scene.Window.IsVisible && scene.Window.NativeHost is null,
            "Real Window.Close did not close and release the native host exactly once.");
        ProbeChecks.Require(
            context.Application.Windows.Count == 0 && counters.ClosingRetirements > 0,
            "Real close did not unregister its window and retire its actual viewport target.");
        provider.Dispose();
        ProbeChecks.Baseline(frames.First);
        ProbeChecks.Moved(frames.Moved);
        frames.First.Dispose();
        frames.Moved.Dispose();
        context.Loop.Until(() => provider.ActiveNativeClientThreads == 0);
        Write(Path.Combine(context.Directory, "report.json"), new
        {
            status = "passed", firstSequence, movedSequence, presentedFrames = host.PresentedFrames,
            closeEvents = counters.Closed, retirementEvents = counters.ClosingRetirements, retirementsBeforeClose = frames.RetirementsBeforeClose,
            heldLeasePixelsReadableAfterCloseAndProviderDispose = true, activeNativeClientThreads = provider.ActiveNativeClientThreads,
            baselineStatistics = frames.BaselineStatistics, movedStatistics = frames.MovedStatistics, afterRetirementStatisticsSample = provider.Statistics,
            nativeAdapterReportsCpu = frames.BaselineStatistics.DeviceKind == ProbeScene.CpuDeviceKind,
        });
        Console.WriteLine($"Passed real desktop viewport checks; presented frames: {host.PresentedFrames}; active native actors: {provider.ActiveNativeClientThreads}.");
    }

    /// <summary>Publishes JSON atomically so external root capture never reads a partial readiness record.</summary>
    /// <typeparam name="T">The observation record type.</typeparam>
    /// <param name="path">The final output file.</param>
    /// <param name="value">The actual observed values.</param>
    private static void Write<T>(string path, T value)
    {
        var temporary = $"{path}.tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(value));
        File.Move(temporary, path, true);
    }

    /// <summary>Retains real owner-affine desktop objects and capture configuration.</summary>
    private sealed class ProbeContext
    {
        /// <summary>Initializes a new instance of the <see cref="ProbeContext"/> class.</summary>
        /// <param name="directory">The output directory.</param>
        /// <param name="acknowledged">The external capture admission setting.</param>
        /// <param name="provider">The actual native provider.</param>
        /// <param name="application">The genuine application.</param>
        /// <param name="scene">The displayed tree.</param>
        /// <param name="host">The original native host.</param>
        internal ProbeContext(string directory, bool acknowledged, SoftwareViewportProvider provider, Application application, ProbeScene scene, PlatformWpfWindow host)
        {
            Directory = directory;
            Acknowledged = acknowledged;
            Provider = provider;
            Application = application;
            Scene = scene;
            Host = host;
            Loop = new(host);
        }

        /// <summary>Gets the observation output directory.</summary>
        internal string Directory { get; }

        /// <summary>Gets whether root must acknowledge actual external capture.</summary>
        internal bool Acknowledged { get; }

        /// <summary>Gets the actual native provider.</summary>
        internal SoftwareViewportProvider Provider { get; }

        /// <summary>Gets the genuine application.</summary>
        internal Application Application { get; }

        /// <summary>Gets the displayed tree.</summary>
        internal ProbeScene Scene { get; }

        /// <summary>Gets the original native host.</summary>
        internal PlatformWpfWindow Host { get; }

        /// <summary>Gets the owner dispatcher and actual host pump.</summary>
        internal OwnerLoop Loop { get; }

        /// <summary>Gets the renderer retained for the complete desktop lifetime.</summary>
        internal SkiaVisualRenderer Renderer { get; } = new();

        /// <summary>Gets owner-thread callback counters read after actual close.</summary>
        internal EventCounters Counters { get; } = new();
    }

    /// <summary>Retains actual lease references and counter samples for one completed camera observation.</summary>
    private sealed class FrameObservations
    {
        /// <summary>Initializes a new instance of the <see cref="FrameObservations"/> class.</summary>
        /// <param name="first">The actual independent baseline lease.</param>
        /// <param name="moved">The actual independent camera lease.</param>
        /// <param name="retirementsBeforeClose">The historical callback count before close.</param>
        /// <param name="baselineStatistics">The actual baseline native counter sample.</param>
        /// <param name="movedStatistics">The actual camera native counter sample.</param>
        internal FrameObservations(
            IViewportFrameLease first,
            IViewportFrameLease moved,
            int retirementsBeforeClose,
            SoftwareViewportStatistics baselineStatistics,
            SoftwareViewportStatistics movedStatistics)
        {
            First = first;
            Moved = moved;
            RetirementsBeforeClose = retirementsBeforeClose;
            BaselineStatistics = baselineStatistics;
            MovedStatistics = movedStatistics;
        }

        /// <summary>Gets the independent baseline lease.</summary>
        internal IViewportFrameLease First { get; }

        /// <summary>Gets the independent camera lease.</summary>
        internal IViewportFrameLease Moved { get; }

        /// <summary>Gets the callback count intentionally sampled before close.</summary>
        internal int RetirementsBeforeClose { get; }

        /// <summary>Gets the actual baseline native statistics sample.</summary>
        internal SoftwareViewportStatistics BaselineStatistics { get; }

        /// <summary>Gets the actual camera native statistics sample.</summary>
        internal SoftwareViewportStatistics MovedStatistics { get; }
    }

    /// <summary>Holds live callback counts on the owning dispatcher, avoiding assumptions about inlined event dispatch.</summary>
    private sealed class EventCounters
    {
        /// <summary>Gets or sets all actual source retirement callbacks.</summary>
        internal int Retirements { get; set; }

        /// <summary>Gets or sets callbacks registered specifically before the actual close.</summary>
        internal int ClosingRetirements { get; set; }

        /// <summary>Gets or sets actual Closed callbacks registered before close.</summary>
        internal int Closed { get; set; }
    }
}
