// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

/// <summary>Exercises genuine field-initializer hosts before Application base publication in one fresh process.</summary>
internal static class Program
{
    private const int HostBytes = 64;
    private const int ExpectedHosts = 2;
    private const string Scenario = "prebase-show-throw";

    private static int Main(string[] args)
    {
        try
        {
            if (args.Length != 1 || args[0] != Scenario)
            {
                throw new ArgumentException("Supply prebase-show-throw in a genuine fresh process.", nameof(args));
            }

            var requirements = Run(out var hosts);
            Write(Console.OpenStandardOutput(), new JsonObject
            {
                ["scenario"] = Scenario,
                ["processId"] = Environment.ProcessId,
                ["created"] = hosts.Created,
                ["deterministicReleased"] = hosts.Released,
                ["nativeReleased"] = hosts.NativeReleased,
                ["liveBytes"] = hosts.LiveBytes,
                ["closingCallbacks"] = hosts.ClosingCallbacks,
                [nameof(requirements)] = requirements,
            });
            foreach (var requirement in requirements)
            {
                if (requirement.Value?.GetValue<bool>() != true)
                {
                    return 1;
                }
            }

            return 0;
        }
        catch (Exception error)
        {
            Write(Console.OpenStandardError(), new JsonObject { [nameof(error)] = error.ToString() });
            return 1;
        }
    }

    private static JsonObject Run(out AllocationFactory hosts)
    {
        var original = new InvalidOperationException("genuine failure before Application base construction");
        var closing = new InvalidOperationException("later pre-base Window Closing failure");
        var disposal = new InvalidOperationException("later pre-base host disposal failure");
        var factory = new AllocationFactory(closing, disposal);
        hosts = factory;
        var fresh = CurrentAbsent() && !Dispatcher.CurrentDispatcher.HasShutdownStarted;
        var initializeReached = false;
#if RPF_RUST_MEDIA
        RPF.Media.Rust.RustMediaProvider? media = null;
#endif
#if RPF_RUST_VIEWPORT
        var source = EmptySource();
        RPF.Viewport.Rust.RustViewportProvider? viewport = null;
#endif
        Exception? observed = null;
        try
        {
            RPFBootstrap.Run(() =>
            {
                PresentationRuntime.HostFactory = factory;
#if RPF_RUST_MEDIA
                media = RPF.Media.MediaServices.Provider as RPF.Media.Rust.RustMediaProvider
                    ?? throw new InvalidOperationException("Actual owned default media provider missing.");
#endif
#if RPF_RUST_VIEWPORT
                viewport = ViewportServices.Provider as RPF.Viewport.Rust.RustViewportProvider
                    ?? throw new InvalidOperationException("Actual owned default viewport provider missing.");
#endif
                return new PreBaseApplication(factory, original);
            }, _ => initializeReached = true);
        }
        catch (Exception error)
        {
            observed = error;
        }

        var allWindowsClosed = factory.Windows.Count == ExpectedHosts;
        foreach (var window in factory.Windows)
        {
            allWindowsClosed &= !window.IsVisible;
        }

        var requirements = new JsonObject
        {
            ["freshProcessNoCurrentAndLiveDispatcher"] = fresh,
            ["originalPreBaseErrorPreserved"] = ReferenceEquals(observed, original),
            ["noApplicationWasPublished"] = CurrentAbsent(),
            ["initializerShowedBothRealWindowsBeforeBase"] = factory.BothVisibleBeforeThrow,
            ["hostCreationObservedNoCurrent"] = factory.AllCreatesWithoutCurrent,
            ["markupInitializationNotReached"] = !initializeReached,
            ["allRetainedWindowsClosed"] = allWindowsClosed,
            ["bothRealHostAllocationsCreated"] = factory.Created == ExpectedHosts,
            ["bothDeterministicHostDisposalsCompleted"] = factory.Released == ExpectedHosts,
            ["bothSafeHandlesActuallyFreed"] = factory.NativeReleased == ExpectedHosts && factory.LiveBytes == 0,
            ["failingClosingCallbackActuallyReached"] = factory.ClosingCallbacks == 1,
            ["ownerDispatcherShutdownFinished"] = Dispatcher.CurrentDispatcher.HasShutdownFinished,
        };
#if RPF_RUST_MEDIA
        requirements["ownedMediaDefaultRemoved"] = RPF.Media.MediaServices.Provider is null && media is not null;
        requirements["ownedMediaNeverStartedActor"] = media?.ActiveNativeClientThreads == 0;
        requirements["ownedMediaActuallyRejectsNewSources"] = media is not null && MediaDisposed(media);
#endif
#if RPF_RUST_VIEWPORT
        requirements["ownedViewportDefaultRemoved"] = ViewportServices.Provider is null && viewport is not null;
        requirements["ownedViewportNeverStartedActor"] = viewport?.ActiveNativeClientThreads == 0;
        requirements["ownedViewportActuallyRejectsNewFrames"] = viewport is not null && ViewportDisposed(viewport, source);
#endif
        return requirements;
    }

