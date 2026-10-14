// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

/// <summary>Exercises actual SDK factory admission and real constructor-owned host cleanup in independent fresh processes.</summary>
internal static class BootstrapConstructionProbe
{
    /// <summary>The actual unmanaged bytes owned by each public host-boundary fixture.</summary>
    private const int HostBytes = 64;

    /// <summary>The genuine constructor-shown host count.</summary>
    private const int ConstructorHosts = 2;

    /// <summary>Runs one actual SDK/foundation construction scenario.</summary>
    /// <param name="scenario">The constructor-show-throw or caller-current scenario.</param>
    /// <returns>Zero only after every independent observable has passed.</returns>
    internal static int Run(string scenario)
    {
        if (scenario.StartsWith("caller-current", StringComparison.Ordinal))
        {
            return CallerCurrent(scenario == "caller-current-initialized");
        }

        var original = new InvalidOperationException("actual SDK derived constructor failure");
        var closing = new InvalidOperationException("later constructor window closing failure");
        var hosts = new HostFactory();
#if RPF_RUST_MEDIA
        RPF.Media.Rust.RustMediaProvider? media = null;
#endif
#if RPF_RUST_VIEWPORT
        RPF.Viewport.Rust.RustViewportProvider? viewport = null;
#endif
        Exception? observed = null;
        try
        {
            RPFBootstrap.Run(() =>
            {
                PresentationRuntime.HostFactory = hosts;
#if RPF_RUST_MEDIA
                media = RPF.Media.MediaServices.Provider as RPF.Media.Rust.RustMediaProvider
                    ?? throw new InvalidOperationException("Actual owned media provider missing before construction.");
#endif
#if RPF_RUST_VIEWPORT
                viewport = RPF.Presentation.ViewportServices.Provider as RPF.Viewport.Rust.RustViewportProvider
                    ?? throw new InvalidOperationException("Actual owned viewport provider missing before construction.");
#endif
                return new FailingApplication(original, closing);
            }, _ => throw new InvalidOperationException("A failed derived constructor reached markup initialization."));
        }
        catch (Exception error)
        {
            observed = error;
        }

        if (!ReferenceEquals(observed, original) || Application.Current is not FailingApplication owned ||
            owned.Windows.Count != 0 || hosts.Created != ConstructorHosts || hosts.Released != ConstructorHosts ||
            hosts.LiveBytes != 0 || !Dispatcher.CurrentDispatcher.HasShutdownFinished)
        {
            throw new InvalidOperationException("SDK failed to preserve the actual constructor error and retire all genuine published application hosts.", observed);
        }
#if RPF_RUST_MEDIA
        if (RPF.Media.MediaServices.Provider is not null || media is null || media.ActiveNativeClientThreads != 0)
        {
            throw new InvalidOperationException("Constructor failure leaked the SDK's actual lazy media provider ownership.");
        }
#endif
#if RPF_RUST_VIEWPORT
        if (RPF.Presentation.ViewportServices.Provider is not null || viewport is null || viewport.ActiveNativeClientThreads != 0)
        {
            throw new InvalidOperationException("Constructor failure leaked the SDK's actual lazy viewport provider ownership.");
        }
#endif
        Console.WriteLine("PASS: actual SDK derived constructor hosts released despite Closing failure; constructor exception and owned provider cleanup retained.");
        return 0;
    }

