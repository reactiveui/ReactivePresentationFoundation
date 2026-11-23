// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies shared GTK ownership and caller cancellation of native message boxes.</summary>
[NotInParallel]
public sealed partial class GtkMessageBoxIntegrationTests
{
    /// <summary>The isolated dialog title.</summary>
    private const string Title = "RPF shared GTK message box test";

    /// <summary>The GTK right-to-left text direction value.</summary>
    private const int RightToLeftDirection = 2;

    /// <summary>The caller timer interval in milliseconds.</summary>
    private const int TimerIntervalMilliseconds = 10;

    /// <summary>The maximum time to wait for a dialog.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>Caller timers remain responsive and GTK destroys the dialog before returning its response.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResponseAndCleanupRunOnSharedWorker()
    {
        RequireDesktop();
        var result = await RunOnThread(shutdown: false).WaitAsync(Timeout);
        await Assert.That(result.Result).IsEqualTo(MessageBoxResult.TryAgain);
        await Assert.That(result.WorkerThread).IsNotEqualTo(result.CallerThread);
        await Assert.That(result.DestroyThread).IsEqualTo(result.WorkerThread);
        await Assert.That(result.TimerTicks).IsGreaterThan(0);
        await Assert.That(result.DefaultResponse).IsEqualTo((int)MessageBoxResult.Continue);
        await Assert.That(result.Direction).IsEqualTo(RightToLeftDirection);
    }

    /// <summary>Caller shutdown closes and destroys the worker dialog before the synchronous call returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallerShutdownCancelsAndJoinsNativeCleanup()
    {
        RequireDesktop();
        var result = await RunOnThread(shutdown: true).WaitAsync(Timeout);
        await Assert.That(result.Result).IsEqualTo(MessageBoxResult.Cancel);
        await Assert.That(result.WorkerThread).IsNotEqualTo(result.CallerThread);
        await Assert.That(result.DestroyThread).IsEqualTo(result.WorkerThread);
        await Assert.That(result.TimerTicks).IsGreaterThan(0);
    }

    /// <summary>Requires an isolated Linux desktop so no user message boxes are touched.</summary>
    private static void RequireDesktop()
    {
        if (OperatingSystem.IsLinux() && Environment.GetEnvironmentVariable("RPF_TEST_GTK_MESSAGES") == "1")
        {
            return;
        }

        Skip.Test("Run in an isolated Linux desktop with RPF_TEST_GTK_MESSAGES=1.");
    }

    /// <summary>Runs one modal call on a dedicated caller dispatcher.</summary>
    /// <param name="shutdown">Whether to shut down the caller instead of selecting a button.</param>
    /// <returns>The modal observations.</returns>
    private static Task<Observation> RunOnThread(bool shutdown)
    {
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var caller = Dispatcher.CurrentDispatcher;
            try
            {
                completion.SetResult(Probe(shutdown, caller));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                if (!caller.HasShutdownStarted)
                {
                    caller.InvokeShutdown();
                }
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Drives native input from a managed caller timer through the shared worker.</summary>
    /// <param name="shutdown">Whether caller shutdown should dismiss the dialog.</param>
    /// <param name="caller">The calling dispatcher.</param>
    /// <returns>The response and native lifecycle observations.</returns>
    private static Observation Probe(bool shutdown, Dispatcher caller)
    {
        var workerThread = InvokeGtk(static () => Environment.CurrentManagedThreadId);
        var callerThread = Environment.CurrentManagedThreadId;
        var destroyThread = 0;
        var ticks = 0;
        var defaultResponse = 0;
        var direction = 0;
        var handled = false;
        var inFlight = false;
        NativeMethods.DestroyHandler destroyed = (_, _) => destroyThread = Environment.CurrentManagedThreadId;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            if (handled || inFlight)
            {
                return;
            }

            inFlight = true;
            try
            {
                (handled, defaultResponse, direction) = InvokeGtk(() => ObserveDialog(shutdown, destroyed));
            }
            finally
            {
                inFlight = false;
            }

            if (!handled || !shutdown)
            {
                return;
            }

            caller.InvokeShutdown();
        };
        using var watchdog = new CancellationTokenSource(Timeout);
        using var registration = watchdog.Token.Register(static state => ((Dispatcher)state!).BeginInvokeShutdown(DispatcherPriority.Send), caller);
        timer.Start();
        try
        {
            var result = MessageBox.Show("Message text", Title, MessageBoxButton.CancelTryContinue, MessageBoxImage.Information, MessageBoxResult.Continue, MessageBoxOptions.RtlReading);
            if (watchdog.IsCancellationRequested)
            {
                throw new TimeoutException("The message box did not respond to the caller timer.");
            }

            return new(result, callerThread, workerThread, destroyThread, ticks, defaultResponse, direction);
        }
        finally
        {
            timer.Stop();
            GC.KeepAlive(destroyed);
        }
    }

    /// <summary>Finds and optionally answers the native dialog on its GTK thread.</summary>
    /// <param name="shutdown">Whether caller shutdown closes the dialog.</param>
    /// <param name="destroyed">The rooted destruction callback.</param>
    /// <returns>Whether the dialog was found, its default response, and text direction.</returns>
    private static (bool Found, int DefaultResponse, int Direction) ObserveDialog(bool shutdown, NativeMethods.DestroyHandler destroyed)
    {
        var dialog = FindDialog();
        if (dialog == 0)
        {
            return (false, 0, 0);
        }

        var defaultResponse = NativeMethods.GetResponseForWidget(dialog, NativeMethods.GetDefaultWidget(dialog));
        var direction = NativeMethods.GetDirection(dialog);
        _ = NativeMethods.Connect(dialog, "destroy", Marshal.GetFunctionPointerForDelegate(destroyed), 0, 0, 0);
        if (!shutdown)
        {
            NativeMethods.Respond(dialog, (int)MessageBoxResult.TryAgain);
        }

        return (true, defaultResponse, direction);
    }

    /// <summary>Calls the internal shared worker without changing its public API.</summary>
    /// <typeparam name="T">The operation result.</typeparam>
    /// <param name="callback">The native operation.</param>
    /// <returns>The worker result.</returns>
    private static T InvokeGtk<T>(Func<T> callback)
    {
        var type = typeof(MessageBox).Assembly.GetType("Microsoft.Win32.GtkSharedDispatcher", throwOnError: true)!;
        MethodInfo? method = null;
        foreach (var candidate in type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (candidate.Name != "Invoke" || candidate.GetParameters() is not [{ ParameterType: var parameter }] || parameter.GetGenericTypeDefinition() != typeof(Func<>))
            {
                continue;
            }

            if (method is not null)
            {
                throw new InvalidOperationException("Sequence contains more than one matching element");
            }

            method = candidate;
        }

        var selected = method ?? throw new InvalidOperationException("Sequence contains no matching element");
        return (T)selected.MakeGenericMethod(typeof(T)).Invoke(null, [callback])!;
    }

    /// <summary>Finds the message box on the GTK worker and releases its temporary window list.</summary>
    /// <returns>The message dialog, or zero before it appears.</returns>
    private static nint FindDialog()
    {
        var list = NativeMethods.ListWindows();
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, nint.Size))
            {
                var window = Marshal.ReadIntPtr(node);
                if (Marshal.PtrToStringUTF8(NativeMethods.GetTitle(window)) == Title)
                {
                    return window;
                }
            }