    private static bool CurrentAbsent()
    {
        try
        {
            _ = Application.Current;
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

#if RPF_RUST_MEDIA
    private static bool MediaDisposed(RPF.Media.Rust.RustMediaProvider provider)
    {
        var path = Path.GetFullPath("unused-prebase-disposed-media.mp4");
        var request = new RPF.Media.MediaOpenRequest(new Uri(path), 1, RPF.Media.MediaTransport.Pause,
            RPF.Media.MediaMix.Default, 1, true, RPF.Media.MediaResourceBudget.Default);
        try
        {
            var session = provider.OpenAsync(request, default).AsTask().GetAwaiter().GetResult();
            session.DisposeAsync().AsTask().GetAwaiter().GetResult();
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }
#endif

#if RPF_RUST_VIEWPORT
    private static ViewportSceneSource EmptySource()
    {
        var visual = new System.Windows.Media.Media3D.Viewport3DVisual
        {
            Viewport = new Rect(0, 0, 1, 1),
            Camera = new System.Windows.Media.Media3D.OrthographicCamera(),
        };
        using var drawing = new System.Windows.Media.DrawingContext();
        visual.RenderDrawing(drawing);
        var source = ((System.Windows.Media.ViewportDrawCommand)drawing.Commands[0]).Source;
        visual.Viewport = new Rect(0, 0, 0, 0);
        return source;
    }

    private static bool ViewportDisposed(RPF.Viewport.Rust.RustViewportProvider provider, ViewportSceneSource source)
    {
        try
        {
            provider.AcquireFrame(source, 1, 1)?.Dispose();
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }
#endif

    private static void Write(Stream output, JsonObject receipt)
    {
        using (output)
        using (var writer = new Utf8JsonWriter(output))
        {
            receipt.WriteTo(writer);
            writer.Flush();
        }
    }

    /// <summary>The real initializer runs before the Application base constructor and never publishes an Application.</summary>
    private sealed class PreBaseApplication(AllocationFactory factory, Exception original) : Application
    {
        public bool Completed { get; } = ShowAndFail(factory, original);

        private static bool ShowAndFail(AllocationFactory factory, Exception original)
        {
            var first = new Window();
            first.Closing += (_, _) => factory.FailClosing();
            first.Show();
            var second = new Window();
            second.Show();
            factory.BothVisibleBeforeThrow = first.IsVisible && second.IsVisible && CurrentAbsent();
            throw original;
        }
    }

    private sealed class AllocationFactory(Exception closing, Exception disposal) : IPresentationHostFactory
    {
        private int _created;
        private int _released;
        private int _nativeReleased;
        private int _closingCallbacks;

        internal List<Window> Windows { get; } = [];
        internal bool AllCreatesWithoutCurrent { get; private set; } = true;
        internal bool BothVisibleBeforeThrow { get; set; }
        internal int Created => Volatile.Read(ref _created);
        internal int Released => Volatile.Read(ref _released);
        internal int NativeReleased => Volatile.Read(ref _nativeReleased);
        internal int LiveBytes => checked((Created - NativeReleased) * HostBytes);
        internal int ClosingCallbacks => Volatile.Read(ref _closingCallbacks);

        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            var host = new AllocationHost(this, disposal);
            Windows.Add(window);
            AllCreatesWithoutCurrent &= CurrentAbsent();
            _ = Interlocked.Increment(ref _created);
            return host;
        }

        internal void FailClosing()
        {
            _ = Interlocked.Increment(ref _closingCallbacks);
            throw closing;
        }

        internal void RecordDeterministicRelease() => _ = Interlocked.Increment(ref _released);
        internal void RecordNativeRelease() => _ = Interlocked.Increment(ref _nativeReleased);
    }

    private sealed class AllocationHost : IWindowHost
    {
        private readonly AllocationFactory _factory;
        private readonly Exception _disposal;
        [SuppressMessage(
            "Usage",
            "CA2213",
            Justification = "The first deterministic Dispose call explicitly disposes this owned SafeHandle before recording release and throwing the deliberate later fixture error. " +
                "Repeated calls return through the idempotence guard. Separate actual-memory and deterministic-disposal counters verify cleanup despite the injected exception; " +
                "SafeHandle fallback does not satisfy the deterministic-disposal requirement.")]
        private readonly HostAllocation _allocation;
        private int _disposed;

        internal AllocationHost(AllocationFactory factory, Exception disposal)
        {
            _factory = factory;
            _disposal = disposal;
            _allocation = new(factory);
        }

        public bool IsOpen { get; private set; }
        public bool Topmost { get; set; }
        public void Show() => IsOpen = true;
        public void Pump() { }
        public void Invalidate() { }

        [SuppressMessage("StyleSharp", "SST1485", Justification = "This deliberate later host cleanup failure is injected only after actual SafeHandle release and deterministic disposal recording, to verify preservation of the earlier real field-initializer failure while all owned hosts drain.")]
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _allocation.Dispose();
            _factory.RecordDeterministicRelease();
            IsOpen = false;
            throw _disposal;
        }
    }

    private sealed class HostAllocation : SafeHandle
    {
        private readonly AllocationFactory _factory;

        internal HostAllocation(AllocationFactory factory) : base(0, true)
        {
            _factory = factory;
            SetHandle(Marshal.AllocHGlobal(HostBytes));
        }

        public override bool IsInvalid => handle == 0;

        protected override bool ReleaseHandle()
        {
            Marshal.FreeHGlobal(handle);
            _factory.RecordNativeRelease();
            return true;
        }
    }
}
