// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows;

/// <summary>Provides application behavior.</summary>
public partial class Application : Threading.DispatcherObject
{
    /// <summary>Stores the current.</summary>
    private static Application _current;

    /// <summary>Stores the pages.</summary>
    private readonly Dictionary<string, Func<Window>> _pages = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Stores the registered windows.</summary>
    private readonly WindowCollection _windows = new();

    /// <summary>Reserves constructor ordering without invoking a partly constructed application.</summary>
    private readonly Threading.DispatcherOperation _startupOperation;

    /// <summary>Stores the main window.</summary>
    private Window _mainWindow;

    /// <summary>Stores whether application shutdown has started.</summary>
    private bool _shutdown;

    /// <summary>Records the single admitted blocking or external host.</summary>
    private bool _hostStarted;

    /// <summary>Whether the blocking application run owns dispatcher shutdown.</summary>
    private bool _runOwnsDispatcher;

    /// <summary>Stores the application startup subscribers.</summary>
    private StartupEventHandler _startup;

    /// <summary>Stores the explicitly supplied host window until queued startup.</summary>
    private Window _startupWindow;

    /// <summary>Stores the application exit subscribers.</summary>
    private ExitEventHandler _exit;

    /// <summary>Stores the requested process exit code.</summary>
    private int _exitCode;

    /// <summary>Retains an automatic shutdown request until the active browser pump returns.</summary>
    private Window _deferredAutomaticShutdownWindow;

    /// <summary>Registers the dictionary converters when the application type initializes.</summary>
    static Application() => ResourceDictionaryConverterState.Initialize();

    /// <summary>Initializes a new instance of the <see cref="Application"/> class without publishing it during construction.</summary>
    /// <exception cref="InvalidOperationException">An application already exists or the owner dispatcher has started shutdown.</exception>
    public Application()
    {
        VerifyAccess();
        if (Dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("Application construction requires a live owner dispatcher.");
        }

        SyncMergedDictionaries(Resources);

        if (CurrentOrNull is null)
        {
            Dispatcher.UnhandledException += OnDispatcherUnhandledException;

            // RPF publishes applications after construction. Reserve the original queue
            // sequence now, but keep startup ineligible during derived construction.
            _startupOperation = Dispatcher.BeginInvoke(StartupCallback, Threading.DispatcherPriority.Inactive);
            return;
        }

        throw new InvalidOperationException("Only one Application instance may be created in an application domain.");
    }

    /// <summary>Occurs when the application starts.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical StartupEventHandler delegate identity.")]
    [SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical StartupEventHandler delegate identity.")]
    public event StartupEventHandler Startup
    {
        add
        {
            VerifyAccess();
            _startup += value;
        }

        remove
        {
            VerifyAccess();
            _startup -= value;
        }
    }

    /// <summary>Occurs when the application exits.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "Pinned WPF metadata requires the canonical ExitEventHandler delegate identity.")]
    [SuppressMessage("Design", "SST2304", Justification = "Pinned WPF metadata requires the canonical ExitEventHandler delegate identity.")]
    public event ExitEventHandler Exit
    {
        add
        {
            VerifyAccess();
            _exit += value;
        }

        remove
        {
            VerifyAccess();
            _exit -= value;
        }
    }

    /// <summary>Gets the application activated after construction for the current application domain.</summary>
    public static Application Current => Volatile.Read(ref _current) ?? throw new InvalidOperationException("No application has been activated.");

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
    public Uri StartupUri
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

            OnResourcesAssigned(value);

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

    /// <summary>Gets the activated application when one is available.</summary>
    internal static Application CurrentOrNull => Volatile.Read(ref _current);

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
        var path = RPF.Presentation.CompiledRoots.SplitLocator(resourceLocator.IsAbsoluteUri ? resourceLocator.AbsolutePath : resourceLocator.OriginalString, out var assemblyName);
        if (RPF.Presentation.CompiledRoots.TryInitialize(component, assemblyName, path))
        {
            return;
        }

        var loader = RPF.Presentation.PresentationRuntime.ComponentLoader
            ?? throw new InvalidOperationException("No compiled component loader has been registered.");
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            throw RPF.Presentation.CompiledMarkupSupport.ReflectionRequired("Loading a component from compiled markup");
        }

