// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Records accepted folders using the GTK recent-files manager.</summary>
internal static class GtkRecentFolders
{
    /// <summary>Prepares optional launch metadata independently of the GTK thread.</summary>
    private static readonly GtkRecentLaunchPreparation LaunchPreparation = new(GtkRecentLaunchPreparation.ReadCurrent);

    /// <summary>Orders active acceptance transactions on GTK's single owner dispatcher.</summary>
    private static GtkRecentLaunchCommit? _launchCommit;

    /// <summary>The GTK recent-manager changed callback signature.</summary>
    /// <param name="manager">The emitting manager.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ChangedHandler(nint manager, nint data);

    /// <summary>Starts best-effort launch identity discovery without delaying the chooser.</summary>
    /// <param name="model">The dialog being prepared.</param>
    /// <param name="addToRecent">Whether the chooser records recent items.</param>
    internal static void PrepareLaunchIdentity(CommonItemDialog model, bool addToRecent)
    {
        if (model is not OpenFolderDialog || !addToRecent)
        {
            return;
        }

        LaunchPreparation.Start();
    }

    /// <summary>Settles launch identity before returning from the accepted modal call.</summary>
    /// <param name="names">The accepted absolute paths.</param>
    /// <param name="lifetime">The owner lifetime that cancels the responsive wait.</param>
    /// <returns>Whether the accepted result survived owner closure and shutdown.</returns>
    /// <remarks>Call on the GTK owner thread after the application accepts the selection.</remarks>
    internal static bool AddAccepted(string[] names, GtkDialogOwnerLifetime lifetime)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        if (lifetime.IsCancelled || dispatcher.HasShutdownStarted)
        {
            return false;
        }

