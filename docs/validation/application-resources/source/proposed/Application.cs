// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides application behavior.</summary>
public class Application : Threading.DispatcherObject
{
    /// <summary>Stores the current.</summary>
    private static Application? _current;

    /// <summary>Stores the pages.</summary>
    private readonly Dictionary<string, Func<Window>> _pages = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Stores the registered windows.</summary>
    private readonly WindowCollection _windows = new();

    /// <summary>Stores the main window.</summary>
    private Window? _mainWindow;

    /// <summary>Stores whether application shutdown has started.</summary>
    private bool _shutdown;

    /// <summary>Stores the requested process exit code.</summary>
    private int _exitCode;

    /// <summary>Guards the one activation notification, including reentrant activation callbacks.</summary>
    private bool _activationStarted;

    /// <summary>Initializes a new instance of the <see cref="Application"/> class and publishes it before its derived constructor body runs.</summary>
    /// <exception cref="InvalidOperationException">An application already exists or the owner dispatcher has started shutdown.</exception>
    public Application()
    {
        VerifyAccess();
        if (Dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("Application construction requires a live owner dispatcher.");
        }

        PublishConstructedApplication();
    }

    /// <summary>Gets the application for the current application domain, or null before one is constructed.</summary>
    public static Application Current => Volatile.Read(ref _current)!;

    /// <summary>Gets or sets the main window.</summary>
    public Window MainWindow
    {
        get
        {
            VerifyAccess();
            return _mainWindow!;
        }

        set
        {
            VerifyAccess();
            _mainWindow = value;
        }
    }

    /// <summary>Gets or sets the startup uri.</summary>
    public Uri? StartupUri
    {
        get
        {
            VerifyAccess();
            return field;
        }

        set
        {
            VerifyAccess();
            field = value;
        }
    }

    /// <summary>Gets or sets the application resource scope from any thread.</summary>
    [Markup.Ambient]
    public ResourceDictionary Resources
    {
        get
        {
            var resources = Volatile.Read(ref field);
            if (resources is not null)
            {
                return resources;
            }

            resources = new();
            return Interlocked.CompareExchange(ref field, resources, null) ?? resources;
        }

        set
        {
            if (ReferenceEquals(Interlocked.Exchange(ref field, value), value))
            {
                return;
            }

            ResourceDictionary.NotifyChanged();
        }
    } = [];

    /// <summary>Gets the windows registered when shown after application activation.</summary>
    public WindowCollection Windows
    {
        get
        {
            VerifyAccess();
            return _windows;
        }
    }

    /// <summary>Gets or sets the condition that shuts down the application.</summary>
    public ShutdownMode ShutdownMode
    {
        get
        {
            VerifyAccess();
            return field;
        }

        set
        {
            VerifyAccess();
            if (!Enum.IsDefined(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            field = value;
        }
    } = ShutdownMode.OnLastWindowClose;

    /// <summary>Gets the constructed application when one is available.</summary>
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

    /// <summary>Finds a required application or merged resource. System-resource fallback is not yet implemented.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resource stored for the key.</returns>
    /// <exception cref="ResourceReferenceKeyNotFoundException">The key is absent from the application and merged scopes.</exception>
    public object FindResource(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        return Resources.TryGetValue(resourceKey, out var resource)
            ? resource
            : throw new ResourceReferenceKeyNotFoundException("The application resource key was not found.", resourceKey);
    }

    /// <summary>Finds an application or merged resource, or null. System-resource fallback is not yet implemented.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The stored resource, or null if the key is absent.</returns>
    public object? TryFindResource(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        return Resources.TryGetValue(resourceKey, out var resource) ? resource : null;
    }

    /// <summary>Performs the register page operation.</summary>
    /// <param name = "uri">The uri value.</param>
    /// <param name = "factory">The factory value.</param>
    public void RegisterPage(string uri, Func<Window> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        VerifyAccess();
        _pages.Add(uri, factory);
    }

    /// <summary>Performs the run operation.</summary>
    /// <returns>The operation result.</returns>
    public int Run()
    {
        Dispatcher.VerifyAccess();
        var dispatcher = Dispatcher;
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
        Dispatcher.VerifyAccess();
        MainWindow = window;
        return Run();
    }

    /// <summary>Performs the shutdown operation.</summary>
    public void Shutdown() => Shutdown(0);

    /// <summary>Closes every application window and completes the message loop.</summary>
    /// <param name="exitCode">The application exit code.</param>
    public void Shutdown(int exitCode)
    {
        VerifyAccess();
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

        CaptureCleanup(() => RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).Shutdown(), ref failure);
        failure?.Throw();
    }

    /// <summary>Notifies resources once for the constructed singleton on its owner dispatcher.</summary>
    /// <param name="application">The completed application on its owner dispatcher.</param>
    internal static void SetCurrent(Application application)
    {
        application.VerifyAccess();
        if (application.Dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("Application activation requires a live owner dispatcher.");
        }

        if (!ReferenceEquals(CurrentOrNull, application))
        {
            throw new InvalidOperationException("Only the constructed Application instance may be activated in an application domain.");
        }

        if (application._activationStarted)
        {
            return;
        }

        application._activationStarted = true;
        ResourceDictionary.NotifyChanged();
    }

    /// <summary>Checks the actual application owner without transferring dispatcher ownership.</summary>
    /// <param name="dispatcher">The admitted construction dispatcher.</param>
    /// <returns>Whether this application belongs to that exact dispatcher.</returns>
    internal bool IsOwnedBy(Threading.Dispatcher dispatcher) => ReferenceEquals(Dispatcher, dispatcher);

    /// <summary>Resolves the startup window before a host starts pumping frames.</summary>
    internal void PrepareMainWindow()
    {
        VerifyAccess();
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
        RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).Pump();
        VerifyAccess();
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
        VerifyAccess();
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
        VerifyAccess();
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

    /// <summary>Completes base initialization by publishing the singleton without invoking application or resource callbacks.</summary>
    /// <remarks>WPF-style Current visibility deliberately precedes the derived body; all base instance fields are initialized before this final construction operation.</remarks>
    private void PublishConstructedApplication()
    {
        if (Interlocked.CompareExchange(ref _current, this, null) is not null)
        {
            throw new InvalidOperationException("Only one Application instance may be created in an application domain.");
        }

        RPF.Presentation.ApplicationConstruction.CaptureConstructedApplication(this);
        ResourceDictionary.AdvanceVersion();
    }
}
