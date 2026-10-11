// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Threading;

namespace System.Windows;

/// <summary>
/// Raises <see cref="SystemParameters.StaticPropertyChanged"/>. WPF learns about a changed setting from a window message; where the
/// platform host reports a change (Windows) nothing polls, and where it cannot, the settings that can change are looked at once a
/// second while anyone listens, which costs a few file system calls and nothing else while they did not change. Every listener is
/// called on the thread it subscribed on when that thread has a dispatcher.
/// </summary>
internal static class SystemParameterChanges
{
    /// <summary>Guards the listeners and the watcher.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Guards the names of one refresh, which the timer, the platform and a host can start at the same time.</summary>
    private static readonly Lock NamesGate = new();

    /// <summary>The time between two reads of the settings while there are listeners.</summary>
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(1);

    /// <summary>The listeners in the order they subscribed.</summary>
    private static readonly List<Listener> Listeners = [];

    /// <summary>The names of the properties the current refresh found changed; reused so that a refresh that finds nothing allocates nothing.</summary>
    private static readonly List<string> ChangedNames = [];

    /// <summary>The timer that reads the settings while there are listeners.</summary>
    private static Timer? _watcher;

    /// <summary>The number of font changes the listeners were told about.</summary>
    private static int _fontVersionSeen;

    /// <summary>Adds a listener and starts watching the settings.</summary>
    /// <param name="handler">The handler.</param>
    /// <param name="sender">The sender the handler is called with: null for the static event, as in WPF.</param>
    internal static void Add(PropertyChangedEventHandler? handler, object? sender)
    {
        if (handler is null)
        {
            return;
        }

        Timer? retired;
        lock (Gate)
        {
            Listeners.Add(new(handler, sender, Dispatcher.FromThread(Thread.CurrentThread)));
            retired = UpdateWatcher();
        }

        retired?.Dispose();
    }

    /// <summary>Removes a listener and stops watching the settings when it was the last one.</summary>
    /// <param name="handler">The handler.</param>
    internal static void Remove(PropertyChangedEventHandler? handler)
    {
        Timer? retired;
        lock (Gate)
        {
            var index = Listeners.FindLastIndex(listener => listener.Handler == handler);
            if (index < 0)
            {
                return;
            }

            Listeners.RemoveAt(index);
            retired = UpdateWatcher();
        }

        retired?.Dispose();
    }

    /// <summary>Reads the settings that can change and tells the listeners and the resource references about the ones that did.</summary>
    internal static void NotifySettingsChanged()
    {
        string[] names;
        bool fontsChanged;
        bool metricsChanged;
        bool highContrastChanged;
        lock (NamesGate)
        {
            ChangedNames.Clear();
            highContrastChanged = SystemHighContrast.Refresh();
            metricsChanged = SystemMetrics.Refresh(ChangedNames);
            Timer? retired;
            lock (Gate)
            {
                retired = UpdateWatcher();
            }

            retired?.Dispose();
            if (!highContrastChanged && !metricsChanged)
            {
                return;
            }

            if (highContrastChanged)
            {
                ChangedNames.Insert(0, nameof(SystemParameters.HighContrast));
            }

            names = [.. ChangedNames];
            var fontVersion = SystemMetrics.FontVersion;
            fontsChanged = fontVersion != _fontVersionSeen;
            _fontVersionSeen = fontVersion;
        }

        ApplyChanges(metricsChanged, highContrastChanged);
        Raise(names, fontsChanged);
    }

    /// <summary>Starts or stops the timer according to whether anyone listens and the platform cannot report a change itself.</summary>
    /// <returns>The timer that was stopped, which the caller disposes outside the lock; null when none was.</returns>
    private static Timer? UpdateWatcher()
    {
        var wanted = Listeners.Count > 0 && (SystemMetrics.NeedsPolling || SystemHighContrast.Source is not null);
        if (wanted)
        {
            _watcher ??= new(static _ => NotifySettingsChanged(), null, WatchInterval, WatchInterval);
            return null;
        }

        var retired = _watcher;
        _watcher = null;
        return retired;
    }

    /// <summary>Gives the layers below the framework and the palette what changed.</summary>
    /// <param name="metricsChanged">Whether a metric or font changed.</param>
    /// <param name="highContrastChanged">Whether the high contrast setting changed.</param>
    private static void ApplyChanges(bool metricsChanged, bool highContrastChanged)
    {
        if (metricsChanged)
        {
            SystemMetrics.Apply();
        }

        if (!highContrastChanged)
        {
            return;
        }

        SystemColorPalette.NotifyHighContrastChanged();

        // High contrast turns the visual style off, which selects other theme dictionaries.
        SystemResources.OnThemeChanged();
    }

    /// <summary>Calls the listeners with each changed name and refreshes the resource references of their threads.</summary>
    /// <param name="names">The names of the properties that changed.</param>
    /// <param name="fontsChanged">Whether a system font changed, which the roots of the windows take again.</param>
    private static void Raise(string[] names, bool fontsChanged)
    {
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

        if (!fontsChanged)
        {
            return;
        }

        // The roots of the windows of the thread that reports the change, which is the thread of the host, and of every listening thread.
        if (Dispatcher.FromThread(Thread.CurrentThread) is { } current)
        {
            _ = dispatchers.Add(current);
        }

        foreach (var dispatcher in dispatchers)
        {
            Run(dispatcher, FrameworkElement.RefreshSystemFonts);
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
