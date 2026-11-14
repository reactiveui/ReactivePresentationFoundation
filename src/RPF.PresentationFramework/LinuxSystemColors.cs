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

    /// <summary>Installs desktop colors on the GTK UI thread if GTK and a display are available.</summary>
    /// <remarks>Call on the application's UI thread before constructing windows. Existing GTK dialogs share this thread.</remarks>
    public static void Initialize()
    {
        if (!OperatingSystem.IsLinux() || _source is not null || PresentationRuntime.SystemColorSource is not null)
        {
            return;
        }

        try
        {
            GtkFileDialog.InitializeSystemColors();
        }
        catch (PlatformNotSupportedException)
        {
            return;
        }
        catch (InvalidOperationException)
        {
            // No display, or GTK already belongs to a different UI thread. Leave that owner untouched.
            return;
        }

        _source = new();
        PresentationRuntime.SystemColorSource = _source;
    }

    /// <summary>Reads GTK only on its initializing dispatcher and publishes immutable managed snapshots.</summary>
    private sealed class GtkSystemColorSource : ISystemColorSource
    {
        /// <summary>The native work budget per dispatcher tick.</summary>
        private const int NativeEventBurst = 32;

        /// <summary>The UI dispatcher owning GTK.</summary>
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

        /// <summary>The owner-dispatcher GTK event pump.</summary>
        private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };

        /// <summary>The hidden widget supplying a theme style context.</summary>
        private readonly nint _widget;

        /// <summary>The immutable managed palette.</summary>
        private Dictionary<string, Color> _colors = [with(comparer: StringComparer.Ordinal)];

        /// <summary>Prevents native pump reentrancy when GTK dispatches managed callbacks.</summary>
        private bool _pumping;

        /// <summary>Initializes a new instance of the <see cref="GtkSystemColorSource"/> class.</summary>
        internal GtkSystemColorSource()
        {
            _widget = GtkNative.CreateWindow(0);
            _ = Refresh();
            _timer.Tick += OnTick;
            _dispatcher.ShutdownStarted += OnShutdown;
            _timer.Start();
        }

        /// <inheritdoc />
        public bool TryGetColor(string name, out Color color) => Volatile.Read(ref _colors).TryGetValue(name, out color);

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

        /// <summary>Pumps a bounded native burst on the GTK owner thread.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The event data.</param>
        private void OnTick(object? sender, EventArgs args)
        {
            if (_pumping || _dispatcher.HasShutdownStarted)
            {
                return;
            }

            _pumping = true;
            try
            {
                // Modal dialogs already own the same GTK pump. Do not nest another native iteration inside one.
                if (PresentationRuntime.DispatcherFrameDepth <= 1)
                {
                    for (var count = 0; count < NativeEventBurst && NativeMethods.EventsPending() != 0 && !_dispatcher.HasShutdownStarted; count++)
                    {
                        _ = NativeMethods.Iterate(0);
                    }
                }

                if (!_dispatcher.HasShutdownStarted && Refresh())
                {
                    PresentationRuntime.NotifySystemSettingsChanged();
                }
            }
            finally
            {
                _pumping = false;
            }
        }

        /// <summary>Captures supported GTK theme roles, preserving fallback for absent symbolic colors.</summary>
        /// <returns>Whether any role changed.</returns>
        private bool Refresh()
        {
            var context = GtkNative.GetStyleContext(_widget);
            var colors = GtkSystemColorRoles.Capture(Lookup);
            Color? Lookup(string symbol)
            {
                return GtkNative.LookupColor(context, symbol, out var rgba) != 0
                    ? Color.FromArgb(Channel(rgba.Alpha), Channel(rgba.Red), Channel(rgba.Green), Channel(rgba.Blue))
                    : null;
            }

            var previous = _colors;
            if (SameColors(previous, colors))
            {
                return false;
            }

            Volatile.Write(ref _colors, colors);
            return true;
        }

        /// <summary>Releases native resources on the GTK owning thread.</summary>
        /// <param name="sender">The dispatcher.</param>
        /// <param name="args">The event data.</param>
        private void OnShutdown(object? sender, EventArgs args)
        {
            _timer.Stop();
            _timer.Tick -= OnTick;
            _dispatcher.ShutdownStarted -= OnShutdown;
            NativeMethods.Destroy(_widget);
            _source = null;
            if (!ReferenceEquals(PresentationRuntime.SystemColorSource, this))
            {
                return;
            }

            PresentationRuntime.SystemColorSource = null;
        }
    }
}