            return 0;
        }
        finally
        {
            NativeMethods.FreeList(list);
        }
    }

    /// <summary>Native GTK and GLib calls for observing the dialog.</summary>
    private static partial class NativeMethods
    {
        /// <summary>The native widget destruction callback.</summary>
        /// <param name="widget">The destroyed widget.</param>
        /// <param name="data">The unused callback data.</param>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate void DestroyHandler(nint widget, nint data);

        /// <summary>Lists GTK toplevel windows.</summary>
        /// <returns>A list owned by the caller.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        internal static partial nint ListWindows();

        /// <summary>Reads a GTK window title.</summary>
        /// <param name="window">The native window.</param>
        /// <returns>The borrowed title string.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_title")]
        internal static partial nint GetTitle(nint window);

        /// <summary>Releases a temporary GLib list.</summary>
        /// <param name="list">The owned list.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        internal static partial void FreeList(nint list);

        /// <summary>Chooses a GTK response.</summary>
        /// <param name="dialog">The message dialog.</param>
        /// <param name="response">The selected button.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        internal static partial void Respond(nint dialog, int response);

        /// <summary>Reads the default button.</summary>
        /// <param name="window">The message dialog.</param>
        /// <returns>The default widget.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_get_default_widget")]
        internal static partial nint GetDefaultWidget(nint window);

        /// <summary>Reads a button's response.</summary>
        /// <param name="dialog">The message dialog.</param>
        /// <param name="widget">The button.</param>
        /// <returns>The response identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_get_response_for_widget")]
        internal static partial int GetResponseForWidget(nint dialog, nint widget);

        /// <summary>Reads the message text direction.</summary>
        /// <param name="widget">The message dialog.</param>
        /// <returns>The GTK direction.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_direction")]
        internal static partial int GetDirection(nint widget);

        /// <summary>Observes native widget destruction.</summary>
        /// <param name="instance">The message dialog.</param>
        /// <param name="signal">The signal name.</param>
        /// <param name="callback">The native callback.</param>
        /// <param name="data">The callback data.</param>
        /// <param name="destroyData">The callback data destructor.</param>
        /// <param name="flags">The connection flags.</param>
        /// <returns>The signal connection identifier.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_signal_connect_data", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial nuint Connect(nint instance, string signal, nint callback, nint data, nint destroyData, int flags);
    }

    /// <summary>The observed result and dispatcher ownership.</summary>
    /// <param name="Result">The selected result.</param>
    /// <param name="CallerThread">The caller dispatcher thread.</param>
    /// <param name="WorkerThread">The GTK worker thread.</param>
    /// <param name="DestroyThread">The thread that destroyed the dialog.</param>
    /// <param name="TimerTicks">The number of caller timer ticks.</param>
    /// <param name="DefaultResponse">The default button response.</param>
    /// <param name="Direction">The GTK text direction.</param>
    private sealed record Observation(MessageBoxResult Result, int CallerThread, int WorkerThread, int DestroyThread, int TimerTicks, int DefaultResponse, int Direction);
}
