// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Threading;

namespace System.Windows;

/// <summary>
/// Raises <see cref="SystemParameters.StaticPropertyChanged"/>. WPF learns about a changed setting from a window message; without one,
/// the settings that can change are read once a second while anyone listens, and at once when the host reports a change. Every listener
/// is called on the thread it subscribed on when that thread has a dispatcher.
/// </summary>
internal static class SystemParameterChanges
{
    /// <summary>Guards the listeners and the watcher.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The time between two reads of the settings while there are listeners.</summary>
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(1);

    /// <summary>The listeners in the order they subscribed.</summary>
    private static readonly List<Listener> Listeners = [];

    /// <summary>The timer that reads the settings while there are listeners.</summary>
    private static Timer? _watcher;

    /// <summary>Adds a listener and starts watching the settings.</summary>
    /// <param name="handler">The handler.</param>
    /// <param name="sender">The sender the handler is called with: null for the static event, as in WPF.</param>
    internal static void Add(PropertyChangedEventHandler? handler, object? sender)
    {
        if (handler is null)
        {
            return;
        }

        lock (Gate)
        {
            Listeners.Add(new(handler, sender, Dispatcher.FromThread(Thread.CurrentThread)));
            _watcher ??= new(static _ => NotifySettingsChanged(), null, WatchInterval, WatchInterval);
        }
    }

    /// <summary>Removes a listener and stops watching the settings when it was the last one.</summary>
    /// <param name="handler">The handler.</param>
    internal static void Remove(PropertyChangedEventHandler? handler)
    {
        Timer? retired = null;
        lock (Gate)
        {
            var index = Listeners.FindLastIndex(listener => listener.Handler == handler);
            if (index < 0)
            {
                return;
            }

            Listeners.RemoveAt(index);
            if (Listeners.Count == 0)
            {
                retired = _watcher;
                _watcher = null;
            }
        }

        retired?.Dispose();
    }

    /// <summary>Reads the settings that can change and tells the listeners and the resource references about the ones that did.</summary>
    internal static void NotifySettingsChanged()
    {
        List<string> names = [];
        var highContrastChanged = SystemHighContrast.Refresh();
        var metricsChanged = SystemMetrics.Refresh(names);
        if (!highContrastChanged && !metricsChanged)
        {
            return;
        }

        if (metricsChanged)
        {
            SystemMetrics.Apply();
        }

        if (highContrastChanged)
        {
            SystemColorPalette.NotifyHighContrastChanged();

            // High contrast turns the visual style off, which selects other theme dictionaries.
            SystemResources.OnThemeChanged();
            names.Insert(0, nameof(SystemParameters.HighContrast));
        }

        Listener[] listeners;
        lock (Gate)
        {
            _ = Listeners.RemoveAll(static listener => listener.Dispatcher is { HasShutdownStarted: true });
            listeners = [.. Listeners];
        }

        HashSet<Dispatcher> dispatchers = [];
        foreach (var listener in listeners)
        {
            foreach (var name in names)
            {
                var args = new PropertyChangedEventArgs(name);
                Run(listener.Dispatcher, () => listener.Handler(listener.Sender, args));
            }

            if (listener.Dispatcher is { } dispatcher)
            {
                _ = dispatchers.Add(dispatcher);
            }
        }

        // The resource references of each thread are refreshed on that thread; a thread nobody listens on refreshes with its next lookup.
        ResourceDictionary.AdvanceVersion();
        foreach (var dispatcher in dispatchers)
        {
            Run(dispatcher, ResourceDictionary.NotifyChanged);
        }
    }

    /// <summary>Runs an action on the thread of a dispatcher: at once when that is the current thread or there is no dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher of the listener; null when its thread had none.</param>
    /// <param name="action">The action.</param>
    private static void Run(Dispatcher? dispatcher, Action action)
    {
        if (dispatcher?.CheckAccess() != false)
        {
            action();
            return;
        }

        if (dispatcher.HasShutdownStarted)
        {
            return;
        }

        _ = dispatcher.BeginInvoke(action);
    }

    /// <summary>A handler with the sender it expects and the dispatcher of the thread it subscribed on.</summary>
    /// <param name="Handler">The handler.</param>
    /// <param name="Sender">The sender to call it with.</param>
    /// <param name="Dispatcher">The dispatcher of the subscribing thread; null when the thread had none.</param>
    private sealed record Listener(PropertyChangedEventHandler Handler, object? Sender, Dispatcher? Dispatcher);
}
