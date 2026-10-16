// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Runs an application on frames supplied by the platform UI loop.</summary>
public sealed class ApplicationSession : IDisposable
{
    /// <summary>Stores the application owned by this session.</summary>
    private readonly Application _application;

    /// <summary>Stores the application UI dispatcher.</summary>
    private readonly System.Windows.Threading.Dispatcher _dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;

    /// <summary>Stores the synchronization context to restore on shutdown.</summary>
    private readonly SynchronizationContext? _previousContext = SynchronizationContext.Current;

    /// <summary>Stores the context used while the application runs.</summary>
    private readonly System.Windows.Threading.DispatcherSynchronizationContext _context;

    /// <summary>Guards repeated session shutdown.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="ApplicationSession"/> class.</summary>
    /// <param name="application">The initialized application.</param>
    internal ApplicationSession(Application application)
    {
        _application = application;
        _context = new(_dispatcher);
        Sequencer = new RPF.Threading.DispatcherSequencer(_dispatcher);
    }

    /// <summary>Gets the UI dispatcher used by application callbacks and sequencers.</summary>
    public System.Windows.Threading.Dispatcher Dispatcher => _dispatcher;

    /// <summary>Gets the sequencer that schedules reactive work on the platform UI thread.</summary>
    public ReactiveUI.Primitives.Concurrency.ISequencer Sequencer { get; }

    /// <summary>Gets the application exit code retained after shutdown.</summary>
    public int ExitCode => _application.ExitCode;

    /// <summary>Processes queued callbacks and one frame for every open window.</summary>
    /// <returns>Whether the platform should schedule another application frame.</returns>
    public bool Pump()
    {
        _dispatcher.VerifyAccess();
        if (Volatile.Read(ref _disposed) != 0)
        {
            return false;
        }

        _dispatcher.Pump();
        _application.PumpWindows();
        if (!_application.IsShutdown)
        {
            return true;
        }

        Dispose();
        return false;
    }

    /// <summary>Shuts down the application with an explicit exit code.</summary>
    /// <param name="exitCode">The requested process or host exit code.</param>
    public void Shutdown(int exitCode)
    {
        _dispatcher.VerifyAccess();
        if (!_application.IsShutdown)
        {
            BrowserRuntimeRegistry.For(_dispatcher).VerifyNoPresentingDialogs(null);
        }

        try
        {
            _application.Shutdown(exitCode);
        }
        finally
        {
            Dispose();
        }
    }

    /// <summary>Closes application windows and restores the previous UI context.</summary>
    public void Dispose()
    {
        _dispatcher.VerifyAccess();
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        BrowserRuntimeRegistry.For(_dispatcher).VerifyNoPresentingDialogs(null);
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            _application.Shutdown(_application.ExitCode);
        }
        finally
        {
            try
            {
                _dispatcher.Pump();
            }
            finally
            {
                try
                {
                    _dispatcher.InvokeShutdown();
                }
                finally
                {
                    if (ReferenceEquals(SynchronizationContext.Current, _context))
                    {
                        SynchronizationContext.SetSynchronizationContext(_previousContext);
                    }
                }
            }
        }
    }

    /// <summary>Shows the resolved startup window without entering a blocking loop.</summary>
    internal void Start()
    {
        _dispatcher.VerifyAccess();
        _application.PrepareMainWindow();
        SynchronizationContext.SetSynchronizationContext(_context);
        _application.MainWindow.Show();
    }
}
