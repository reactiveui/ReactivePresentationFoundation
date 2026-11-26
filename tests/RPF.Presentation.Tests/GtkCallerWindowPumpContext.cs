// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Owns a real application and window with a counting presentation host.</summary>
internal sealed class GtkCallerWindowPumpContext : IDisposable
{
    /// <summary>The isolated singleton slot.</summary>
    private readonly FieldInfo _current = typeof(Application).GetField(nameof(_current), BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>The previous application.</summary>
    private readonly object? _previous;

    /// <summary>The previous host factory.</summary>
    private readonly IPresentationHostFactory? _previousFactory = PresentationRuntime.HostFactory;

    /// <summary>The counting host.</summary>
    private readonly CountingHost _host = new();

    /// <summary>The real application.</summary>
    private readonly Application _application;

    /// <summary>The real application window.</summary>
    private readonly Window _window = new();

    /// <summary>Initializes a new instance of the <see cref="GtkCallerWindowPumpContext"/> class.</summary>
    internal GtkCallerWindowPumpContext()
    {
        _previous = _current.GetValue(null);
        _current.SetValue(null, null);
        _application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(_application);
        PresentationRuntime.HostFactory = new CountingFactory(_host);
    }

    /// <summary>Gets the number of actual host pumps.</summary>
    internal int PumpCount => _host.PumpCount;

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            _window.Close();
            _application.Shutdown();
        }
        finally
        {
            _host.Dispose();
            PresentationRuntime.HostFactory = _previousFactory;
            _current.SetValue(null, _previous);
        }
    }

    /// <summary>Shows the window after the test's shutdown handler has subscribed.</summary>
    internal void Show() => _window.Show();

    /// <summary>Creates the counting host.</summary>
    /// <param name="host">The host to return.</param>
    private sealed class CountingFactory(CountingHost host) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => host;
    }

    /// <summary>Counts native host pumps while preserving ordinary window lifetime.</summary>
    private sealed class CountingHost : IWindowHost
    {
        /// <summary>Gets the actual pump count.</summary>
        public int PumpCount { get; private set; }

        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Pump() => PumpCount++;

        /// <inheritdoc />
        public void Invalidate() { }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }
}
