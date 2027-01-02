// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using Microsoft.Win32;
using GtkNative = RPF.Presentation.GtkInterop.NativeMethods;

namespace RPF.Presentation;

/// <summary>Installs GTK desktop colors for Linux presentation hosts.</summary>
/// <remarks>This RPF extension uses the GTK 3 theme, including on Fedora. Missing theme colors retain the system fallback palette.</remarks>
public static class LinuxSystemColors
{
    /// <summary>The GTK palette retained for the application's dispatcher lifetime.</summary>
    private static GtkSystemColorSource? _source;

    /// <summary>Prevents concurrent initialization attempts.</summary>
    private static int _initializing;

    /// <summary>Installs desktop colors if GTK and a display are available.</summary>
    /// <remarks>Call on the application's UI thread before constructing windows. GTK work shares the native dialog worker. Work queued on the dispatcher does not run during the call.</remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1315", Justification = "Startup is synchronous, and pumping would run work before the application exists.")]
    public static void Initialize()
    {
        if (!OperatingSystem.IsLinux() || Volatile.Read(ref _source) is not null || PresentationRuntime.SystemColorSource is not null ||
            Interlocked.CompareExchange(ref _initializing, 1, 0) != 0)
        {
            return;
        }

        try
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            if (PresentationRuntime.IsDispatcherStopping)
            {
                return;
            }

            GtkSystemColorSource source;
            try
            {
                // Blocks instead of pumping: application work posted before startup must not run until the
                // application exists, and a failure of that work must not look like a missing display.
                source = GtkSharedDispatcher.InvokeAsync(() => new GtkSystemColorSource(dispatcher)).GetAwaiter().GetResult();
            }
            catch (PlatformNotSupportedException)
            {
                return;
            }
            catch (InvalidOperationException)
            {
                // No display is available. Retain the host's existing palette.
                return;
            }

            // Another thread may install a host source or shut the application down during the wait.
            if (PresentationRuntime.IsDispatcherStopping || PresentationRuntime.SystemColorSource is not null)
            {
                source.Stop();
                return;
            }

            dispatcher.ShutdownStarted += source.OnShutdown;
            Volatile.Write(ref _source, source);
            PresentationRuntime.SystemColorSource = source;
        }
        finally
        {
            Volatile.Write(ref _initializing, 0);
        }
    }

    /// <summary>Captures GTK on the native worker and publishes immutable snapshots on the application dispatcher.</summary>
    private sealed class GtkSystemColorSource : ISystemColorSource
    {
        /// <summary>The native work budget per dispatcher tick.</summary>
        private const int NativeEventBurst = 32;

        /// <summary>Runs the signal handler after GTK's default style handler.</summary>
        private const int ConnectAfter = 1;

        /// <summary>Protects cleanup retained after an application's dispatcher has already finished.</summary>
        private static readonly Lock CleanupGate = new();

        /// <summary>Keeps late cleanup operations observable until their native work has completed.</summary>
        private static readonly HashSet<Task> PendingCleanup = [];

        /// <summary>The application dispatcher receiving palette notifications.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The owner-dispatcher GTK event pump.</summary>
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };

        /// <summary>The hidden widget supplying a theme style context.</summary>
        private readonly nint _widget;

        /// <summary>Keeps the native signal delegate alive until disconnected.</summary>
        private readonly StyleUpdatedHandler _styleUpdated;

        /// <summary>The hidden widget's style-update subscription.</summary>
        private readonly nuint _styleSignal;

        /// <summary>The borrowed settings object that reports theme preference changes.</summary>
        private readonly nint _settings;

        /// <summary>Keeps the settings callback alive while connected.</summary>
        private readonly SettingsChangedHandler _settingsChanged;

        /// <summary>The preference change subscription.</summary>
        private readonly nuint _settingsSignal;

        /// <summary>Collects the next palette without mutating a snapshot visible to callers.</summary>
        private readonly Dictionary<string, Color> _scratchColors = [with(capacity: GtkSystemColorRoles.Mappings.Length, comparer: StringComparer.Ordinal)];

        /// <summary>Resolves a color from the current worker-owned style context.</summary>
        private readonly Func<string, Color?> _lookup;

        /// <summary>The borrowed GTK style context for the current capture.</summary>
        private nint _styleContext;

        /// <summary>The immutable managed palette.</summary>
        private Dictionary<string, Color> _colors = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Prevents native pump reentrancy when GTK dispatches managed callbacks.</summary>
        private bool _pumping;

        /// <summary>Whether GTK invalidated the published palette since the last capture.</summary>
        private bool _paletteDirty;

        /// <summary>Prevents refreshes and queued notifications after application shutdown.</summary>
        private int _stopped;

        /// <summary>Coalesces notifications while the application dispatcher is busy.</summary>
        private int _notificationPending;

        /// <summary>Initializes a new instance of the <see cref="GtkSystemColorSource"/> class.</summary>
        /// <param name="dispatcher">The application dispatcher owning palette publication.</param>
        internal GtkSystemColorSource(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher;
            _lookup = LookupColor;
            _styleUpdated = OnStyleUpdated;
            _settingsChanged = OnSettingsChanged;
            _widget = GtkNative.CreateWindow(0);
            try
            {
                _styleSignal = NativeMethods.Connect(_widget, "style-updated", Marshal.GetFunctionPointerForDelegate(_styleUpdated), 0, 0, ConnectAfter);
                _settings = NativeMethods.GetDefaultGtkSettings();
                if (_settings != 0)
                {
                    _settingsSignal = NativeMethods.Connect(_settings, "notify", Marshal.GetFunctionPointerForDelegate(_settingsChanged), 0, 0, ConnectAfter);
                }

                _ = Refresh();
                _timer.Tick += OnTick;
                _timer.Start();
            }
            catch
            {
                DisposeNative();
                throw;
            }
        }

        /// <summary>Matches GtkWidget's style-updated signal.</summary>
        /// <param name="widget">The styled widget.</param>
        /// <param name="data">The unused signal data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void StyleUpdatedHandler(nint widget, nint data);

        /// <summary>Matches GtkSettings' GObject notify signal.</summary>
        /// <param name="settings">The settings object.</param>
        /// <param name="property">The changed property.</param>
        /// <param name="data">The unused signal data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SettingsChangedHandler(nint settings, nint property, nint data);

        /// <inheritdoc />
        public bool TryGetColor(string name, out Color color) => Volatile.Read(ref _colors).TryGetValue(name, out color);

        /// <summary>Releases native resources on the GTK owning thread.</summary>
        /// <param name="sender">The dispatcher.</param>
        /// <param name="args">The event data.</param>
        internal void OnShutdown(object? sender, EventArgs args)
        {
            Stop();
            _ = Interlocked.CompareExchange(ref _source, null, this);
            if (!ReferenceEquals(PresentationRuntime.SystemColorSource, this))
            {
                return;
            }

            PresentationRuntime.SystemColorSource = null;
        }

        /// <summary>Stops publication on the application thread and reclaims native state on its worker.</summary>
        internal void Stop()
        {
            if (Interlocked.Exchange(ref _stopped, 1) != 0)
            {
                return;
            }

            _dispatcher.ShutdownStarted -= OnShutdown;
            if (_dispatcher.HasShutdownFinished)
            {
                var cleanup = GtkSharedDispatcher.InvokeAsync(() =>
                {
                    DisposeNative();
                    return true;
                });
                lock (CleanupGate)
                {
                    _ = PendingCleanup.Add(cleanup);
                }

                _ = ObserveCleanup(cleanup);
                return;
            }

            _ = GtkSharedDispatcher.Invoke(() =>
            {
                DisposeNative();
                return true;
            });
        }

        /// <summary>Observes native cleanup that cannot pump an already finished application dispatcher.</summary>
        /// <param name="cleanup">The native cleanup operation.</param>
        /// <returns>The cleanup observation.</returns>
        private static async Task ObserveCleanup(Task cleanup)
        {
            try
            {
                await cleanup.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.TraceError("GTK system color cleanup failed after application shutdown: {0}", exception);
            }
            finally
            {
                lock (CleanupGate)
                {
                    _ = PendingCleanup.Remove(cleanup);
                }
            }
        }

        /// <summary>Converts a normalized GTK color channel.</summary>
        /// <param name="value">The normalized channel.</param>
        /// <returns>The nearest byte.</returns>
        private static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * byte.MaxValue);

        /// <summary>Compares palette snapshots without allocating enumerable adapters.</summary>
        /// <param name="previous">The previous palette.</param>
        /// <param name="current">The newly captured palette.</param>
        /// <returns>Whether the palettes match.</returns>
        private static bool SameColors(Dictionary<string, Color> previous, Dictionary<string, Color> current)
        {
            if (previous.Count != current.Count)
            {
                return false;
            }

            foreach (var pair in current)
            {
                if (!previous.TryGetValue(pair.Key, out var value) || value != pair.Value)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Marks a palette for capture after the current native event burst.</summary>
        /// <param name="widget">The widget whose style changed.</param>
        /// <param name="data">The unused user data.</param>
        private void OnStyleUpdated(nint widget, nint data) => _paletteDirty = true;

        /// <summary>Marks the palette dirty when settings change, even for an unmapped widget.</summary>
        /// <param name="settings">The settings object.</param>
        /// <param name="property">The changed property.</param>
        /// <param name="data">The unused signal data.</param>
        private void OnSettingsChanged(nint settings, nint property, nint data) => _paletteDirty = true;

        /// <summary>Pumps a bounded native burst on the GTK owner thread.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The event data.</param>
        private void OnTick(object? sender, EventArgs args)
        {
            if (_pumping || Volatile.Read(ref _stopped) != 0)
            {
                return;
            }

            _pumping = true;
            try
            {
                // Modal dialogs already own the same GTK pump. Do not nest another native iteration inside one.
                if (PresentationRuntime.DispatcherFrameDepth <= 1)
                {
                    for (var count = 0; count < NativeEventBurst && Volatile.Read(ref _stopped) == 0 && NativeMethods.EventsPending() != 0; count++)
                    {
                        _ = NativeMethods.Iterate(0);
                    }
                }

                RefreshIfDirty();
            }
            finally
            {
                _pumping = false;
            }
        }

        /// <summary>Captures changes coalesced during the native pump.</summary>
        private void RefreshIfDirty()
        {
            if (Volatile.Read(ref _stopped) == 0 && (_paletteDirty || _styleSignal == 0) &&
                Refresh() && Interlocked.CompareExchange(ref _notificationPending, 1, 0) == 0)
            {
                _ = _dispatcher.BeginInvoke(NotifyChanged);
            }
        }

        /// <summary>Refreshes system resources only on the application dispatcher and while this source is current.</summary>
        private void NotifyChanged()
        {
            Volatile.Write(ref _notificationPending, 0);
            if (Volatile.Read(ref _stopped) != 0 || _dispatcher.HasShutdownStarted ||
                !ReferenceEquals(PresentationRuntime.SystemColorSource, this))
            {
                return;
            }

            PresentationRuntime.NotifySystemSettingsChanged();
        }

        /// <summary>Captures supported GTK theme roles, preserving fallback for absent symbolic colors.</summary>
        /// <returns>Whether any role changed.</returns>
        private bool Refresh()
        {
            _paletteDirty = false;
            _styleContext = GtkNative.GetStyleContext(_widget);
            GtkSystemColorRoles.Capture(_lookup, _scratchColors);
            if (SameColors(_colors, _scratchColors))
            {
                return false;
            }

            Volatile.Write(ref _colors, new(_scratchColors, StringComparer.Ordinal));
            return true;
        }

        /// <summary>Reads one optional color from the current style context.</summary>
        /// <param name="symbol">The GTK color name.</param>
        /// <returns>The resolved color, or null when absent.</returns>
        private Color? LookupColor(string symbol) => GtkNative.LookupColor(_styleContext, symbol, out var rgba) != 0
            ? Color.FromArgb(Channel(rgba.Alpha), Channel(rgba.Red), Channel(rgba.Green), Channel(rgba.Blue))
            : null;

        /// <summary>Releases the timer and widget on their shared native dispatcher.</summary>
        private void DisposeNative()
        {
            _timer.Stop();
            _timer.Tick -= OnTick;
            if (_styleSignal != 0)
            {
                NativeMethods.Disconnect(_widget, _styleSignal);
            }

            if (_settingsSignal != 0)
            {
                NativeMethods.Disconnect(_settings, _settingsSignal);
            }

            NativeMethods.Destroy(_widget);
        }
    }
}