    /// <summary>Rejects an existing caller-owned Current before SDK initialization or cleanup can touch its dispatcher, hosts or providers.</summary>
    /// <param name="initialized">Whether an earlier actual bootstrap initialization owns defaults on this caller's dispatcher.</param>
    /// <returns>Zero only after untouched caller ownership and explicit caller cleanup have passed.</returns>
    private static int CallerCurrent(bool initialized)
    {
        if (initialized)
        {
            RPFBootstrap.Initialize();
        }

        var hosts = new HostFactory();
        PresentationRuntime.HostFactory = hosts;
        var caller = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var window = new Window();
        window.Show();
#if RPF_RUST_MEDIA
        var media = initialized
            ? RPF.Media.MediaServices.Provider as RPF.Media.Rust.RustMediaProvider
                ?? throw new InvalidOperationException("Earlier actual media initialization was missing.")
            : new RPF.Media.Rust.RustMediaProvider();
        RPF.Media.MediaServices.Provider = media;
#endif
#if RPF_RUST_VIEWPORT
        var viewport = initialized
            ? RPF.Presentation.ViewportServices.Provider as RPF.Viewport.Rust.RustViewportProvider
                ?? throw new InvalidOperationException("Earlier actual viewport initialization was missing.")
            : new RPF.Viewport.Rust.RustViewportProvider();
        RPF.Presentation.ViewportServices.Provider = viewport;
#endif
        var factoryEntered = false;
        Exception? observed = null;
        try
        {
            RPFBootstrap.Run(() =>
            {
                factoryEntered = true;
                return new Application();
            }, _ => throw new InvalidOperationException("Rejected caller-owned invocation initialized markup."));
        }
        catch (InvalidOperationException error)
        {
            observed = error;
        }

        var preserved = observed is not null && !factoryEntered && ReferenceEquals(Application.Current, caller) &&
            ReferenceEquals(PresentationRuntime.HostFactory, hosts) && window.IsVisible && hosts.Released == 0 &&
            hosts.LiveBytes == HostBytes && !Dispatcher.CurrentDispatcher.HasShutdownStarted;
#if RPF_RUST_MEDIA
        preserved &= ReferenceEquals(RPF.Media.MediaServices.Provider, media) && media.ActiveNativeClientThreads == 0;
#endif
#if RPF_RUST_VIEWPORT
        preserved &= ReferenceEquals(RPF.Presentation.ViewportServices.Provider, viewport) && viewport.ActiveNativeClientThreads == 0;
#endif
        caller.Shutdown();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
#if RPF_RUST_MEDIA
        media.DisposeAsync().AsTask().GetAwaiter().GetResult();
        RPF.Media.MediaServices.Provider = null;
#endif
#if RPF_RUST_VIEWPORT
        viewport.DisposeAsync().AsTask().GetAwaiter().GetResult();
        RPF.Presentation.ViewportServices.Provider = null;
#endif
        if (!preserved || hosts.Released != 1 || hosts.LiveBytes != 0)
        {
            throw new InvalidOperationException("SDK touched existing caller ownership before admission, or caller cleanup did not release its host.", observed);
        }

        Console.WriteLine("PASS: actual caller-owned Current, host, live dispatcher and providers preserved until explicit caller cleanup.");
        return 0;
    }

    /// <summary>Shows actual windows in a genuine derived constructor before throwing its original exception.</summary>
    private sealed class FailingApplication : Application
    {
        /// <summary>Initializes a new instance of the <see cref="FailingApplication"/> class.</summary>
        /// <param name="original">The actual derived constructor exception.</param>
        /// <param name="closing">The independent later window callback failure.</param>
        internal FailingApplication(Exception original, Exception closing)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var first = new Window();
            first.Closing += (_, _) => throw closing;
            first.Show();
            new Window().Show();
            throw original;
        }
    }

    /// <summary>Creates hosts that own independently allocated unmanaged memory behind the actual public presentation boundary.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <summary>The actual created host count.</summary>
        private int _created;

        /// <summary>The actual freed host count.</summary>
        private int _released;

        /// <summary>Gets the actual created host count.</summary>
        internal int Created => Volatile.Read(ref _created);

        /// <summary>Gets the actual released host count.</summary>
        internal int Released => Volatile.Read(ref _released);

        /// <summary>Gets actual outstanding unmanaged bytes.</summary>
        internal int LiveBytes => checked((Created - Released) * HostBytes);

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            var host = new Host(this);
            _ = Interlocked.Increment(ref _created);
            return host;
        }

        /// <summary>Records a host only after its genuine unmanaged allocation has been freed.</summary>
        internal void RecordRelease() => _ = Interlocked.Increment(ref _released);
    }

    /// <summary>Owns real unmanaged bytes until actual Window shutdown disposes its host.</summary>
    private sealed class Host : IWindowHost
    {
        /// <summary>The independently observed allocation counter.</summary>
        private readonly HostFactory _factory;

        /// <summary>The genuine unmanaged allocation.</summary>
        private nint _allocation = Marshal.AllocHGlobal(HostBytes);

        /// <summary>Initializes a new instance of the <see cref="Host"/> class.</summary>
        /// <param name="factory">The actual allocation counter.</param>
        internal Host(HostFactory factory) => _factory = factory;

        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump() { }

        /// <inheritdoc/>
        public void Invalidate() { }

        /// <inheritdoc/>
        public void Dispose()
        {
            var allocation = Interlocked.Exchange(ref _allocation, 0);
            if (allocation == 0)
            {
                return;
            }

            Marshal.FreeHGlobal(allocation);
            _factory.RecordRelease();
            IsOpen = false;
        }
    }
}
