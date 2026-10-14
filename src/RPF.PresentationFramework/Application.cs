// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides application behavior.</summary>
public class Application
{
    /// <summary>Stores the current.</summary>
    private static Application? _current;

    /// <summary>Stores the pages.</summary>
    private readonly Dictionary<string, Func<Window>> _pages = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Stores the registered windows.</summary>
    private readonly WindowCollection _windows = new();

    /// <summary>Stores the application dispatcher.</summary>
    private readonly Threading.Dispatcher _dispatcher = Threading.Dispatcher.CurrentDispatcher;

    /// <summary>Stores the main window.</summary>
    private Window? _mainWindow;

    /// <summary>Stores whether application shutdown has started.</summary>
    private bool _shutdown;

    /// <summary>Stores the requested process exit code.</summary>
    private int _exitCode;

    /// <summary>Initializes a new instance of the <see cref="Application"/> class and publishes it before derived construction.</summary>
    /// <exception cref="InvalidOperationException">An application already exists or the owner dispatcher has started shutdown.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "StyleSharp",
        "SST2403",
        Justification = "The requested construction contract intentionally publishes Application.Current from the base constructor after all base fields and property initializers are ready. " +
            "Derived constructors must observe that exact current instance; derived members may still be initializing. This constructor contains only this explicit intentional CAS escape.")]
    public Application()
    {
        _dispatcher.VerifyAccess();
        if (_dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("Application construction requires a live owner dispatcher.");
        }

        // Base fields and property initializers are ready; this construction contract intentionally
        // makes Current available to derived construction, whose members may still be initializing.
        var previous = Interlocked.CompareExchange(ref _current, this, null);
        if (previous is not null)
        {
            throw new InvalidOperationException("Only one Application instance may be created in an application domain.");
        }

        ResourceDictionary.NotifyChanged();
    }

    /// <summary>Gets the application published by its base constructor for the current application domain.</summary>
    public static Application Current => Volatile.Read(ref _current) ?? throw new InvalidOperationException("No application has been constructed.");

    /// <summary>Gets or sets the main window.</summary>
    public Window MainWindow { get => _mainWindow ?? throw new InvalidOperationException("No main window has been assigned."); set => _mainWindow = value; }

    /// <summary>Gets or sets the startup uri.</summary>
    public Uri? StartupUri { get; set; }

    /// <summary>Gets the resources.</summary>
    public ResourceDictionary Resources { get; } = [];

    /// <summary>Gets the windows registered when shown, including during derived application construction.</summary>
    public WindowCollection Windows => _windows;

    /// <summary>Gets or sets the condition that shuts down the application.</summary>
    public ShutdownMode ShutdownMode
    {
        get => field;
        set
        {
            _dispatcher.VerifyAccess();
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
        }
    } = ShutdownMode.OnLastWindowClose;

    /// <summary>Gets the activated application when one is available.</summary>
    internal static Application? CurrentOrNull => Volatile.Read(ref _current);

    /// <summary>Gets whether application shutdown has started.</summary>
    internal bool IsShutdown => _shutdown;

    /// <summary>Gets the requested application exit code.</summary>
    internal int ExitCode => _exitCode;

    /// <summary>Loads compiled markup into an existing component.</summary>
    /// <param name="component">The existing component.</param>
    /// <param name="resourceLocator">The component resource URI.</param>
    public static void LoadComponent(object component, Uri resourceLocator)
    {
        ArgumentNullException.ThrowIfNull(component);
        ArgumentNullException.ThrowIfNull(resourceLocator);
        var loader = RPF.Presentation.PresentationRuntime.ComponentLoader
            ?? throw new InvalidOperationException("No compiled component loader has been registered.");
        loader.LoadComponent(component, resourceLocator);
    }

    /// <summary>Performs the register page operation.</summary>
    /// <param name = "uri">The uri value.</param>
    /// <param name = "factory">The factory value.</param>
    public void RegisterPage(string uri, Func<Window> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _pages.Add(uri, factory);
    }

    /// <summary>Performs the run operation.</summary>
    /// <returns>The operation result.</returns>
    public int Run()
    {
        _dispatcher.VerifyAccess();
        var dispatcher = Threading.Dispatcher.CurrentDispatcher;
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new Threading.DispatcherSynchronizationContext(dispatcher));
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            PrepareMainWindow();
            MainWindow.Show();
            while (!_shutdown)
            {
                dispatcher.Pump();
                PumpWindows();

                Thread.Sleep(1);
            }
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
            CaptureCleanup(() => Shutdown(_exitCode), ref failure);
            CaptureCleanup(dispatcher.Pump, ref failure);
            CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
        }

        failure?.Throw();
        return _exitCode;
    }

    /// <summary>Performs the run operation.</summary>
    /// <param name = "window">The window value.</param>
    /// <returns>The operation result.</returns>
    public int Run(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        _dispatcher.VerifyAccess();
        MainWindow = window;
        return Run();
    }

    /// <summary>Performs the shutdown operation.</summary>
    public void Shutdown() => Shutdown(0);

    /// <summary>Closes every application window and completes the message loop.</summary>
    /// <param name="exitCode">The application exit code.</param>
    public void Shutdown(int exitCode)
    {
        _dispatcher.VerifyAccess();
        if (_shutdown)
        {
            return;
        }

        _shutdown = true;
        _exitCode = exitCode;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        foreach (Window window in _windows.Snapshot())
        {
            try
            {
                window.CloseForShutdown();
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Verifies idempotent activation of the application already published by its base constructor.</summary>
    /// <param name="application">The current application on its owner dispatcher.</param>
    internal static void SetCurrent(Application application)
    {
        application._dispatcher.VerifyAccess();
        if (!ReferenceEquals(CurrentOrNull, application))
        {
            throw new InvalidOperationException("Only the current application may be activated.");
        }

        ResourceDictionary.NotifyChanged();
    }

    /// <summary>Checks the actual application owner without transferring dispatcher ownership.</summary>
    /// <param name="dispatcher">The admitted construction dispatcher.</param>
    /// <returns>Whether this application belongs to that exact dispatcher.</returns>
    internal bool IsOwnedBy(Threading.Dispatcher dispatcher) => ReferenceEquals(_dispatcher, dispatcher);

    /// <summary>Resolves the startup window before a host starts pumping frames.</summary>
    internal void PrepareMainWindow()
    {
        _dispatcher.VerifyAccess();
        RPF.Presentation.PresentationRuntime.ActivateApplication(this);
        if (_mainWindow is not null)
        {
            return;
        }

        var key = StartupUri?.OriginalString ?? throw new InvalidOperationException("StartupUri or MainWindow is required.");
        MainWindow = _pages.TryGetValue(key, out var factory) ? factory() : throw new InvalidOperationException($"No compiled page is registered for '{key}'.");
    }

    /// <summary>Pumps each registered window once on the application thread.</summary>
    internal void PumpWindows()
    {
        _dispatcher.VerifyAccess();
        foreach (Window window in _windows.Snapshot())
        {
            if (!_shutdown)
            {
                window.PumpHost();
            }
        }
    }

    /// <summary>Registers a window after construction and host initialization.</summary>
    /// <param name="window">The window.</param>
    internal void RegisterWindow(Window window)
    {
        _dispatcher.VerifyAccess();
        if (_shutdown)
        {
            throw new InvalidOperationException("The application has shut down.");
        }

        _windows.Add(window);
        _mainWindow ??= window;
    }

    /// <summary>Removes a closed window and evaluates the shutdown policy.</summary>
    /// <param name="window">The window.</param>
    internal void UnregisterWindow(Window window)
    {
        _dispatcher.VerifyAccess();
        _windows.Remove(window);
        if (_shutdown)
        {
            return;
        }

        var shouldShutdown = ShutdownMode switch
        {
            ShutdownMode.OnMainWindowClose => ReferenceEquals(_mainWindow, window),
            ShutdownMode.OnLastWindowClose => _windows.Count == 0,
            _ => false,
        };
        if (!shouldShutdown)
        {
            return;
        }

        Shutdown();
    }

    /// <summary>Attempts one cleanup operation while preserving the first failure.</summary>
    /// <param name="cleanup">The independent cleanup operation.</param>
    /// <param name="failure">The first captured failure, when any.</param>
    private static void CaptureCleanup(Action cleanup, ref System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }
}
