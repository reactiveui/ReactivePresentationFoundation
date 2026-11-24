// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace RPF.OpenFolderManagedContract;

/// <summary>Compares native Windows message dispatch with the genuine WPF frame pump.</summary>
public sealed partial class DispatcherWindowsMessageTests
{
    /// <summary>The private message observed by the window callback.</summary>
    private const uint TestMessage = 0x8001;

    /// <summary>The message-only window parent.</summary>
    private const int MessageOnlyParent = -3;

    /// <summary>The window procedure slot.</summary>
    private const int WindowProcedureIndex = -4;

    /// <summary>The native quit exit code.</summary>
    private const int QuitExitCode = 37;

    /// <summary>The emergency frame timeout.</summary>
    private const int WatchdogSeconds = 5;

    /// <summary>The outer completion timeout.</summary>
    private const int CompletionSeconds = 12;

    /// <summary>Frames offer posted window messages to the thread filter before dispatch.</summary>
    /// <param name="filter">Whether the filter handles the posted message.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PushFrameDispatchesPostedWindowMessage(bool filter)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the Windows message queue.");
            return;
        }

        var observed = await OnSta(() =>
        {
            var frame = new DispatcherFrame();
            var called = false;
            var filtered = false;
            var previous = nint.Zero;
            var handler = CreateMessageFilter(frame, filter, () => filtered = true);
            NativeMethods.WindowProcedure callback = (window, message, wordParameter, longParameter) =>
            {
                if (message == TestMessage)
                {
                    called = true;
                    frame.Continue = false;
                    return 0;
                }

                return NativeMethods.CallWindowProc(previous, window, message, wordParameter, longParameter);
            };
            var handle = NativeMethods.CreateWindowEx(0, "STATIC", string.Empty, 0, 0, 0, 0, 0, new(MessageOnlyParent), 0, 0, 0);
            if (handle == 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }

            try
            {
                ComponentDispatcher.ThreadFilterMessage += handler;
                previous = NativeMethods.SetWindowLongPtr(handle, WindowProcedureIndex, Marshal.GetFunctionPointerForDelegate(callback));
                if (previous == 0 || !NativeMethods.PostMessage(handle, TestMessage, 0, 0))
                {
                    throw new Win32Exception(Marshal.GetLastPInvokeError());
                }

                var watchdog = PushWithWatchdog(frame);
                return (Called: called, Filtered: filtered, Watchdog: watchdog);
            }
            finally
            {
                ComponentDispatcher.ThreadFilterMessage -= handler;
                _ = NativeMethods.DestroyWindow(handle);
                GC.KeepAlive(callback);
            }
        });
        await Assert.That(observed.Called).IsEqualTo(!filter);
        await Assert.That(observed.Filtered).IsEqualTo(filter);
        await Assert.That(observed.Watchdog).IsFalse();
    }

    /// <summary>A quit message ends the current frame without shutting down its dispatcher.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuitMessageReturnsFromFrameWithoutShuttingDownDispatcher()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the Windows message queue.");
            return;
        }

        var observed = await OnSta(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            NativeMethods.PostQuitMessage(QuitExitCode);
            var watchdog = PushWithWatchdog(frame);
            var continued = frame.Continue;
            var shuttingDown = dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished;
            var next = new DispatcherFrame();
            var subsequentCallback = false;
            Action stop = () =>
            {
                subsequentCallback = true;
                next.Continue = false;
            };
            _ = dispatcher.BeginInvoke(stop);
            var subsequentWatchdog = PushWithWatchdog(next);
            return (Watchdog: watchdog, Continued: continued, ShuttingDown: shuttingDown, SubsequentCallback: subsequentCallback, SubsequentWatchdog: subsequentWatchdog);
        });
        await Assert.That(observed.Watchdog).IsFalse();
        await Assert.That(observed.Continued).IsTrue();
        await Assert.That(observed.ShuttingDown).IsFalse();
        await Assert.That(observed.SubsequentCallback).IsTrue();
        await Assert.That(observed.SubsequentWatchdog).IsFalse();
    }

    /// <summary>Creates a filter that may consume the test message and stop the frame.</summary>
    /// <param name="frame">The frame to stop.</param>
    /// <param name="filter">Whether to handle the message.</param>
    /// <param name="record">Records an observed message.</param>
    /// <returns>The thread message filter.</returns>
    private static ThreadMessageEventHandler CreateMessageFilter(DispatcherFrame frame, bool filter, Action record) =>
        (ref MSG message, ref bool handled) =>
        {
            if (message.message != TestMessage || !filter)
            {
                return;
            }

            record();
            handled = true;
            frame.Continue = false;
        };

    /// <summary>Runs a frame with a bounded emergency stop.</summary>
    /// <param name="frame">The frame to run.</param>
    /// <returns>Whether the watchdog stopped the frame.</returns>
    private static bool PushWithWatchdog(DispatcherFrame frame)
    {
        var timedOut = 0;
        using var watchdog = new Timer(
            _ =>
        {
            _ = Interlocked.Exchange(ref timedOut, 1);
            frame.Continue = false;
            },
            null,
            TimeSpan.FromSeconds(WatchdogSeconds),
            Timeout.InfiniteTimeSpan);
        Dispatcher.PushFrame(frame);
        return Volatile.Read(ref timedOut) != 0;
    }

    /// <summary>Runs an observation on a fresh background STA thread.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="observe">The observation callback.</param>
    /// <returns>The observation result.</returns>
    private static async Task<T> OnSta<T>(Func<T> observe)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(observe());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
    }

    /// <summary>Windows entry points used by the message queue oracle.</summary>
    private static partial class NativeMethods
    {
        /// <summary>The native window callback.</summary>
        /// <param name="window">The window handle.</param>
        /// <param name="message">The native message.</param>
        /// <param name="wordParameter">The unsigned message argument.</param>
        /// <param name="longParameter">The signed message argument.</param>
        /// <returns>The message result.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        internal delegate nint WindowProcedure(nint window, uint message, nuint wordParameter, nint longParameter);

        /// <summary>Creates a hidden native window.</summary>
        [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CreateWindowEx(
            uint extendedStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            nint parent,
            nint menu,
            nint instance,
            nint parameter);

        /// <summary>Installs the test window procedure.</summary>
        [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SetWindowLongPtr(nint window, int index, nint value);

        /// <summary>Forwards unhandled messages.</summary>
        /// <param name="previous">The previous window procedure.</param>
        /// <param name="window">The window handle.</param>
        /// <param name="message">The native message.</param>
        /// <param name="wordParameter">The unsigned message argument.</param>
        /// <param name="longParameter">The signed message argument.</param>
        /// <returns>The message result.</returns>
        [LibraryImport("user32.dll", EntryPoint = "CallWindowProcW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint CallWindowProc(nint previous, nint window, uint message, nuint wordParameter, nint longParameter);

        /// <summary>Posts the native test message.</summary>
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, uint message, nuint wordParameter, nint longParameter);

        /// <summary>Releases the native window.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DestroyWindow(nint window);

        /// <summary>Posts a native quit message on the calling thread.</summary>
        /// <param name="exitCode">The requested exit code.</param>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial void PostQuitMessage(int exitCode);
    }
}
