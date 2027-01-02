// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises GTK transient ownership on an isolated X11 server.</summary>
[NotInParallel]
public sealed partial class X11GtkDialogOwnerTests
{
    /// <summary>The test chooser title.</summary>
    private const string Title = "RPF isolated X11 owner test";

    /// <summary>The GTK cancellation response.</summary>
    private const int Cancel = -6;

    /// <summary>The GTK acceptance response.</summary>
    private const int Accept = -3;

    /// <summary>The test watchdog duration.</summary>
    private const int WatchdogSeconds = 30;

    /// <summary>The chooser polling timeout.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The polling interval.</summary>
    private const int TickMilliseconds = 50;

    /// <summary>Allows GTK to populate the initial selection.</summary>
    private const int SelectionTick = 4;

    /// <summary>The foreign owner width and height.</summary>
    private const uint OwnerSize = 100;

    /// <summary>A retried chooser remains transient for the foreign X11 owner, which survives cancellation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChooserUsesForeignX11OwnerAcrossVeto()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_X11_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Xvfb display with RPF_X11_DIALOG_OWNER_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var observations = await Task.Run(static () => (Dialog: RunDialog(), Invalid: RunInvalidOwners())).WaitAsync(TimeSpan.FromSeconds(WatchdogSeconds));
        var result = observations.Dialog;
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.FirstParent).IsEqualTo(result.Owner);
        await Assert.That(result.RetryParent).IsEqualTo(result.Owner);
        await Assert.That(result.Vetoes).IsEqualTo(1);
        await Assert.That(result.OwnerEnabled).IsTrue();
        await Assert.That(result.OwnerSurvived).IsTrue();
        await Assert.That(observations.Invalid.WrongDisplay).IsTrue();
        await Assert.That(observations.Invalid.ZeroId).IsTrue();
        await Assert.That(observations.Invalid.DestroyedId).IsTrue();
        await Assert.That(observations.Invalid.LiveOwnerSurvived).IsTrue();
    }

    /// <summary>Requires an isolated display and storage.</summary>
    private static void VerifyIsolation()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) ||
            Environment.GetEnvironmentVariable("GDK_BACKEND") != "x11" ||
            Environment.GetEnvironmentVariable("GSETTINGS_BACKEND") != "memory")
        {
            throw new InvalidOperationException("Set DISPLAY to an isolated Xvfb server, GDK_BACKEND=x11 and GSETTINGS_BACKEND=memory.");
        }

        var paths = new HashSet<string>(StringComparer.Ordinal);
        VerifyDirectory("XDG_DATA_HOME", NativeMethods.GetUserDataDirectory(), paths);
        VerifyDirectory("XDG_STATE_HOME", NativeMethods.GetUserStateDirectory(), paths);
        VerifyDirectory("XDG_CONFIG_HOME", NativeMethods.GetUserConfigDirectory(), paths);
        VerifyDirectory("XDG_CACHE_HOME", NativeMethods.GetUserCacheDirectory(), paths);
    }

    /// <summary>Requires a distinct, empty temporary directory matching GLib's cached path.</summary>
    /// <param name="variable">The environment variable.</param>
    /// <param name="cachedPath">The GLib path.</param>
    /// <param name="paths">Previously checked paths.</param>
    private static void VerifyDirectory(string variable, nint cachedPath, HashSet<string> paths)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrEmpty(value) || !Path.IsPathFullyQualified(value))
        {
            throw new InvalidOperationException($"{variable} must name an isolated temporary directory.");
        }

        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
        var directory = new DirectoryInfo(path);
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        using var entries = directory.Exists ? directory.EnumerateFileSystemInfos().GetEnumerator() : null;
        var cached = Path.TrimEndingDirectorySeparator(Marshal.PtrToStringUTF8(cachedPath) ?? string.Empty);
        if (IsIsolatedDirectory(directory, temporary) && string.Equals(cached, path, StringComparison.Ordinal) &&
            paths.Add(path) && !entries!.MoveNext())
        {
            return;
        }

        throw new InvalidOperationException($"{variable} must be an empty, distinct, non-symlink rpf-dialog-test-* directory directly under the temporary directory and match GLib's cached path.");
    }

    /// <summary>Checks a temporary directory's location and identity.</summary>
    /// <param name="directory">The candidate directory.</param>
    /// <param name="temporary">The temporary directory.</param>
    /// <returns>Whether the location is safe for this test.</returns>
    private static bool IsIsolatedDirectory(DirectoryInfo directory, string temporary) =>
        directory.Exists && directory.LinkTarget is null &&
        string.Equals(directory.Parent?.FullName, temporary, StringComparison.Ordinal) &&
        directory.Name.StartsWith("rpf-dialog-test-", StringComparison.Ordinal);

    /// <summary>Runs the GTK chooser using a foreign Xlib owner.</summary>
    /// <returns>The observed owner and chooser state.</returns>
    private static DialogResult RunDialog()
    {
        var ownerDisplay = NativeMethods.OpenDisplay(null);
        var observer = NativeMethods.OpenDisplay(null);
        if (ownerDisplay == 0 || observer == 0)
        {
            if (ownerDisplay != 0)
            {
                _ = NativeMethods.CloseDisplay(ownerDisplay);
            }

            if (observer != 0)
            {
                _ = NativeMethods.CloseDisplay(observer);
            }

            throw new InvalidOperationException("Could not open the isolated X11 display.");
        }

        var xid = NativeMethods.CreateSimpleWindow(ownerDisplay, NativeMethods.DefaultRootWindow(ownerDisplay), 0, 0, OwnerSize, OwnerSize, 0, 0, 0);
        _ = NativeMethods.MapWindow(ownerDisplay, xid);
        _ = NativeMethods.Sync(ownerDisplay, 0);
        var previousFactory = PresentationRuntime.HostFactory;
        var owner = new Window { Title = "RPF X11 foreign owner" };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        try
        {
            PresentationRuntime.HostFactory = new HostFactory((ulong)xid, Environment.GetEnvironmentVariable("DISPLAY"));
            return new DialogDriver(observer, xid).Run(owner, timer);
        }
        finally
        {
            timer.Stop();
            owner.Close();
            PresentationRuntime.HostFactory = previousFactory;
            if (OwnerExists(ownerDisplay, xid))
            {
                _ = NativeMethods.DestroyWindow(ownerDisplay, xid);
            }

            _ = NativeMethods.CloseDisplay(observer);
            _ = NativeMethods.CloseDisplay(ownerDisplay);
        }
    }

    /// <summary>Checks owner survival without allowing Xlib's default error handler to abort.</summary>
    /// <param name="display">The observation connection.</param>
    /// <param name="xid">The foreign window ID.</param>
    /// <returns>Whether the window still exists.</returns>
    private static unsafe bool OwnerExists(nint display, nuint xid)
    {
        // Xlib's default error handler terminates the process if the window was destroyed.
        var previousHandler = NativeMethods.SetErrorHandler((nint)(delegate* unmanaged[Cdecl]<nint, nint, int>)&IgnoreXError);
        try
        {
            return NativeMethods.GetGeometry(display, xid, out _, out _, out _, out _, out _, out _, out _) != 0;
        }
        finally
        {
            _ = NativeMethods.SetErrorHandler(previousHandler);
        }
    }

    /// <summary>Allows a missing test window to be reported as a failed assertion.</summary>
    /// <param name="display">The X display.</param>
    /// <param name="error">The X error event.</param>
    /// <returns>Zero.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static int IgnoreXError(nint display, nint error) => 0;

    /// <summary>Finds this test's visible GTK chooser from any thread.</summary>
    /// <returns>The borrowed widget, or zero.</returns>
    private static nint FindChooser() => GtkTestDispatcher.Invoke(FindChooserOnGtkThread);

    /// <summary>Responds to the visible chooser on the GTK thread.</summary>
    /// <param name="response">The GTK response.</param>
    /// <returns>Whether the chooser was still visible.</returns>
    private static bool Respond(int response) => GtkTestDispatcher.Invoke(() =>
    {
        var chooser = FindChooserOnGtkThread();
        if (chooser == 0)
        {
            return false;
        }

        NativeMethods.Respond(chooser, response);
        return true;
    });

    /// <summary>Selects the temporary folder on the GTK thread, and accepts it once GTK reports it as the selection.</summary>
    /// <param name="dialog">The visible chooser dialog.</param>
    /// <returns>Whether this call accepted the folder.</returns>
    private static bool TryAcceptTemporaryFolder(nint dialog)
    {
        // GTK loads the folder in the background; a response sent before that has no selection to accept.
        var chooser = GtkChooserLookup.Find(dialog);
        var selected = NativeMethods.GetFilename(chooser);
        var path = Marshal.PtrToStringUTF8(selected);
        NativeMethods.Free(selected);
        var target = Path.TrimEndingDirectorySeparator(Path.GetTempPath());
        if (path != target)
        {
            _ = NativeMethods.SetFilename(chooser, target);
            return false;
        }

        NativeMethods.Respond(dialog, Accept);
        return true;
    }

    /// <summary>Finds this test's visible GTK chooser on the thread that owns it.</summary>
    /// <returns>The borrowed widget, or zero.</returns>
    private static nint FindChooserOnGtkThread()
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var widget = Marshal.ReadIntPtr(node);
                if (Marshal.PtrToStringUTF8(NativeMethods.GetTitle(widget)) == Title && NativeMethods.IsVisible(widget) != 0)
                {
                    return widget;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeList(list);
        }
    }

    /// <summary>Declares native X11, GTK and GLib operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Calls the native OpenDisplay operation.</summary>
        /// <param name="name">The name argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XOpenDisplay", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint OpenDisplay(string? name);

        /// <summary>Calls the native CloseDisplay operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XCloseDisplay")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int CloseDisplay(nint display);

        /// <summary>Calls the native DefaultRootWindow operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XDefaultRootWindow")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nuint DefaultRootWindow(nint display);

        /// <summary>Calls the native CreateSimpleWindow operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <param name="parent">The parent argument.</param>
        /// <param name="x">The x argument.</param>
        /// <param name="y">The y argument.</param>
        /// <param name="width">The width argument.</param>
        /// <param name="height">The height argument.</param>
        /// <param name="borderWidth">The borderWidth argument.</param>
        /// <param name="border">The border argument.</param>
        /// <param name="background">The background argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XCreateSimpleWindow")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nuint CreateSimpleWindow(nint display, nuint parent, int x, int y, uint width, uint height, uint borderWidth, nuint border, nuint background);

        /// <summary>Calls the native MapWindow operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <param name="window">The window argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XMapWindow")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int MapWindow(nint display, nuint window);

        /// <summary>Calls the native DestroyWindow operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <param name="window">The window argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XDestroyWindow")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int DestroyWindow(nint display, nuint window);

        /// <summary>Calls the native Sync operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <param name="discard">The discard argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XSync")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int Sync(nint display, int discard);

        /// <summary>Calls the native GetTransientForHint operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <param name="window">The window argument.</param>
        /// <param name="parent">The parent argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XGetTransientForHint")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int GetTransientForHint(nint display, nuint window, out nuint parent);

        /// <summary>Calls the native GetGeometry operation.</summary>
        /// <param name="display">The display argument.</param>
        /// <param name="window">The window argument.</param>
        /// <param name="root">The root argument.</param>
        /// <param name="x">The x argument.</param>
        /// <param name="y">The y argument.</param>
        /// <param name="width">The width argument.</param>
        /// <param name="height">The height argument.</param>
        /// <param name="borderWidth">The borderWidth argument.</param>
        /// <param name="depth">The depth argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XGetGeometry")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int GetGeometry(nint display, nuint window, out nuint root, out int x, out int y, out uint width, out uint height, out uint borderWidth, out uint depth);

        /// <summary>Calls the native SetErrorHandler operation.</summary>
        /// <param name="handler">The handler argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libX11.so.6", EntryPoint = "XSetErrorHandler")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint SetErrorHandler(nint handler);

        /// <summary>Calls the native ListWindows operation.</summary>
        /// <returns>The native result.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint ListWindows();

        /// <summary>Calls the native GetTitle operation.</summary>
        /// <param name="window">The window argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetTitle(nint window);

        /// <summary>Calls the native IsVisible operation.</summary>
        /// <param name="widget">The widget argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsVisible(nint widget);

        /// <summary>Calls the native GetWidgetWindow operation.</summary>
        /// <param name="widget">The widget argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_window")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetWidgetWindow(nint widget);

        /// <summary>Calls the native GetXid operation.</summary>
        /// <param name="window">The window argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libgdk-3.so.0", EntryPoint = "gdk_x11_window_get_xid")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nuint GetXid(nint window);

        /// <summary>Calls the native SetFilename operation.</summary>
        /// <param name="chooser">The chooser argument.</param>
        /// <param name="path">The path argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_set_filename", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int SetFilename(nint chooser, string path);

        /// <summary>Calls the native GetFilename operation.</summary>
        /// <param name="chooser">The chooser argument.</param>
        /// <returns>The owned path, or zero without a selection.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_chooser_get_filename")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetFilename(nint chooser);

        /// <summary>Calls the native Free operation.</summary>
        /// <param name="memory">The memory argument.</param>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_free")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void Free(nint memory);

        /// <summary>Calls the native Respond operation.</summary>
        /// <param name="chooser">The chooser argument.</param>
        /// <param name="response">The response argument.</param>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void Respond(nint chooser, int response);

        /// <summary>Calls the native FreeList operation.</summary>
        /// <param name="list">The list argument.</param>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void FreeList(nint list);

        /// <summary>Calls the native GetUserDataDirectory operation.</summary>
        /// <returns>The native result.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_data_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserDataDirectory();

        /// <summary>Calls the native GetUserStateDirectory operation.</summary>
        /// <returns>The native result.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_state_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserStateDirectory();

        /// <summary>Calls the native GetUserConfigDirectory operation.</summary>
        /// <returns>The native result.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_config_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserConfigDirectory();

        /// <summary>Calls the native GetUserCacheDirectory operation.</summary>
        /// <returns>The native result.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_cache_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserCacheDirectory();
    }

    /// <summary>Drives a chooser and records native transient hints.</summary>
    /// <param name="observer">The separate X11 observation connection.</param>
    /// <param name="xid">The owner window ID.</param>
    private sealed class DialogDriver(nint observer, nuint xid)
    {
        /// <summary>The initial transient hint.</summary>
        private ulong _firstParent;

        /// <summary>The transient hint after veto.</summary>
        private ulong _retryParent;

        /// <summary>The number of accepted selections vetoed.</summary>
        private int _vetoes;

        /// <summary>The number of chooser polls.</summary>
        private int _ticks;

        /// <summary>Whether the selection was accepted; later polls wait for its veto.</summary>
        private bool _accepted;

        /// <summary>The chooser start timestamp.</summary>
        private long _started;

        /// <summary>Shows and drives the chooser.</summary>
        /// <param name="owner">The managed owner.</param>
        /// <param name="timer">The polling timer.</param>
        /// <returns>The observed state.</returns>
        public DialogResult Run(Window owner, DispatcherTimer timer)
        {
            var dialog = new OpenFolderDialog { Title = Title, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
            dialog.FolderOk += (_, args) =>
            {
                _vetoes++;
                args.Cancel = true;
            };
            _started = Stopwatch.GetTimestamp();
            timer.Tick += OnTick;
            owner.Show();
            timer.Start();
            var result = dialog.ShowDialog(owner);
            _ = NativeMethods.Sync(observer, 0);
            return new(result, (ulong)xid, _firstParent, _retryParent, _vetoes, owner.IsEnabled, OwnerExists(observer, xid));
        }

        /// <summary>Observes the chooser and responds to it.</summary>
        /// <param name="sender">The timer.</param>
        /// <param name="args">The event arguments.</param>
        private void OnTick(object? sender, EventArgs args)
        {
            _ticks++;
            var vetoed = _vetoes > 0;
            var expired = Stopwatch.GetElapsedTime(_started) > TimeSpan.FromSeconds(TimeoutSeconds);
            if (!GtkTestDispatcher.Invoke(() => Drive(vetoed, expired)) && expired)
            {
                throw new TimeoutException("The X11 GTK chooser did not appear.");
            }
        }

        /// <summary>Drives the live widget only on its GTK thread.</summary>
        /// <param name="vetoed">Whether the caller has vetoed the selection.</param>
        /// <param name="expired">Whether the chooser must be dismissed now.</param>
        /// <returns>Whether the chooser was visible.</returns>
        private bool Drive(bool vetoed, bool expired)
        {
            var chooser = FindChooserOnGtkThread();
            if (chooser == 0)
            {
                return false;
            }

            var gdkWindow = NativeMethods.GetWidgetWindow(chooser);
            var chooserXid = gdkWindow == 0 ? 0 : NativeMethods.GetXid(gdkWindow);
            if (chooserXid == 0)
            {
                return true;
            }

            _ = NativeMethods.Sync(observer, 0);
            _ = NativeMethods.GetTransientForHint(observer, chooserXid, out var parent);
            if (vetoed || expired)
            {
                _retryParent = (ulong)parent;
                NativeMethods.Respond(chooser, Cancel);
                return true;
            }

            _firstParent = (ulong)parent;
            _accepted = _accepted || (_ticks >= SelectionTick && TryAcceptTemporaryFolder(chooser));
            return true;
        }
    }

    /// <summary>Creates the foreign X11 owner host.</summary>
    /// <param name="xid">The window ID.</param>
    /// <param name="displayName">The X11 display.</param>
    private sealed class HostFactory(ulong xid, string? displayName) : IPresentationHostFactory
    {
        /// <summary>Gets the last host created by this factory.</summary>
        public Host? Created { get; private set; }

        /// <inheritdoc />
        public IWindowHost Create(Window window) => Created = new(xid, displayName);
    }

    /// <summary>Represents an externally owned X11 window.</summary>
    /// <param name="xid">The window ID.</param>
    /// <param name="displayName">The X11 display.</param>
    private sealed class Host(ulong xid, string? displayName) : IX11DialogParentHost, IWaylandDialogParentHost, IDialogModalHost
    {
        /// <summary>Gets the number of acquired modal leases.</summary>
        public int ModalEntries { get; private set; }

        /// <summary>Gets the number of released modal leases.</summary>
        public int ModalExits { get; private set; }

        /// <summary>Gets whether at least one modal lease remains active.</summary>
        public bool ModalActive => ModalEntries != ModalExits;

        /// <inheritdoc />
        public ulong X11WindowId => xid;

        /// <inheritdoc />
        public string? X11DisplayName => displayName;

        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public IDisposable? TryExportDialogParent(Action<string> handleReady) =>
            throw new InvalidOperationException("An X11 chooser must not request a Wayland parent.");

        /// <inheritdoc />
        public IDisposable EnterDialogModal()
        {
            ModalEntries++;
            return new TestModalLease(() => ModalExits++);
        }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Pump() { }

        /// <inheritdoc />
        public void Invalidate() { }

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Releases a fake dialog-modal lease exactly once.</summary>
    /// <param name="release">The release callback.</param>
    private sealed class TestModalLease(Action release) : IDisposable
    {
        /// <summary>The pending release callback.</summary>
        private Action? _release = release;

        /// <inheritdoc />
        public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
    }

    /// <summary>Stores the observed chooser and owner state.</summary>
    /// <param name="Result">The dialog result.</param>
    /// <param name="Owner">The owner XID.</param>
    /// <param name="FirstParent">The initial transient owner.</param>
    /// <param name="RetryParent">The retried transient owner.</param>
    /// <param name="Vetoes">The veto count.</param>
    /// <param name="OwnerEnabled">Whether the owner was restored.</param>
    /// <param name="OwnerSurvived">Whether the X11 owner survived.</param>
    private sealed record DialogResult(bool? Result, ulong Owner, ulong FirstParent, ulong RetryParent, int Vetoes, bool OwnerEnabled, bool OwnerSurvived);
}
