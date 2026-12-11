// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises GTK seat callbacks on an isolated Wayland display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Opt-in environment variable for real input phases.</summary>
    private const string MultiSeatInputVariable = "RPF_MULTISEAT_INPUT";

    /// <summary>Number of lifecycle phases that require input.</summary>
    private const int MultiSeatInputPhaseCount = 4;

    /// <summary>A native GDK seat lifecycle callback.</summary>
    /// <param name="display">The emitting display.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="data">Unused user data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void MultiSeatCallback(nint display, nint seat, nint data);

    /// <summary>A periodic GLib wakeup callback.</summary>
    /// <param name="data">Unused user data.</param>
    /// <returns>One to keep the wakeup source active.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int MultiSeatWakeup(nint data);

    /// <summary>Receives a borrowed GTK input event.</summary>
    /// <param name="window">The emitting window.</param>
    /// <param name="inputEvent">The borrowed event.</param>
    /// <param name="data">Unused callback data.</param>
    /// <returns>Zero to continue dispatch.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int MultiSeatInput(nint window, nint inputEvent, nint data);

    /// <summary>Checks that a surviving seat remains registered across another seat's replacement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WaylandMultiseatReplacementPreservesExistingSeat()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_RUN_WAYLAND_MULTISEAT_TEST") != "1")
        {
            Skip.Test("Use the isolated Wayland multiseat runner.");
            return;
        }

        var sync = Environment.GetEnvironmentVariable("RPF_MULTISEAT_SYNC") ?? throw new InvalidOperationException("Missing multiseat synchronization directory.");
        var observation = new MultiSeatObservation(sync);
        await Task.Factory.StartNew(observation.Run, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        await Task.WhenAll(observation.Writes);
        await Assert.That(observation.CallbackError).IsNull();
        await Assert.That(observation.Initialized).IsTrue();
        await Assert.That(observation.Initial).IsTrue();
        await Assert.That(observation.FirstAdded).IsTrue();
        await Assert.That(observation.FirstRemoved).IsTrue();
        await Assert.That(observation.SecondAdded).IsTrue();
        await Assert.That(observation.Survival).IsTrue();
        await Assert.That(observation.InputPhases).IsEqualTo(Environment.GetEnvironmentVariable(MultiSeatInputVariable) == "1" ? MultiSeatInputPhaseCount : 0);
    }

    /// <summary>Native GTK operations used by the isolated observer.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates the isolated input target.</summary>
        /// <param name="type">The GTK window type.</param>
        /// <returns>The new window.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_new")]
        internal static partial nint MultiseatWindow(int type);

        /// <summary>Shows the input target.</summary>
        /// <param name="widget">The target widget.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_show_all")]
        internal static partial void MultiseatShow(nint widget);

        /// <summary>Destroys the input target.</summary>
        /// <param name="widget">The target widget.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_destroy")]
        internal static partial void MultiseatDestroy(nint widget);

        /// <summary>Gets the logical device of an input event.</summary>
        /// <param name="inputEvent">The borrowed event.</param>
        /// <returns>The borrowed device.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_event_get_device")]
        internal static partial nint MultiseatEventDevice(nint inputEvent);

        /// <summary>Gets the seat owning an event device.</summary>
        /// <param name="device">The logical device.</param>
        /// <returns>The borrowed seat.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_device_get_seat")]
        internal static partial nint MultiseatDeviceSeat(nint device);

        /// <summary>Initializes GTK without process arguments.</summary>
        /// <param name="argc">Optional argument count pointer.</param>
        /// <param name="argv">Optional argument vector pointer.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_init_check")]
        internal static partial int MultiseatInit(nint argc, nint argv);

        /// <summary>Gets the default GDK display.</summary>
        /// <returns>The default display.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_default")]
        internal static partial nint MultiseatDefaultDisplay();

        /// <summary>Gets the default seat.</summary>
        /// <param name="display">The display.</param>
        /// <returns>The default seat.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_get_default_seat")]
        internal static partial nint MultiseatDefaultSeat(nint display);

        /// <summary>Gets the display's seat list.</summary>
        /// <param name="display">The display.</param>
        /// <returns>A list of borrowed seats.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_display_list_seats")]
        internal static partial nint MultiseatListSeats(nint display);

        /// <summary>Gets the Wayland seat for a GDK seat.</summary>
        /// <param name="seat">The GDK seat.</param>
        /// <returns>The Wayland seat proxy.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_wayland_seat_get_wl_seat")]
        internal static partial nint MultiseatWaylandSeat(nint seat);

        /// <summary>Gets a Wayland proxy identifier.</summary>
        /// <param name="proxy">The Wayland proxy.</param>
        /// <returns>The proxy identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libwayland-client.so.0", EntryPoint = "wl_proxy_get_id")]
        internal static partial uint MultiseatProxyId(nint proxy);

        /// <summary>Frees GLib list nodes.</summary>
        /// <param name="list">The list to free.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        internal static partial void MultiseatFreeList(nint list);

        /// <summary>Iterates a GLib main context.</summary>
        /// <param name="context">The context, or zero for the default.</param>
        /// <param name="mayBlock">Whether to wait for work.</param>
        /// <returns>Whether an event was dispatched.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_main_context_iteration")]
        internal static partial int MultiseatIteration(nint context, int mayBlock);

        /// <summary>Adds a periodic GLib source.</summary>
        /// <param name="interval">The period in milliseconds.</param>
        /// <param name="callback">The source callback.</param>
        /// <param name="data">Callback data.</param>
        /// <returns>The source identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_timeout_add")]
        internal static partial uint MultiseatTimeout(uint interval, nint callback, nint data);

        /// <summary>Removes a GLib source.</summary>
        /// <param name="source">The source identifier.</param>
        /// <returns>Whether the source was removed.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_source_remove")]
        internal static partial int MultiseatRemoveSource(uint source);

        /// <summary>Retains a GObject.</summary>
        /// <param name="instance">The object.</param>
        /// <returns>The retained object.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_ref")]
        internal static partial nint MultiseatRef(nint instance);

        /// <summary>Releases a GObject.</summary>
        /// <param name="instance">The object.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
        internal static partial void MultiseatUnref(nint instance);

        /// <summary>Subscribes to a GObject signal.</summary>
        /// <param name="instance">The emitting object.</param>
        /// <param name="signal">The signal name.</param>
        /// <param name="handler">The handler pointer.</param>
        /// <param name="data">Callback data.</param>
        /// <param name="destroy">Optional destruction callback.</param>
        /// <param name="flags">Connection flags.</param>
        /// <returns>The subscription identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_connect_data", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nuint MultiseatConnect(nint instance, string signal, nint handler, nint data, nint destroy, int flags);

        /// <summary>Disconnects a GObject signal.</summary>
        /// <param name="instance">The emitting object.</param>
        /// <param name="handler">The subscription identifier.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_handler_disconnect")]
        internal static partial void MultiseatDisconnect(nint instance, nuint handler);
    }

    /// <summary>Captures the native callbacks and keeps their seat identities alive.</summary>
    /// <param name="sync">The private runner synchronization directory.</param>
    private sealed class MultiSeatObservation(string sync)
    {
        /// <summary>Maximum wait for each native callback.</summary>
        private const int DeadlineSeconds = 15;

        /// <summary>Post-replacement observation interval.</summary>
        private const int QuietMilliseconds = 250;

        /// <summary>Wakeup period for the GLib context.</summary>
        private const uint WakeupMilliseconds = 5;

        /// <summary>GDK key press event type.</summary>
        private const int KeyPressEvent = 8;

        /// <summary>GDK key release event type.</summary>
        private const int KeyReleaseEvent = 9;

        /// <summary>Retained identities of added seats.</summary>
        private readonly List<nint> _added = [];

        /// <summary>Proxy identifiers of added seats.</summary>
        private readonly List<uint> _proxies = [];

        /// <summary>Identities reported as removed.</summary>
        private readonly List<nint> _removed = [];

        /// <summary>The original seat's observed F8 transition sequence.</summary>
        private readonly List<int> _keys = [];

        /// <summary>The GTK display.</summary>
        private nint _display;

        /// <summary>The retained original seat.</summary>
        private nint _original;

        /// <summary>Whether the original seat reference was acquired.</summary>
        private bool _originalHeld;

        /// <summary>The added signal subscription.</summary>
        private nuint _addedSignal;

        /// <summary>The removed signal subscription.</summary>
        private nuint _removedSignal;

        /// <summary>The periodic context wakeup source.</summary>
        private uint _wakeupId;

        /// <summary>The rooted added callback.</summary>
        private MultiSeatCallback? _onAdded;

        /// <summary>The rooted removed callback.</summary>
        private MultiSeatCallback? _onRemoved;

        /// <summary>The rooted wakeup callback.</summary>
        private MultiSeatWakeup? _wakeup;

        /// <summary>The owned input window.</summary>
        private nint _window;

        /// <summary>The rooted input observer.</summary>
        private MultiSeatInput? _onInput;

        /// <summary>Gets completed original-seat input phases.</summary>
        public int InputPhases { get; private set; }

        /// <summary>Gets pending marker writes.</summary>
        public List<Task> Writes { get; } = [];

        /// <summary>Gets the error captured inside a native callback.</summary>
        public Exception? CallbackError { get; private set; }

        /// <summary>Gets whether GTK initialized.</summary>
        public bool Initialized { get; private set; }

        /// <summary>Gets whether the original seat was observed.</summary>
        public bool Initial { get; private set; }

        /// <summary>Gets whether the second seat was observed.</summary>
        public bool FirstAdded { get; private set; }

        /// <summary>Gets whether the second seat was removed.</summary>
        public bool FirstRemoved { get; private set; }

        /// <summary>Gets whether its replacement was observed.</summary>
        public bool SecondAdded { get; private set; }

        /// <summary>Gets whether the original seat survived.</summary>
        public bool Survival { get; private set; }

        /// <summary>Runs GTK operations on the calling thread and releases retained objects.</summary>
        public void Run()
        {
            try
            {
                if (Initialize() && ObserveInput("initial") && ObserveFirst() && ObserveInput("both") && ObserveRemoval() && ObserveInput("removed"))
                {
                    ObserveReplacement();
                    if (SecondAdded)
                    {
                        _ = ObserveInput("replacement");
                    }
                }
            }
            finally
            {
                Cleanup();
            }
        }

        /// <summary>Pumps the context to expose immediately delayed duplicate callbacks.</summary>
        private static void PumpQuietInterval()
        {
            var start = Stopwatch.GetTimestamp();
            while (Stopwatch.GetElapsedTime(start) < TimeSpan.FromMilliseconds(QuietMilliseconds))
            {
                _ = NativeMethods.MultiseatIteration(0, 1);
            }
        }

        /// <summary>Gets a seat's Wayland proxy ID.</summary>
        /// <param name="seat">The GDK Wayland seat.</param>
        /// <returns>The proxy ID, or zero.</returns>
        private static uint ProxyId(nint seat)
        {
            var proxy = NativeMethods.MultiseatWaylandSeat(seat);
            return proxy == 0 ? 0 : NativeMethods.MultiseatProxyId(proxy);
        }

        /// <summary>Initializes GTK and subscribes to the display.</summary>
        /// <returns>Whether observation can start.</returns>
        private bool Initialize()
        {
            Initialized = NativeMethods.MultiseatInit(0, 0) != 0;
            _display = Initialized ? NativeMethods.MultiseatDefaultDisplay() : 0;
            _original = _display != 0 ? NativeMethods.MultiseatDefaultSeat(_display) : 0;
            if (_original == 0)
            {
                return false;
            }

            _ = NativeMethods.MultiseatRef(_original);
            _originalHeld = true;
            _onAdded = OnAdded;
            _onRemoved = OnRemoved;
            _wakeup = static _ => 1;
            _addedSignal = NativeMethods.MultiseatConnect(_display, "seat-added", Marshal.GetFunctionPointerForDelegate(_onAdded), 0, 0, 0);
            _removedSignal = NativeMethods.MultiseatConnect(_display, "seat-removed", Marshal.GetFunctionPointerForDelegate(_onRemoved), 0, 0, 0);
            _wakeupId = NativeMethods.MultiseatTimeout(WakeupMilliseconds, Marshal.GetFunctionPointerForDelegate(_wakeup), 0);
            if (!InitializeInput())
            {
                return false;
            }

            var proxy = ProxyId(_original);
            Initial = _addedSignal != 0 && _removedSignal != 0 && _wakeupId != 0 && proxy != 0 && HasSeats(_original);
            if (Initial)
            {
                Writes.Add(Publish("initial-proxy", proxy.ToString(CultureInfo.InvariantCulture), "observer-ready", "ready"));
            }

            return Initial;
        }

        /// <summary>Creates and maps the optional isolated input target.</summary>
        /// <returns>Whether the target and observer were created.</returns>
        private bool InitializeInput()
        {
            if (Environment.GetEnvironmentVariable(MultiSeatInputVariable) != "1")
            {
                return true;
            }

            _window = NativeMethods.MultiseatWindow(0);
            _onInput = OnInput;
            if (_window == 0 || NativeMethods.MultiseatConnect(_window, "event", Marshal.GetFunctionPointerForDelegate(_onInput), 0, 0, 0) == 0)
            {
                return false;
            }

            NativeMethods.MultiseatShow(_window);
            return true;
        }

        /// <summary>Observes the newly added second seat.</summary>
        /// <returns>Whether both seats are registered.</returns>
        private bool ObserveFirst()
        {
            if (!Wait(() => _added.Count >= 1))
            {
                return false;
            }

            FirstAdded = _added.Count == 1 && _added[0] != _original && _proxies[0] != 0 && HasSeats(_original, _added[0]);
            Writes.Add(Publish("second-proxy", _proxies[0].ToString(CultureInfo.InvariantCulture), "both-seats", FirstAdded.ToString()));
            return FirstAdded;
        }

        /// <summary>Observes removal of the second seat.</summary>
        /// <returns>Whether only the original seat remains.</returns>
        private bool ObserveRemoval()
        {
            if (!Wait(() => _removed.Count >= 1))
            {
                return false;
            }

            FirstRemoved = _removed.Count == 1 && _removed[0] == _added[0] && HasSeats(_original);
            Writes.Add(File.WriteAllTextAsync(Path.Combine(sync, "second-removed"), FirstRemoved.ToString()));
            return FirstRemoved;
        }

        /// <summary>Observes a replacement and an additional quiet interval.</summary>
        private void ObserveReplacement()
        {
            if (!Wait(() => _added.Count >= 2))
            {
                return;
            }

            PumpQuietInterval();
            SecondAdded = CallbackError is null && _added.Count == 2 && _added[1] != _original && _added[1] != _added[0]
                && _proxies[1] != 0 && HasSeats(_original, _added[1]);
            Survival = _removed.Count == 1 && NativeMethods.MultiseatDefaultSeat(_display) == _original;
            if (_proxies.Count < 2)
            {
                return;
            }

            Writes.Add(Publish("replacement-proxy", _proxies[1].ToString(CultureInfo.InvariantCulture), "replacement-observed", SecondAdded.ToString()));
        }

        /// <summary>Waits for a callback while processing the GTK main context.</summary>
        /// <param name="condition">The required state.</param>
        /// <returns>Whether it was observed without a callback error.</returns>
        private bool Wait(Func<bool> condition)
        {
            var start = Stopwatch.GetTimestamp();
            while (!condition() && CallbackError is null && Stopwatch.GetElapsedTime(start) < TimeSpan.FromSeconds(DeadlineSeconds))
            {
                _ = NativeMethods.MultiseatIteration(0, 1);
            }

            return CallbackError is null && condition();
        }

        /// <summary>Requires a fresh complete F8 transition pair from the original seat.</summary>
        /// <param name="phase">The lifecycle phase.</param>
        /// <returns>Whether the original seat delivered both transitions.</returns>
        private bool ObserveInput(string phase)
        {
            if (Environment.GetEnvironmentVariable(MultiSeatInputVariable) != "1")
            {
                return true;
            }

            _keys.Clear();
            Writes.Add(File.WriteAllTextAsync(Path.Combine(sync, $"input-{phase}-ready"), "ready"));
            if (!Wait(() => _keys.Count >= 2))
            {
                return false;
            }

            var valid = _keys.Count == 2 && _keys[0] == KeyPressEvent && _keys[1] == KeyReleaseEvent;
            if (valid)
            {
                InputPhases++;
            }

            Writes.Add(File.WriteAllTextAsync(Path.Combine(sync, $"input-{phase}-observed"), valid.ToString()));
            return valid;
        }

        /// <summary>Records native F8 input only when its event device belongs to the surviving seat.</summary>
        /// <param name="window">The target window.</param>
        /// <param name="inputEvent">The borrowed GDK event.</param>
        /// <param name="data">Unused callback data.</param>
        /// <returns>Zero to continue dispatch.</returns>
        private int OnInput(nint window, nint inputEvent, nint data)
        {
            try
            {
                var type = NativeMethods.SeatEventType(inputEvent);
                if (type is KeyPressEvent or KeyReleaseEvent && NativeMethods.HeldKeyValue(inputEvent, out var key) != 0 && key == 0xffc5)
                {
                    var device = NativeMethods.MultiseatEventDevice(inputEvent);
                    if (device != 0 && NativeMethods.MultiseatDeviceSeat(device) == _original)
                    {
                        _keys.Add(type);
                    }
                }
            }
            catch (Exception error)
            {
                CallbackError = error;
            }

            return 0;
        }

        /// <summary>Records an added seat without letting managed exceptions cross GTK.</summary>
        /// <param name="display">The emitting display.</param>
        /// <param name="seat">The seat.</param>
        /// <param name="data">Unused data.</param>
        private void OnAdded(nint display, nint seat, nint data)
        {
            try
            {
                var proxy = ProxyId(seat);
                var retained = NativeMethods.MultiseatRef(seat);
                try
                {
                    _added.Add(retained);
                }
                catch
                {
                    NativeMethods.MultiseatUnref(retained);
                    throw;
                }

                _proxies.Add(proxy);
            }
            catch (Exception error)
            {
                CallbackError = error;
            }
        }

        /// <summary>Records a removed seat without letting managed exceptions cross GTK.</summary>
        /// <param name="display">The emitting display.</param>
        /// <param name="seat">The seat.</param>
        /// <param name="data">Unused data.</param>
        private void OnRemoved(nint display, nint seat, nint data)
        {
            try
            {
                _removed.Add(seat);
            }
            catch (Exception error)
            {
                CallbackError = error;
            }
        }

        /// <summary>Checks the exact current seat set.</summary>
        /// <param name="expected">The expected seat identities.</param>
        /// <returns>Whether the sets match.</returns>
        private bool HasSeats(params nint[] expected)
        {
            var found = new HashSet<nint>();
            var list = NativeMethods.MultiseatListSeats(_display);
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                _ = found.Add(Marshal.ReadIntPtr(node));
            }

            NativeMethods.MultiseatFreeList(list);
            return found.SetEquals(expected);
        }

        /// <summary>Publishes the proxy before signaling the driver.</summary>
        /// <param name="proxyName">The proxy marker name.</param>
        /// <param name="proxy">The proxy identifier.</param>
        /// <param name="marker">The completion marker name.</param>
        /// <param name="value">The completion marker value.</param>
        /// <returns>The pending writes.</returns>
        private async Task Publish(string proxyName, string proxy, string marker, string value)
        {
            await File.WriteAllTextAsync(Path.Combine(sync, proxyName), proxy);
            await File.WriteAllTextAsync(Path.Combine(sync, marker), value);
        }

        /// <summary>Disconnects callbacks and releases retained seats on the GTK thread.</summary>
        private void Cleanup()
        {
            if (_window != 0)
            {
                NativeMethods.MultiseatDestroy(_window);
            }

            if (_addedSignal != 0)
            {
                NativeMethods.MultiseatDisconnect(_display, _addedSignal);
            }

            if (_removedSignal != 0)
            {
                NativeMethods.MultiseatDisconnect(_display, _removedSignal);
            }

            if (_wakeupId != 0)
            {
                _ = NativeMethods.MultiseatRemoveSource(_wakeupId);
            }

            foreach (var seat in _added)
            {
                NativeMethods.MultiseatUnref(seat);
            }

            if (_originalHeld)
            {
                NativeMethods.MultiseatUnref(_original);
            }

            GC.KeepAlive(_onAdded);
            GC.KeepAlive(_onRemoved);
            GC.KeepAlive(_wakeup);
            GC.KeepAlive(_onInput);
        }
    }
}
