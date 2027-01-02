// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Checks that native windows on different threads do not share routing state.</summary>
[NotInParallel]
public sealed partial class WindowsWindowThreadTests
{
    /// <summary>The title of the test windows.</summary>
    private const string Title = "RPF window threads";

    /// <summary>The width of a test window in pixels.</summary>
    private const int WindowWidth = 80;

    /// <summary>The height of a test window in pixels.</summary>
    private const int WindowHeight = 60;

    /// <summary>The number of threads that create windows together.</summary>
    private const int ThreadCount = 4;

    /// <summary>The number of windows each thread creates.</summary>
    private const int WindowsPerThread = 250;

    /// <summary>The private window message that the failing hook rejects.</summary>
    private const uint FailingMessage = 0x8001;

    /// <summary>Only the thread that owns a window sees the failure of its handler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PumpRethrowsOnlyFailuresOfItsOwnThread()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the Windows native window backend.");

            return;
        }

        Exception? otherFailure = null;
        Exception? ownFailure = null;
        RunThread(() =>
        {
            using var window = WindowsWindow.Create(Title, WindowWidth, WindowHeight, show: false);
            window.SetMessageHook(new FailingHook());
            _ = NativeMethods.SendMessage(window.Handle, FailingMessage, 0, 0);
            RunThread(() => otherFailure = Capture(WindowsWindow.PumpMessages));
            ownFailure = Capture(WindowsWindow.PumpMessages);
        });

        await Assert.That(otherFailure).IsNull();
        await Assert.That(ownFailure).IsTypeOf<NotSupportedException>();
    }

    /// <summary>Threads can create, pump and destroy their windows at the same time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThreadsCreateAndDestroyWindowsTogether()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the Windows native window backend.");

            return;
        }

        ConcurrentQueue<Exception> failures = new();
        using Barrier start = new(ThreadCount);
        var threads = new Thread[ThreadCount];
        for (var index = 0; index < threads.Length; index++)
        {
            threads[index] = new(() =>
            {
                start.SignalAndWait();
                if (Capture(CreateAndDestroyWindows) is { } failure)
                {
                    failures.Enqueue(failure);
                }
            });
            threads[index].Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        await Assert.That(failures).IsEmpty();
    }

    /// <summary>Creates, pumps and destroys windows on the calling thread.</summary>
    private static void CreateAndDestroyWindows()
    {
        for (var index = 0; index < WindowsPerThread; index++)
        {
            using var window = WindowsWindow.Create(Title, WindowWidth, WindowHeight, show: false);
            WindowsWindow.PumpMessages();
        }
    }

    /// <summary>Runs an action on a new thread and waits for it.</summary>
    /// <param name="action">The action.</param>
    private static void RunThread(Action action)
    {
        Thread thread = new(() => action());
        thread.Start();
        thread.Join();
    }

    /// <summary>Runs an action and returns its exception, so it cannot end the process from a test thread.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null when the action succeeded.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Native functions used by the thread tests.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sends a message synchronously to a window.</summary>
        /// <param name="window">The destination window.</param>
        /// <param name="message">The native message identifier.</param>
        /// <param name="wordParameter">The message's first parameter.</param>
        /// <param name="longParameter">The message's second parameter.</param>
        /// <returns>The result returned by the window procedure.</returns>
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SendMessage(nint window, uint message, nuint wordParameter, nint longParameter);
    }

    /// <summary>A hook that fails on one private message.</summary>
    private sealed class FailingHook : INativeWindowMessageHook
    {
        /// <inheritdoc />
        public bool TryHandle(nint window, uint message, nuint wordParameter, nint longParameter, out nint result)
        {
            result = 0;
            return message == FailingMessage ? throw new NotSupportedException(Title) : false;
        }
    }
}