        var commit = _launchCommit ??= new GtkRecentLaunchCommit(LaunchPreparation, RegisterAccepted);
        var ticket = commit.Begin(names, () => lifetime.IsCancelled || dispatcher.HasShutdownStarted);
        try
        {
            return GtkDialogLoop.WaitUntil(
                () =>
                {
                    commit.Poll();
                    return ticket.IsCompleted;
                },
                lifetime) && ticket.IsCommitted;
        }
        finally
        {
            commit.Cancel(ticket);
        }
    }

    /// <summary>Records a selection once using its settled launch identity.</summary>
    /// <param name="names">The accepted absolute paths.</param>
    /// <param name="prefix">The discovered launch prefix, or the final fallback.</param>
    private static void RegisterAccepted(string[] names, string[]? prefix)
    {
        try
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            if (dispatcher.HasShutdownStarted || !RecentFilesEnabled())
            {
                return;
            }

            var manager = NativeMethods.GetDefaultRecentManager();
            if (manager == 0)
            {
                return;
            }

            var program = Marshal.PtrToStringUTF8(NativeMethods.GetProgramName());
            if (string.IsNullOrEmpty(program))
            {
                program = AppDomain.CurrentDomain.FriendlyName;
            }

            var application = GtkRecentLaunchCommand.SelectApplicationName(Marshal.PtrToStringUTF8(NativeMethods.GetApplicationName()), program);
            if (application is null)
            {
                return;
            }

            nint mime = 0;
            nint appName = 0;
            try
            {
                mime = Marshal.StringToCoTaskMemUTF8("inode/directory");
                appName = Marshal.StringToCoTaskMemUTF8(application);
                RegisterFolders(dispatcher, manager, names, mime, appName, program, prefix);
            }
            finally
            {
                Marshal.FreeCoTaskMem(mime);
                Marshal.FreeCoTaskMem(appName);
            }
        }
        catch (Exception exception) when (IsBestEffortFailure(exception))
        {
            // Recent history is best effort and must not invalidate an accepted selection.
        }
    }

    /// <summary>Registers the folders and schedules GTK's delayed write.</summary>
    /// <param name="dispatcher">The GTK owner dispatcher.</param>
    /// <param name="manager">The borrowed recent manager.</param>
    /// <param name="names">The selected paths.</param>
    /// <param name="mime">The borrowed MIME type.</param>
    /// <param name="appName">The borrowed application name.</param>
    /// <param name="program">The fallback program name.</param>
    /// <param name="prefix">The prepared application launch arguments.</param>
    private static unsafe void RegisterFolders(Dispatcher dispatcher, nint manager, string[] names, nint mime, nint appName, string program, string[]? prefix)
    {
        // GtkRecentData has six pointers followed by a gboolean. The final zeroed
        // pointer-sized slot supplies the boolean and native tail padding.
        Span<nint> data = stackalloc nint[7];
        data.Clear();
        data[2] = mime;
        data[3] = appName;
        fixed (nint* dataPointer = data)
        {
            var pump = new RecentChangePump(dispatcher, manager);
            try
            {
                foreach (var name in names)
                {
                    AddFolder(manager, name, (nint)dataPointer, pump, program, prefix);
                }
            }
            finally
            {
                pump.StartOrDispose();
            }
        }
    }

    /// <summary>Identifies failures that must not invalidate an accepted selection.</summary>
    /// <param name="exception">The failure to inspect.</param>
    /// <returns>Whether the failure can be ignored for recent history.</returns>
    private static bool IsBestEffortFailure(Exception exception) => exception is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException or IOException or ArgumentException;

    /// <summary>Checks GTK's current setting without changing it.</summary>
    /// <returns>Whether recent files are enabled.</returns>
    private static bool RecentFilesEnabled()
    {
        var settings = NativeMethods.GetDefaultGtkSettings();
        if (settings == 0)
        {
            return false;
        }

        NativeMethods.GetBooleanProperty(settings, "gtk-recent-files-enabled", out var enabled, 0);
        return enabled != 0;
    }

    /// <summary>Adds one folder using its Unix filename bytes, not a display-name conversion.</summary>
    /// <param name="manager">The borrowed GTK manager.</param>
    /// <param name="name">The absolute folder path.</param>
    /// <param name="data">The recent item metadata.</param>
    /// <param name="pump">The pending write observer.</param>
    /// <param name="program">The fallback program name.</param>
    /// <param name="prefix">The prepared application launch arguments.</param>
    private static unsafe void AddFolder(nint manager, string name, nint data, RecentChangePump pump, string program, string[]? prefix)
    {
        if (string.IsNullOrEmpty(name) || name.Contains('\0'))
        {
            return;
        }

        GtkFileSystemPath.Validate(name);
        var uri = NativeMethods.FilenameToUri(name, 0, 0);
        if (uri == 0)
        {
            return;
        }

        try
        {
            var value = Marshal.PtrToStringUTF8(uri) ?? throw new InvalidOperationException("The recent-item URI was null.");
            var command = GtkRecentLaunchCommand.ForBookmarkItem(program, prefix, value);
            var appExec = Marshal.StringToCoTaskMemUTF8(command);
            try
            {
                ((nint*)data)[4] = appExec;
                pump.BeforeAdd();
                if (NativeMethods.AddRecentItemFull(manager, uri, data) != 0)
                {
                    pump.ItemAdded();
                }
            }
            finally
            {
                ((nint*)data)[4] = 0;
                Marshal.FreeCoTaskMem(appExec);
            }
        }
        finally
        {
            NativeMethods.Free(uri);
        }
    }

    /// <summary>Allows GTK's delayed recent-manager write to run on its owning thread.</summary>
    private sealed class RecentChangePump
    {
        /// <summary>Limits each dispatcher tick to a bounded number of native events.</summary>
        private const int EventBurst = 128;

        /// <summary>The interval between nonblocking pump iterations.</summary>
        private const int PumpIntervalMilliseconds = 10;

        /// <summary>The maximum time for the delayed GTK notification.</summary>
        private const int TimeoutSeconds = 2;

        /// <summary>The owning dispatcher.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The borrowed default recent manager.</summary>
        private readonly nint _manager;

        /// <summary>The dispatcher pump timer.</summary>
        private readonly DispatcherTimer _timer;

        /// <summary>Roots the callback until the signal is disconnected.</summary>
        private readonly ChangedHandler _handler;

        /// <summary>The native signal connection.</summary>
        private readonly nuint _signal;

        /// <summary>The monotonic time of the first dispatcher pump.</summary>
        private long? _started;

        /// <summary>Whether at least one item was registered.</summary>
        private bool _added;

        /// <summary>Whether the manager emitted its changed signal after the last addition.</summary>
        private bool _changed;

        /// <summary>Whether the observer has been disconnected.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="RecentChangePump"/> class.</summary>
        /// <param name="dispatcher">The owning dispatcher.</param>
        /// <param name="manager">The borrowed GTK manager.</param>
        internal RecentChangePump(Dispatcher dispatcher, nint manager)
        {
            _dispatcher = dispatcher;
            _manager = manager;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpIntervalMilliseconds) };
            _timer.Tick += OnTick;
            _handler = OnChanged;

            // Connect after GTK's class handler so the signal observes its completed write.
            _signal = NativeMethods.Connect(manager, "changed", Marshal.GetFunctionPointerForDelegate(_handler), 0, 0, 1);
        }

        /// <summary>Tracks changes following the next registration.</summary>
        internal void BeforeAdd() => _changed = false;

        /// <summary>Records a successful registration.</summary>
        internal void ItemAdded() => _added = true;

        /// <summary>Starts the pump when a write remains pending.</summary>
        internal void StartOrDispose()
        {
            if (!_added || _changed || _dispatcher.HasShutdownStarted || _signal == 0)
            {
                Dispose();
                return;
            }

            _dispatcher.ShutdownStarted += OnShutdown;
            _timer.Start();
        }

        /// <summary>Records completion of GTK's changed handler.</summary>
        /// <param name="manager">The emitting manager.</param>
        /// <param name="data">The callback data.</param>
        private void OnChanged(nint manager, nint data) => _changed = true;

        /// <summary>Flushes a pending GTK change before releasing the observer during shutdown.</summary>
        /// <param name="sender">The dispatcher.</param>
        /// <param name="e">The event data.</param>
        private void OnShutdown(object? sender, EventArgs e)
        {
            try
            {
                if (_added && !_changed && RecentFilesEnabled())
                {
                    // GTK's changed class handler writes its pending bookmark data synchronously.
                    NativeMethods.EmitRecentChanged(_manager, "changed");
                }
            }
            catch (Exception exception) when (IsBestEffortFailure(exception))
            {
                // Recent history is best effort and must not prevent dispatcher shutdown.
            }
            finally
            {
                Dispose();
            }
        }

        /// <summary>Pumps ready native events without blocking.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="e">The event data.</param>
        private void OnTick(object? sender, EventArgs e)
        {
            try
            {
                if (_dispatcher.HasShutdownStarted || !RecentFilesEnabled())
                {
                    Dispose();
                    return;
                }

                _started ??= Stopwatch.GetTimestamp();

                for (var count = 0; count < EventBurst && !_changed; count++)
                {
                    if (NativeMethods.IterateMainContext(0, 0) == 0)
                    {
                        break;
                    }
                }

                if (_changed || Stopwatch.GetElapsedTime(_started.Value) >= TimeSpan.FromSeconds(TimeoutSeconds))
                {
                    Dispose();
                }
            }
            catch (Exception exception) when (IsBestEffortFailure(exception))
            {
                Dispose();
            }
        }

        /// <summary>Stops the timer and disconnects the native signal.</summary>
        private void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _timer.Stop();
            _timer.Tick -= OnTick;
            _dispatcher.ShutdownStarted -= OnShutdown;
            if (_signal != 0)
            {
                NativeMethods.Disconnect(_manager, _signal);
            }

            GC.KeepAlive(_handler);
        }
    }
}
