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
    private readonly Dictionary<string, Func<Window>> _pages = new(StringComparer.Ordinal);

    /// <summary>Stores the main window.</summary>
    private Window? _mainWindow;

    /// <summary>Gets the application activated after construction.</summary>
    public static Application Current => _current ?? throw new InvalidOperationException("No application has been activated.");

    /// <summary>Gets or sets the main window.</summary>
    public Window MainWindow { get => _mainWindow ?? throw new InvalidOperationException("No main window has been assigned."); set => _mainWindow = value; }

    /// <summary>Gets or sets the startup uri.</summary>
    public Uri? StartupUri { get; set; }

    /// <summary>Gets the resources.</summary>
    public ResourceDictionary Resources { get; } = [];

    /// <summary>Gets the activated application when one is available.</summary>
    internal static Application? CurrentOrNull => _current;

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
        RPF.Presentation.PresentationRuntime.ActivateApplication(this);
        if (_mainWindow is null)
        {
            var key = StartupUri?.OriginalString ?? throw new InvalidOperationException("StartupUri or MainWindow is required.");
            MainWindow = _pages.TryGetValue(key, out var factory) ? factory() : throw new InvalidOperationException($"No compiled page is registered for '{key}'.");
        }

        var dispatcher = Threading.Dispatcher.CurrentDispatcher;
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new Threading.DispatcherSynchronizationContext(dispatcher));
        try
        {
            MainWindow.Show();
            while (MainWindow.IsVisible)
            {
                dispatcher.Pump();
                MainWindow.PumpHost();
                Thread.Sleep(1);
            }
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
            dispatcher.InvokeShutdown();
        }

        return 0;
    }

    /// <summary>Performs the run operation.</summary>
    /// <param name = "window">The window value.</param>
    /// <returns>The operation result.</returns>
    public int Run(Window window)
    {
        MainWindow = window;
        return Run();
    }

    /// <summary>Performs the shutdown operation.</summary>
    public void Shutdown() => _mainWindow?.Close();

    /// <summary>Publishes an application after its constructor has completed.</summary>
    /// <param name="application">The fully constructed application.</param>
    internal static void SetCurrent(Application application)
    {
        _current = application;
        ResourceDictionary.NotifyChanged();
    }
}