        loader.LoadComponent(component, resourceLocator);
    }

    /// <summary>Finds a required application or merged resource. System-resource fallback is not yet implemented.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resource stored for the key.</returns>
    /// <exception cref="ResourceReferenceKeyNotFoundException">The key is absent from the application and merged scopes.</exception>
    public object FindResource(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        return TryFindResource(resourceKey) ?? throw new ResourceReferenceKeyNotFoundException("The application resource key was not found.", resourceKey);
    }

    /// <summary>Finds an application or merged resource, else the value of a system color key, or null. The other system resource keys are not resolved yet.</summary>
    /// <param name="resourceKey">The resource key.</param>
    /// <returns>The resource, or null if the key is absent.</returns>
    public object TryFindResource(object resourceKey)
    {
        ArgumentNullException.ThrowIfNull(resourceKey);
        if (Resources.TryGetValue(resourceKey, out var resource))
        {
            return resource;
        }

        return ThemeResources.TryFind(resourceKey, out var themeResource) ? themeResource : (resourceKey as ISystemResourceKey)?.Resource;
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
    public int Run() => Run(null);

    /// <summary>Runs the application with an optional startup window.</summary>
    /// <param name="window">The optional window to show.</param>
    /// <returns>The application exit code.</returns>
    public int Run(Window window)
    {
        Dispatcher.VerifyAccess();
        window?.VerifyAccess();
        AdmitHost();
        _runOwnsDispatcher = true;
        var dispatcher = Dispatcher;
        dispatcher.DeferShutdownCompletion();
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new Threading.DispatcherSynchronizationContext(dispatcher));
        System.Runtime.ExceptionServices.ExceptionDispatchInfo failure = null;
        try
        {
            CreateParkingWindow();
            StartHost(window);
            var eventLoop = RegisterPresentationWait(dispatcher);
            while (!_shutdown && !dispatcher.HasShutdownStarted)
            {
                dispatcher.Pump();
                ThrowParkingFailure();
                if (!_shutdown && !dispatcher.HasShutdownStarted)
                {
                    PumpWindows();
                    if (eventLoop is null)
                    {
                        Thread.Sleep(1);
                    }
                    else if (!_shutdown && !dispatcher.HasShutdownStarted)
                    {
                        WaitForPresentationWork(dispatcher, eventLoop);
                    }
                }
            }
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
        finally
        {
            dispatcher.SetPresentationWake(null);
            CaptureCleanup(ThrowParkingFailure, ref failure);
            CaptureCleanup(CompleteParkingShutdown, ref failure);
            CaptureCleanup(CompleteRunShutdown, ref failure);
            CaptureCleanup(ThrowParkingFailure, ref failure);
            CaptureCleanup(dispatcher.Pump, ref failure);
            CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
            CaptureCleanup(dispatcher.ReleaseShutdownCompletion, ref failure);
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }

        failure?.Throw();
        return _exitCode;
    }

    /// <summary>Performs the shutdown operation.</summary>
    public void Shutdown() => Shutdown(0);

    /// <summary>Closes every application window and completes the message loop.</summary>
    /// <param name="exitCode">The application exit code.</param>
    public void Shutdown(int exitCode)
    {
        VerifyAccess();
        if (_shutdown || _parkingShutdownPending)
        {
            return;
        }

        if (_parkingSessionDepth != 0)
        {
            AdmitParkingShutdown(exitCode);
            return;
        }

        ShutdownCore(exitCode);
    }

    /// <summary>Publishes a completed application on its owner dispatcher, preserving same-instance activation.</summary>
    /// <param name="application">The completed application on its owner dispatcher.</param>
    internal static void SetCurrent(Application application)
    {
        application.VerifyAccess();
        if (application.Dispatcher.HasShutdownStarted)
        {
            throw new InvalidOperationException("Application activation requires a live owner dispatcher.");
        }

        var previous = Interlocked.CompareExchange(ref _current, application, null);
        if (previous is not null)
        {
            if (!ReferenceEquals(previous, application))
            {
                throw new InvalidOperationException("Only one Application instance may be activated in an application domain.");
            }

            return;
        }

        ResourceDictionary.NotifyChanged();
    }

    /// <summary>Attempts one cleanup operation while preserving the first failure.</summary>
    /// <param name="cleanup">The independent cleanup operation.</param>
    /// <param name="failure">The first captured failure, when any.</param>
    internal static void CaptureCleanup(Action cleanup, ref System.Runtime.ExceptionServices.ExceptionDispatchInfo failure)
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

    /// <summary>Checks the actual application owner without transferring dispatcher ownership.</summary>
    /// <param name="dispatcher">The admitted construction dispatcher.</param>
    /// <returns>Whether this application belongs to that exact dispatcher.</returns>
    internal bool IsOwnedBy(Threading.Dispatcher dispatcher) => ReferenceEquals(Dispatcher, dispatcher);

    /// <summary>Rejects invalid hosts before their context or cleanup ownership changes.</summary>
    internal void AdmitHost()
    {
        VerifyAccess();
        if (_shutdown || Dispatcher.HasShutdownStarted || _hostStarted)
        {
            throw new InvalidOperationException("Application hosting requires a live application with no previous host.");
        }

        _hostStarted = true;
    }

    /// <summary>Publishes under the installed host context and admits reserved startup work.</summary>
    /// <param name="window">The optional explicitly supplied startup window.</param>
    internal void StartHost(Window window)
    {
        _mainWindow ??= window;
        _startupWindow = window;
        RPF.Presentation.PresentationRuntime.ActivateApplication(this);

        // Activation notifications must complete before startup becomes eligible.
        // Priority changes preserve the constructor's original FIFO sequence.
        _startupOperation.Priority = Threading.DispatcherPriority.Send;
    }

    /// <summary>Pumps each registered window once on the application thread.</summary>
    internal void PumpWindows()
    {
        RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).Pump();
        VerifyAccess();
        PumpParkingWindow();
        CompleteDeferredAutomaticShutdown();
        System.Windows.Interop.HwndSource.PumpNativeWindows();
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

    /// <summary>Checks automatic shutdown before a window or its owned windows commit close.</summary>
    /// <param name="window">The window whose close would include its owned windows.</param>
    internal void VerifyWindowCloseAllowed(Window window)
    {
        VerifyAccess();
        if (_shutdown)
        {
            return;
        }

        if (ShutdownMode == ShutdownMode.OnMainWindowClose)
        {
            if (_mainWindow is null || !ClosesWith(_mainWindow, window))
            {
                return;
            }
        }
        else if (ShutdownMode == ShutdownMode.OnLastWindowClose)
        {
            foreach (var registered in _windows.Snapshot())
            {
                if (!ClosesWith(registered, window))
                {
                    return;
                }
            }
        }
        else
        {
            return;
        }

        RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).VerifyNoPresentingDialogs(null);
    }

    /// <summary>Removes a closed window and evaluates the shutdown policy.</summary>
    /// <param name="window">The window.</param>
    internal void UnregisterWindow(Window window)
    {
        VerifyAccess();
        _windows.Remove(window);
        if (_shutdown || !ShouldShutdownFor(window))
        {
            return;
        }

        if (RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).HasPresentingDialogs)
        {
            _deferredAutomaticShutdownWindow = window;
            return;
        }

        Shutdown();
    }

    /// <summary>Removes a retired native window without initiating managed application shutdown.</summary>
    /// <param name="window">The window whose dispatcher is retiring resources.</param>
    internal void UnregisterWindowForDispatcherShutdown(Window window)
    {
        VerifyAccess();
        _windows.Remove(window);
    }

    /// <summary>Raises the application startup event on the owner dispatcher.</summary>
    /// <param name="e">The event data passed to the startup subscribers.</param>
    protected virtual void OnStartup(StartupEventArgs e)
    {
        VerifyAccess();
        var handler = _startup;
        handler?.Invoke(this, e);
    }

    /// <summary>Raises the application exit event on the owner dispatcher.</summary>
    /// <param name="e">The exit event data.</param>
    protected virtual void OnExit(ExitEventArgs e)
    {
        VerifyAccess();
        var handler = _exit;
        handler?.Invoke(this, e);
    }

    /// <summary>Checks whether an accepted close also closes an owned descendant.</summary>
    /// <param name="window">The potentially affected window.</param>
    /// <param name="closing">The root of the close operation.</param>
    /// <returns>Whether the window closes with the root.</returns>
    private static bool ClosesWith(Window window, Window closing)
    {
        for (Window current = window; current is not null; current = current.Owner)
        {
            if (ReferenceEquals(current, closing))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Raises startup once before resolving or showing default content.</summary>
    private void StartupCallback()
    {
        if (_shutdown)
        {
            return;
        }

        var args = new StartupEventArgs();
        OnStartup(args);
        if (!args.PerformDefaultAction)
        {
            return;
        }

        PrepareMainWindow(_startupWindow);
    }

    /// <summary>Resolves and shows startup content during actual dispatcher processing.</summary>
    /// <param name="window">The optional explicitly supplied startup window.</param>
    private void PrepareMainWindow(Window window)
    {
        if (_shutdown)
        {
            return;
        }

        window ??= _mainWindow;
        if (window is null && StartupUri is { } uri)
        {
            window = CreateStartupWindow(uri);
            _mainWindow ??= window;
        }

        if (_shutdown)
        {
            return;
        }

        window?.Show();
    }

    /// <summary>Completes a callback-induced shutdown only after browser pumping has returned.</summary>
    private void CompleteDeferredAutomaticShutdown()
    {
        if (_deferredAutomaticShutdownWindow is not { } window)
        {
            return;
        }

        _deferredAutomaticShutdownWindow = null;
        if (_shutdown || !ShouldShutdownFor(window))
        {
            return;
        }

        Shutdown();
    }

    /// <summary>Evaluates the current automatic lifetime policy for a closed window.</summary>
    /// <param name="window">The window whose close requested shutdown.</param>
    /// <returns>Whether the current policy still requires shutdown.</returns>
    private bool ShouldShutdownFor(Window window) => ShutdownMode switch
    {
        ShutdownMode.OnMainWindowClose => ReferenceEquals(_mainWindow, window),
        ShutdownMode.OnLastWindowClose => _windows.Count == 0,
        _ => false,
    };
}
