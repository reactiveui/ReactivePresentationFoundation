// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using DesktopControlLab;
using RPF.Presentation;
using RPF.Media;
using RPF.Sdk.Internal;
using RPF.Viewport;

/// <summary>Runs genuinely owned scene and public callback cleanup fixtures in a fresh process.</summary>
internal static class Program
{
    internal const int DeadlineSeconds = 15;
    private const int PumpMilliseconds = 5;
    private const int HostBytes = 64;

    /// <summary>Runs structure or cleanup-failure with real public scene, window and callback APIs.</summary>
    private static async Task<int> Main(string[] args)
    {
        try
        {
            Require(args.Length == 1, "Supply one explicit fixture mode.");
            if (args[0].StartsWith("reentrant-", StringComparison.Ordinal)) await ReentrantBoundary(args[0]);
            else if (args[0] == "retention") await RetentionBoundary();
            else
            {
                Require(args[0] is "structure" or "cleanup-failure" or "missing-engines", "Unknown fixture mode.");
                await Boundary(args[0]);
            }

            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    /// <summary>Exercises already-entered commands across genuine synchronous public callbacks.</summary>
    private static async Task ReentrantBoundary(string mode)
    {
        Require(mode is "reentrant-open-close" or "reentrant-open-path" or "reentrant-scenario" or "reentrant-close-open", "Unknown reentrant fixture mode.");
        var completed = new InvalidOperationException("reentrant assertions complete");
        var hosts = new AllocatingHosts();
        Exception? observed = null;
        object? result = null;
        FFmpegMediaProvider? media = null;
        SoftwareViewportProvider? viewport = null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        try
        {
            await WpfBootstrap.RunAsync(static () => new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }, application =>
            {
                media = RPF.Media.MediaServices.Provider as FFmpegMediaProvider;
                viewport = ViewportServices.Provider as SoftwareViewportProvider;
                PresentationRuntime.HostFactory = hosts;
                var owner = new Window();
                application.MainWindow = owner;
                owner.Show();
                var ownedLabs = new List<MediaViewportLabWindow>();
                var releasedOwnership = 0;
                var lab = new MediaViewportLabWindow(window => { Require(ownedLabs.Remove(window), "Reentrant ownership released twice."); releasedOwnership++; }) { Owner = owner };
                ownedLabs.Add(lab);
                lab.Show();
                PresentationRuntime.ResizeWindow(lab, new(1000, 700));
                lab.UpdateLayout();
                var callbackCount = 0;
                var notifications = 0;
                Exception? nestedError = null;
                Action command;
                if (mode == "reentrant-scenario")
                {
                    var towers = (ModelVisual3D)lab.SceneViewport.Children[2];
                    var model = (GeometryModel3D)((ModelVisual3D)towers.Children[0]).Content!;
                    var rotation = (AxisAngleRotation3D)((RotateTransform3D)((Transform3DGroup)model.Transform).Children[1]).Rotation;
                    rotation.Angle = 1;
                    EventHandler changed = null!;
                    changed = (_, _) => { rotation.Changed -= changed; callbackCount++; lab.Close(); };
                    rotation.Changed += changed;
                    command = () => lab.StartScenario(true);
                }
                else if (mode == "reentrant-open-path")
                {
                    var sourceInput = Descendants(lab).OfType<TextBox>().Single(box => string.IsNullOrEmpty(box.Text));
                    TextChangedEventHandler changed = null!;
                    changed = (_, _) => { sourceInput.TextChanged -= changed; callbackCount++; lab.Close(); };
                    sourceInput.TextChanged += changed;
                    command = () => lab.OpenMedia("reentrant-local-video.mkv");
                }
                else
                {
                    EventHandler changed = null!;
                    changed = (_, _) =>
                    {
                        notifications++;
                        lab.IndependentPlayer.Changed -= changed;
                        callbackCount++;
                        if (mode == "reentrant-close-open")
                        {
                            try { lab.OpenMedia("nested-local-video.mkv"); }
                            catch (Exception error) { nestedError = error; }
                        }
                        else lab.Close();
                    };
                    lab.IndependentPlayer.Changed += changed;
                    command = mode == "reentrant-close-open" ? lab.CloseMedia : () => lab.OpenMedia("reentrant-local-video.mkv");
                }
                Exception? commandError = null;
                try { command(); }
                catch (Exception error) { commandError = error; }
                var state = new { mode, callbackCount, notifications, commandError = commandError?.Message, nestedError = nestedError?.Message, elementSource = lab.MediaControl.Source?.ToString(), playerSource = lab.IndependentPlayer.Source?.ToString(), lab.IsVisible, sceneChildren = lab.SceneViewport.Children.Count, cameraCleared = lab.SceneViewport.Camera is null, materialCleared = lab.SharedSceneMaterial is null, lab.LastScenarioObservation, retainedLabs = ownedLabs.Count, releasedOwnership, hosts.Created, hosts.Released };
                Console.Error.WriteLine(JsonSerializer.Serialize(new { checkpoint = "after-real-reentrant-command", state }));
                Require(callbackCount == 1, "The genuine public callback did not execute exactly once.");
                if (mode == "reentrant-close-open")
                {
                    Require(commandError is null && nestedError is InvalidOperationException && lab.MediaControl.Source is null && lab.IndependentPlayer.Source is null, "Nested OpenMedia reopened sessions while the public close command was retiring them.");
                    lab.Close();
                }
                else
                {
                    Require(commandError is InvalidOperationException { Message: "The media and three-dimensional lab session is closed." }, "An already-entered command resumed after its genuine callback closed the lab.");
                    Require(!lab.IsVisible && lab.MediaControl.Source is null && lab.IndependentPlayer.Source is null && lab.SceneViewport.Children.Count == 0 && lab.SceneViewport.Camera is null && lab.SharedSceneMaterial is null, "Reentrant close did not retain a cleared ownership/resource boundary.");
                    Require(!lab.LastScenarioObservation.StartsWith("Running ", StringComparison.Ordinal), "A closed lab restarted the scheduled scenario.");
                }
                lab.Close();
                Require(ownedLabs.Count == 0 && releasedOwnership == 1, "Reentrant close retained the sample owner or released it twice.");
                owner.Close();
                Require(hosts.Created == 2 && hosts.Released == 2 && hosts.LiveBytes == 0, "Reentrant close leaked an instrumented unmanaged host.");
                result = state;
                throw completed;
            });
        }
        catch (Exception error) { observed = error; }
        Require(ReferenceEquals(observed, completed), $"Reentrant fixture failed: {observed}");
        Require(dispatcher.HasShutdownFinished && Application.Current.Windows.Count == 0 && media?.ActiveNativeClientThreads == 0 && viewport?.ActiveNativeClientThreads == 0 && hosts.LiveBytes == 0, "Reentrant SDK cleanup did not retire actual actors/windows/dispatcher and instrumented unmanaged allocations.");
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, result, retirement = new { windows = Application.Current.Windows.Count, mediaActors = media!.ActiveNativeClientThreads, viewportActors = viewport!.ActiveNativeClientThreads, dispatcherStopped = true, unmanagedBytes = hosts.LiveBytes }, scope = "Genuine public synchronous Changed/TextChanged callbacks and actual sample owner/session boundaries; instrumented C# window hosts; no native engine execution." }));
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    /// <summary>Uses actual windows, independently allocated unmanaged hosts and real scene resources without fake native providers.</summary>
    private static async Task Boundary(string mode)
    {
        var failCleanup = mode == "cleanup-failure";
        var completed = new InvalidOperationException("successful fixture deliberately exits generated initialization");
        var changedFailure = new InvalidOperationException("real public player Changed failure during close");
        var hosts = new AllocatingHosts();
        Exception? observed = null;
        object? result = null;
        FFmpegMediaProvider? media = null;
        SoftwareViewportProvider? viewport = null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        try
        {
            await WpfBootstrap.RunAsync(static () => new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }, application =>
            {
                media = RPF.Media.MediaServices.Provider as FFmpegMediaProvider;
                viewport = ViewportServices.Provider as SoftwareViewportProvider;
                PresentationRuntime.HostFactory = hosts;
                var owner = new Window();
                application.MainWindow = owner;
                owner.Show();
                var ownedLabs = new List<MediaViewportLabWindow>();
                var releasedOwnership = 0;
                var lab = new MediaViewportLabWindow(window => { Require(ownedLabs.Remove(window), "Sample ownership release ran more than once."); releasedOwnership++; }) { Owner = owner };
                ownedLabs.Add(lab);
                lab.Show();
                PresentationRuntime.ResizeWindow(lab, new(1000, 700));
                lab.UpdateLayout();
                var original = Snapshot(lab);
                Require(original.Instances.Length == 49 && original.Meshes.Length == 1 && original.Lights.Length == 2,
                    "Actual 48-tower scene must share one real cube mesh, plus its floor and two lights.");
                Require(lab.SharedSceneMaterial?.IsFrozen == true && original.Meshes.Span[0].Vertices.Length == 24, "Actual shared cube/material was not frozen with independently normaled face vertices.");
                var worker = Worker(lab);
                lab.SelectCamera(true);
                var camera = Snapshot(lab);
                Require(camera.CameraRevision > original.CameraRevision, "Actual orthographic camera change did not alter prepared camera identity.");
                lab.ReplaceScene(96);
                var replacement = Snapshot(lab);
                Require(replacement.Instances.Length == 97 && replacement.SceneRevision > original.SceneRevision, "Actual resource replacement did not publish the 96-tower scene.");
                var preparation = new { unchangedScene = MeasurePreparation(lab, false), replacedResources = MeasurePreparation(lab, true) };
                lab.StartThreadScenario();
                Until(() => lab.LastScenarioObservation.Contains("Report returned to owner thread.", StringComparison.Ordinal), "Genuine weak-owner worker delivery");
                Require(lab.LastScenarioObservation.Contains("mutable rotation read rejected", StringComparison.Ordinal), "Actual bounded worker scenario allowed a mutable foreign read.");
                lab.StartScenario(true);
                Until(() => lab.LastScenarioObservation.StartsWith("Completed ", StringComparison.Ordinal), "120 real mutation/layout updates");
                var scenario = lab.LastScenarioObservation;
                var counters = lab.LastMetricsObservation;
                if (mode == "missing-engines")
                {
                    lab.OpenMedia(Path.Combine(Path.GetTempPath(), "rpf-dashboard-unavailable-media.mkv"));
                    Until(() => lab.LastMediaObservation.Contains("Element: MediaFailed:", StringComparison.Ordinal) && lab.LastMediaObservation.Contains("Player: MediaFailed:", StringComparison.Ordinal), "Independent real missing-engine media failures");
                    var source = Source(lab);
                    Exception? nativeFailure = null;
                    Until(() =>
                    {
                        try { using var frame = viewport!.AcquireFrame(source, 1, 1); Require(frame is null, "Missing engine returned a fabricated frame."); }
                        catch (Exception error) { nativeFailure = error; }
                        return nativeFailure is not null;
                    }, "Real absent viewport engine failure");
                    Require(nativeFailure is DllNotFoundException or TypeInitializationException or InvalidOperationException, "Unexpected missing viewport failure type.");
                    Console.Error.WriteLine(JsonSerializer.Serialize(new { phase = "missing-engines", media = lab.LastMediaObservation, viewport = nativeFailure!.ToString(), actors = viewport!.ActiveNativeClientThreads }));
                }
                var closed = new CloseObservations();
                lab.Closed += (_, _) => closed.Events++;
                EventHandler changed = (_, _) =>
                {
                    Action[] commands = [() => lab.ReplaceScene(96), () => lab.SelectCamera(false), () => lab.SetAnimation(true), () => lab.StartScenario(true), lab.StartThreadScenario, () => lab.OpenMedia("closed.mkv"), () => lab.SetPlayback(true), () => lab.SeekMedia(0), () => lab.DetachMedia(false)];
                    foreach (var command in commands)
                    {
                        try { command(); }
                        catch (InvalidOperationException error) when (error.Message == "The media and three-dimensional lab session is closed.") { closed.RejectedCommands++; }
                    }

                    closed.ReentryRejected = closed.RejectedCommands == commands.Length;
                    throw changedFailure;
                };
                if (failCleanup) lab.IndependentPlayer.Changed += changed;
                try { lab.Close(); }
                catch (Exception error) { closed.Failure = error; }
                finally { lab.IndependentPlayer.Changed -= changed; }
                Console.Error.WriteLine(JsonSerializer.Serialize(new { checkpoint = "lab-close", closed.Events, visible = lab.IsVisible, children = lab.SceneViewport.Children.Count, cameraCleared = lab.SceneViewport.Camera is null, materialCleared = lab.SharedSceneMaterial is null, failure = closed.Failure?.ToString(), closed.ReentryRejected }));
                Require(closed.Events == (failCleanup ? 0 : 1) && !lab.IsVisible && lab.SceneViewport.Children.Count == 0 && lab.SceneViewport.Camera is null && lab.SharedSceneMaterial is null,
                    "Actual lab close did not finish ownership/resource release, or ordinary multicast Closed behavior changed.");
                Require(!failCleanup || ReferenceEquals(closed.Failure, changedFailure) && closed.ReentryRejected,
                    "Real close callback did not preserve its first failure or reject closed-session resource reentry.");
                Require(failCleanup || closed.Failure is null, "Normal actual lab cleanup failed.");
                lab.Close();
                Require(ownedLabs.Count == 0 && releasedOwnership == 1, "The sample owner retained its closed lab or retired it more than once.");
                owner.Close();
                Require(hosts.Created == 2 && hosts.Released == 2 && hosts.LiveBytes == 0, "Actual owned window hosts leaked unmanaged bytes.");
                result = new { mode, worker, originalInstances = original.Instances.Length, replacementInstances = replacement.Instances.Length,
                    preparation, scenario, counters, closedEvents = closed.Events, closed.ReentryRejected, closed.RejectedCommands, sampleOwnedLabs = ownedLabs.Count, releasedOwnership, hosts.Created, hosts.Released, hosts.LiveBytes,
                    scope = "Real scene/Freezable/dispatcher/owned Window APIs with actual unmanaged boundary allocations; no minifb, GPU or native media execution in this mode." };
                throw completed;
            });
        }
        catch (Exception error) { observed = error; }
        if (!ReferenceEquals(observed, completed))
        {
            throw new InvalidOperationException("Generated bootstrap changed the fixture's original initialization exit or failed an assertion.", observed);
        }
        Require(dispatcher.HasShutdownFinished && Application.Current.Windows.Count == 0 &&
            media?.ActiveNativeClientThreads == 0 && viewport?.ActiveNativeClientThreads == 0 &&
            RPF.Media.MediaServices.Provider is null && ViewportServices.Provider is null && hosts.LiveBytes == 0,
            "Actual SDK-owned application/dispatcher/provider/unmanaged host cleanup did not finish.");
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, result, retirement = new { dispatcherStopped = dispatcher.HasShutdownFinished, windows = Application.Current.Windows.Count, mediaActors = media!.ActiveNativeClientThreads, viewportActors = viewport!.ActiveNativeClientThreads, ownedProvidersCleared = RPF.Media.MediaServices.Provider is null && ViewportServices.Provider is null } }));
    }

    /// <summary>Checks owner-close collection in a fresh process after genuine late worker delivery and timers.</summary>
    private static async Task RetentionBoundary()
    {
        var completed = new InvalidOperationException("retention assertions complete");
        var hosts = new AllocatingHosts();
        WeakReference[]? references = null;
        Exception? observed = null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        try
        {
            await WpfBootstrap.RunAsync(static () => new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }, application =>
            {
                PresentationRuntime.HostFactory = hosts;
                references = CreateClosedOwner(application);
                Until(() =>
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    return references.All(static reference => !reference.IsAlive);
                }, "Closed owner/lab/scene/camera/material/player collection");
                Require(hosts.Created == 2 && hosts.Released == 2 && hosts.LiveBytes == 0 && application.Windows.Count == 0, "Owner close did not release both instrumented unmanaged hosts.");
                throw completed;
            });
        }
        catch (Exception error) { observed = error; }
        Require(ReferenceEquals(observed, completed), $"Retention failed: {observed}");
        Require(dispatcher.HasShutdownFinished, "Retention dispatcher did not stop.");
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, mode = "retention", trackedObjects = references!.Length, collectedObjects = references.Count(static reference => !reference.IsAlive), hosts.Created, hosts.Released, hosts.LiveBytes, scope = "Forced GC is confined to this retention probe; instrumented C# hosts own 64 actual unmanaged bytes each, with no native window or engine execution." }));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateClosedOwner(Application application)
    {
        var owner = new Window();
        application.MainWindow = owner;
        owner.Show();
        var lab = new MediaViewportLabWindow { Owner = owner };
        lab.Show();
        PresentationRuntime.ResizeWindow(lab, new(1000, 700));
        lab.UpdateLayout();
        var source = Source(lab);
        _ = Snapshot(lab);
        var material = lab.SharedSceneMaterial!;
        var camera = lab.SceneViewport.Camera!;
        lab.StartScenario(true);
        lab.StartThreadScenario();
        WeakReference[] references = [new(owner), new(lab), new(source), new(material), new(camera), new(lab.IndependentPlayer)];
        owner.Close();
        Require(!owner.IsVisible && !lab.IsVisible && owner.OwnedWindows.Count == 0 && lab.SceneViewport.Children.Count == 0 && lab.SceneViewport.Camera is null && lab.SharedSceneMaterial is null, "Owner close left actual child resources attached.");
        application.MainWindow = null!;
        return references;
    }

    /// <summary>Reads the actual arranged public scene command, never a fabricated packet.</summary>
    internal static ViewportSceneSnapshot Snapshot(MediaViewportLabWindow lab)
    {
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(lab.SceneViewport, 0);
        using var drawing = new DrawingRecorder();
        bridge.RenderDrawing(drawing);
        return ((ViewportDrawCommand)drawing.Commands[0]).Source.Prepare(1, 1) ?? throw new InvalidOperationException("Actual lab has no arranged scene.");
    }

    /// <summary>Captures the real source through its normal retained command.</summary>
    internal static ViewportSceneSource Source(MediaViewportLabWindow lab)
    {
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(lab.SceneViewport, 0);
        using var drawing = new DrawingRecorder();
        bridge.RenderDrawing(drawing);
        return ((ViewportDrawCommand)drawing.Commands[0]).Source;
    }

    private static PreparationObservation MeasurePreparation(MediaViewportLabWindow lab, bool replaceResources)
    {
        const int Iterations = 120;
        var source = Source(lab);
        var previous = source.Prepare(1, 1)!;
        long ticks = 0;
        long allocated = 0;
        var reused = 0;
        for (var index = 0; index < Iterations; index++)
        {
            if (replaceResources) lab.ReplaceScene(index % 2 == 0 ? 48 : 96);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            var snapshot = source.Prepare(1, 1)!;
            ticks += Stopwatch.GetTimestamp() - start;
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
            if (ReferenceEquals(snapshot, previous)) reused++;
            Require(snapshot.Instances.Length is 49 or 97, "Actual prepared scene instance count changed.");
            Require(!replaceResources || snapshot.SceneRevision > previous.SceneRevision, "Changed scene preparation reused stale resources.");
            previous = snapshot;
        }

        Require(reused == (replaceResources ? 0 : Iterations), "Actual unchanged scene cache identity was not preserved.");
        return new(Iterations, reused, ticks * 1000D / Stopwatch.Frequency, allocated, "Owner-thread ViewportSceneSource.Prepare only; scene construction, UpdateLayout, rendering and native completion excluded. Diagnostic local observation under concurrent workspace activity, not a benchmark comparison.");
    }

    /// <summary>Checks actual worker identity, frozen reads and mutable owner protection.</summary>
    private static WorkerObservation Worker(MediaViewportLabWindow lab)
    {
        var towers = (ModelVisual3D)lab.SceneViewport.Children[2];
        var model = (GeometryModel3D)((ModelVisual3D)towers.Children[0]).Content!;
        var mesh = (MeshGeometry3D)model.Geometry!;
        var rotation = (AxisAngleRotation3D)((RotateTransform3D)((Transform3DGroup)model.Transform).Children[1]).Rotation;
        var owner = Environment.CurrentManagedThreadId;
        return Task.Run(() =>
        {
            var thread = Environment.CurrentManagedThreadId;
            Require(thread != owner && mesh.IsFrozen && mesh.Positions.Count == 24, "Genuine frozen mesh did not support a real foreign-thread read.");
            var rejected = false;
            try { _ = rotation.Angle; }
            catch (InvalidOperationException) { rejected = true; }
            Require(rejected, "Actual mutable rotation foreign-thread read was accepted.");
            return new WorkerObservation(owner, thread, mesh.Positions.Count, rejected);
        }).GetAwaiter().GetResult();
    }

    internal static void Until(Func<bool> ready, string phase)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            Dispatcher.CurrentDispatcher.Pump();
            if (ready()) return;
            if (elapsed.Elapsed > TimeSpan.FromSeconds(DeadlineSeconds)) throw new TimeoutException($"{phase} exceeded {DeadlineSeconds} seconds.");
            Thread.Sleep(PumpMilliseconds);
        }
    }

    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private sealed record WorkerObservation(int Owner, int Thread, int ActualFrozenVertices, bool MutableReadRejected);

    private sealed record PreparationObservation(int Iterations, int ReusedSnapshots, double WallMilliseconds, long OwnerAllocatedBytes, string Scope);

    private sealed class CloseObservations
    {
        internal int Events { get; set; }
        internal bool ReentryRejected { get; set; }
        internal int RejectedCommands { get; set; }
        internal Exception? Failure { get; set; }
    }

    private sealed class AllocatingHosts : IPresentationHostFactory
    {
        internal int Created { get; private set; }
        internal int Released { get; set; }
        internal int LiveBytes => checked((Created - Released) * HostBytes);
        public IWindowHost Create(Window window) { ArgumentNullException.ThrowIfNull(window); Created++; return new AllocatingHost(this); }
    }

    private sealed class AllocatingHost(AllocatingHosts owner) : IWindowHost
    {
        private nint _allocation = Marshal.AllocHGlobal(HostBytes);
        public bool IsOpen { get; private set; }
        public bool Topmost { get; set; }
        public void Show() => IsOpen = true;
        public void Pump() { }
        public void Invalidate() { }
        public void Dispose()
        {
            var allocation = Interlocked.Exchange(ref _allocation, 0);
            if (allocation == 0) return;
            Marshal.FreeHGlobal(allocation);
            owner.Released++;
            IsOpen = false;
        }
    }
}
