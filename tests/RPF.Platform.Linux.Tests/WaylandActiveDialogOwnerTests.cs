// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises default dialog ownership against a real Wayland compositor.</summary>
[NotInParallel]
public sealed partial class WaylandActiveDialogOwnerTests
{
    /// <summary>The title used to identify the test chooser.</summary>
    private const string DialogTitle = "RPF active Wayland owner test";

    /// <summary>The GTK cancellation response.</summary>
    private const int Cancel = -6;

    /// <summary>The interval between activation checks and chooser polls.</summary>
    private const int TickMilliseconds = 50;

    /// <summary>The maximum wait for activation or the chooser.</summary>
    private const int TimeoutMilliseconds = 10_000;

    /// <summary>An ownerless chooser suppresses input for the active secondary window without changing its enabled state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerlessChooserUsesActiveSecondaryWindow()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_ACTIVE_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_ACTIVE_DIALOG_OWNER_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var result = await Task.Run(static () => RunDialog(false));
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.MainVisible).IsTrue();
        await Assert.That(result.SecondaryVisible).IsTrue();
        await Assert.That(result.MainEnabledDuring).IsTrue();
        await Assert.That(result.SecondaryEnabledDuring).IsTrue();
        await Assert.That(result.DuringSuppression.Main).IsFalse();
        await Assert.That(result.DuringSuppression.Secondary).IsTrue();
        await Assert.That(result.MainEnabledAfter).IsTrue();
        await Assert.That(result.SecondaryEnabledAfter).IsTrue();
        await Assert.That(result.EnabledChanges).IsEqualTo(0);
    }

    /// <summary>Keyboard focus selects the secondary owner when both top-levels report active.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerlessChooserUsesFocusWhenBothWindowsAreActive()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_AMBIGUOUS_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_AMBIGUOUS_DIALOG_OWNER_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var result = await Task.Run(static () => RunDialog(true));
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.MainVisible).IsTrue();
        await Assert.That(result.SecondaryVisible).IsTrue();
        await Assert.That(result.MainEnabledDuring).IsTrue();
        await Assert.That(result.SecondaryEnabledDuring).IsTrue();
        await Assert.That(result.DuringSuppression.Main).IsFalse();
        await Assert.That(result.DuringSuppression.Secondary).IsTrue();
        await Assert.That(result.MainEnabledAfter).IsTrue();
        await Assert.That(result.SecondaryEnabledAfter).IsTrue();
        await Assert.That(result.EnabledChanges).IsEqualTo(0);
    }

    /// <summary>An application change to the owner during a chooser is not restored away.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerEnabledChangeDuringChooserPersists()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_WAYLAND_ACTIVE_DIALOG_OWNER_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Wayland display with RPF_WAYLAND_ACTIVE_DIALOG_OWNER_TESTS=1.");
            return;
        }

        VerifyIsolation();
        var result = await Task.Run(static () => RunDialog(false, true));
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.SecondaryEnabledDuring).IsTrue();
        await Assert.That(result.DuringSuppression.Secondary).IsTrue();
        await Assert.That(result.SecondaryEnabledAfter).IsFalse();
        await Assert.That(result.EnabledChanges).IsEqualTo(1);
    }

    /// <summary>Requires isolated GTK and RPF storage without changing the process environment.</summary>
    internal static void VerifyIsolation()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ||
            Environment.GetEnvironmentVariable("GDK_BACKEND") != "wayland" ||
            Environment.GetEnvironmentVariable("GSETTINGS_BACKEND") != "memory")
        {
            throw new InvalidOperationException("Set WAYLAND_DISPLAY, GDK_BACKEND=wayland and GSETTINGS_BACKEND=memory for this test.");
        }

        var paths = new HashSet<string>(StringComparer.Ordinal);
        VerifyDirectory("XDG_DATA_HOME", NativeMethods.GetUserDataDirectory(), paths);
        VerifyDirectory("XDG_STATE_HOME", NativeMethods.GetUserStateDirectory(), paths);
        VerifyDirectory("XDG_CONFIG_HOME", NativeMethods.GetUserConfigDirectory(), paths);
        VerifyDirectory("XDG_CACHE_HOME", NativeMethods.GetUserCacheDirectory(), paths);
    }

    /// <summary>Checks an empty temporary directory and GLib's cached value.</summary>
    /// <param name="variable">The XDG environment variable.</param>
    /// <param name="glibPath">The corresponding GLib cached path.</param>
    /// <param name="paths">The distinct directories already checked.</param>
    private static void VerifyDirectory(string variable, nint glibPath, HashSet<string> paths)
    {
        var value = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrEmpty(value) || !Path.IsPathFullyQualified(value))
        {
            throw new InvalidOperationException($"{variable} must name an isolated temporary directory.");
        }

        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
        var directory = new DirectoryInfo(path);
        var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath()));
        var cached = Marshal.PtrToStringUTF8(glibPath);
        if (!IsIsolatedDirectory(directory, temporary) ||
            !string.Equals(Path.TrimEndingDirectorySeparator(cached ?? string.Empty), path, StringComparison.Ordinal) ||
            !paths.Add(path))
        {
            throw new InvalidOperationException($"{variable} must be a distinct, non-symlink rpf-dialog-test-* directory directly under the temporary directory and match GLib's cached path.");
        }

        using var entries = directory.EnumerateFileSystemInfos().GetEnumerator();
        if (!entries.MoveNext())
        {
            return;
        }

        throw new InvalidOperationException($"{variable} must be empty before this test starts.");
    }

    /// <summary>Checks the location and identity of an isolated directory.</summary>
    /// <param name="directory">The directory to inspect.</param>
    /// <param name="temporary">The normalized temporary directory.</param>
    /// <returns>Whether the directory satisfies the isolation requirements.</returns>
    private static bool IsIsolatedDirectory(DirectoryInfo directory, string temporary) =>
        directory.Exists && directory.LinkTarget is null &&
        string.Equals(directory.Parent?.FullName, temporary, StringComparison.Ordinal) &&
        directory.Name.StartsWith("rpf-dialog-test-", StringComparison.Ordinal);

    /// <summary>Creates the application and drives both native event loops on a dedicated thread.</summary>
    /// <param name="ambiguous">Whether to require both top-levels to report activation.</param>
    /// <param name="changeOwner">Whether application code disables the selected owner during presentation.</param>
    /// <returns>The chooser and window state observed during and after cancellation.</returns>
    private static (bool? Result, bool MainVisible, bool SecondaryVisible, bool MainEnabledDuring, bool SecondaryEnabledDuring,
        bool MainEnabledAfter, bool SecondaryEnabledAfter, (bool Main, bool Secondary) DuringSuppression, int EnabledChanges)
        RunDialog(bool ambiguous, bool changeOwner = false)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        using var backend = new WaylandNativeWindowBackend();
        try
        {
            PlatformWpfBootstrap.Initialize(backend);
            var factory = new CapturingFactory(PresentationRuntime.HostFactory ?? throw new InvalidOperationException("No host factory was installed."));
            PresentationRuntime.HostFactory = factory;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            var main = new Window { Title = "RPF Wayland main" };
            var secondary = new Window { Title = "RPF Wayland active secondary" };
            app.MainWindow = main;
            main.Show();
            secondary.Show();
            var activeHost = factory.GetHost(secondary) as IActiveWindowHost
                ?? throw new InvalidOperationException("The secondary host cannot report activation.");
            var mainHost = factory.GetHost(main) as IActiveWindowHost
                ?? throw new InvalidOperationException("The main host cannot report activation.");
            if (ambiguous)
            {
                WaitForAmbiguousFocus(session, mainHost, activeHost);
            }
            else
            {
                WaitForSecondaryActivation(session, main, secondary, mainHost, activeHost);
            }

            return ShowDialog(main, secondary, changeOwner);
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Waits for both activated top-levels and known keyboard focus on the secondary.</summary>
    /// <param name="session">The application session to pump.</param>
    /// <param name="main">The main activation and focus host.</param>
    /// <param name="secondary">The secondary activation and focus host.</param>
    private static void WaitForAmbiguousFocus(ApplicationSession session, IActiveWindowHost main, IActiveWindowHost secondary)
    {
        if (main is not IDialogOwnerFocusHost mainFocus || secondary is not IDialogOwnerFocusHost secondaryFocus)
        {
            throw new InvalidOperationException("The hosts cannot report dialog-owner focus.");
        }

        using var pace = new ManualResetEventSlim(false);
        var start = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            _ = session.Pump();
            if (main.IsActive && secondary.IsActive && mainFocus.HasDialogOwnerFocus == false && secondaryFocus.HasDialogOwnerFocus.GetValueOrDefault())
            {
                return;
            }

            _ = pace.Wait(TickMilliseconds);
        }

        var mainState = $"main active={main.IsActive}, focus={mainFocus.HasDialogOwnerFocus}";
        var secondaryState = $"secondary active={secondary.IsActive}, focus={secondaryFocus.HasDialogOwnerFocus}";
        throw new InvalidOperationException($"The compositor did not report two active windows with secondary focus: {mainState}; {secondaryState}.");
    }

    /// <summary>Waits for both the old deactivation and the new activation to be processed.</summary>
    /// <param name="session">The application session to pump.</param>
    /// <param name="main">The main window.</param>
    /// <param name="secondary">The secondary window.</param>
    /// <param name="mainHost">The main window's activation source.</param>
    /// <param name="activeHost">The secondary window's activation source.</param>
    private static void WaitForSecondaryActivation(ApplicationSession session, Window main, Window secondary, IActiveWindowHost mainHost, IActiveWindowHost activeHost)
    {
        using var pace = new ManualResetEventSlim(false);
        var start = Stopwatch.GetTimestamp();
        while ((!activeHost.IsActive || mainHost.IsActive) && Stopwatch.GetElapsedTime(start).TotalMilliseconds < TimeoutMilliseconds)
        {
            _ = session.Pump();
            _ = pace.Wait(TickMilliseconds);
        }

        if (activeHost.IsActive && !mainHost.IsActive && main.IsVisible && secondary.IsVisible && main.IsEnabled && secondary.IsEnabled)
        {
            return;
        }

        var activation = $"main active={mainHost.IsActive}, secondary active={activeHost.IsActive}";
        var visibility = $"main visible={main.IsVisible}, secondary visible={secondary.IsVisible}";
        var enabled = $"main enabled={main.IsEnabled}, secondary enabled={secondary.IsEnabled}";
        throw new InvalidOperationException($"The compositor did not activate the secondary window: {activation}; {visibility}; {enabled}.");
    }

    /// <summary>Observes and cancels the chooser after it appears.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="secondary">The active secondary window.</param>
    /// <param name="changeOwner">Whether to disable the owner from application code.</param>
    /// <returns>The chooser and window state observed during and after cancellation.</returns>
    private static (bool? Result, bool MainVisible, bool SecondaryVisible, bool MainEnabledDuring, bool SecondaryEnabledDuring,
        bool MainEnabledAfter, bool SecondaryEnabledAfter, (bool Main, bool Secondary) DuringSuppression, int EnabledChanges) ShowDialog(
        Window main,
        Window secondary,
        bool changeOwner)
    {
        var mainVisible = false;
        var secondaryVisible = false;
        var mainEnabled = false;
        var secondaryEnabled = true;
        var suppression = (Main: false, Secondary: false);
        var enabledChanges = 0;
        secondary.IsEnabledChanged += (_, _) => enabledChanges++;
        var found = false;
        var start = Stopwatch.GetTimestamp();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            var chooser = FindChooser();
            if (chooser != 0)
            {
                // Observe once: the chooser can stay visible for later ticks after the response, by which time this test has changed the owner.
                if (!found)
                {
                    found = true;
                    mainVisible = main.IsVisible;
                    secondaryVisible = secondary.IsVisible;
                    mainEnabled = main.IsEnabled;
                    secondaryEnabled = secondary.IsEnabled;
                    if (changeOwner)
                    {
                        secondary.IsEnabled = false;
                    }

                    suppression = (((PlatformWpfWindow)main.NativeHost!).IsDialogInputSuppressed, ((PlatformWpfWindow)secondary.NativeHost!).IsDialogInputSuppressed);
                }

                NativeMethods.Respond(chooser, Cancel);
            }
            else if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= TimeoutMilliseconds)
            {
                throw new TimeoutException("The GTK chooser did not appear on the isolated Wayland display.");
            }
        };
        try
        {
            var dialog = new OpenFolderDialog { Title = DialogTitle, InitialDirectory = Path.GetTempPath(), AddToRecent = false };
            timer.Start();
            var result = dialog.ShowDialog();
            if (!found)
            {
                throw new InvalidOperationException("The GTK chooser returned without being observed.");
            }

            return (result, mainVisible, secondaryVisible, mainEnabled, secondaryEnabled, main.IsEnabled, secondary.IsEnabled, suppression, enabledChanges);
        }
        finally
        {
            timer.Stop();
        }
    }

    /// <summary>Finds this test's visible GTK chooser.</summary>
    /// <returns>The borrowed widget or zero.</returns>
    private static nint FindChooser()
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var widget = Marshal.ReadIntPtr(node);
                if (Marshal.PtrToStringUTF8(NativeMethods.GetTitle(widget)) == DialogTitle && NativeMethods.IsVisible(widget) != 0)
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

    /// <summary>Declares GTK and GLib operations used by this test.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Lists GTK top-level windows.</summary>
        /// <returns>An owned list of borrowed widgets.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint ListWindows();

        /// <summary>Gets a GTK window title.</summary>
        /// <param name="window">The GTK window.</param>
        /// <returns>The borrowed UTF-8 title.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetTitle(nint window);

        /// <summary>Checks whether a widget is visible.</summary>
        /// <param name="widget">The GTK widget.</param>
        /// <returns>Nonzero when visible.</returns>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsVisible(nint widget);

        /// <summary>Sends a response to the chooser.</summary>
        /// <param name="dialog">The GTK dialog.</param>
        /// <param name="response">The response identifier.</param>
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void Respond(nint dialog, int response);

        /// <summary>Frees a GLib list without freeing its borrowed elements.</summary>
        /// <param name="list">The list.</param>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void FreeList(nint list);

        /// <summary>Gets GLib's cached data directory.</summary>
        /// <returns>The borrowed UTF-8 path.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_data_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserDataDirectory();

        /// <summary>Gets GLib's cached state directory.</summary>
        /// <returns>The borrowed UTF-8 path.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_state_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserStateDirectory();

        /// <summary>Gets GLib's cached configuration directory.</summary>
        /// <returns>The borrowed UTF-8 path.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_config_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserConfigDirectory();

        /// <summary>Gets GLib's cached cache directory.</summary>
        /// <returns>The borrowed UTF-8 path.</returns>
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_get_user_cache_dir")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetUserCacheDirectory();
    }

    /// <summary>Captures the actual platform host without changing its behavior.</summary>
    /// <param name="inner">The platform host factory.</param>
    private sealed class CapturingFactory(IPresentationHostFactory inner) : IPresentationHostFactory, IHiddenWindowHostFactory
    {
        /// <summary>Stores each window's actual platform host.</summary>
        private readonly Dictionary<Window, IWindowHost> _hosts = [];

        /// <inheritdoc />
        public IWindowHost Create(Window window)
        {
            var host = inner.Create(window);
            _hosts.Add(window, host);
            return host;
        }

        /// <inheritdoc />
        public IWindowHost? CreateHidden(Window window)
        {
            var host = (inner as IHiddenWindowHostFactory)?.CreateHidden(window);
            if (host is not null)
            {
                _hosts.Add(window, host);
            }

            return host;
        }

        /// <summary>Returns the host created for a window.</summary>
        /// <param name="window">The managed window.</param>
        /// <returns>The actual platform host.</returns>
        public IWindowHost GetHost(Window window) => _hosts[window];
    }
}
