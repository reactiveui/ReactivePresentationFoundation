// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises the hidden and prepared Win32 window lifecycle.</summary>
public partial class WindowsHiddenWindowTests
{
    /// <summary>A prepared window retains its native handle when shown and is destroyed on close.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task HiddenWindowCanBeShownAndClosed()
    {
        SkipOffWindows();

        var result = await RunOnDedicatedThread(ObserveLifecycle);

        await Assert.That(result.Identity).IsNotEqualTo(0UL);
        await Assert.That(result.Handle).IsNotEqualTo(0L);
        await Assert.That(result.ExistsBeforeShow).IsTrue();
        await Assert.That(result.VisibleBeforeShow).IsFalse();
        await Assert.That(result.FirstShowStatus).IsEqualTo(0);
        await Assert.That(result.HandleAfterShow).IsEqualTo(result.Handle);
        await Assert.That(result.VisibleAfterShow).IsTrue();
        await Assert.That(result.SecondShowStatus).IsEqualTo(0);
        await Assert.That(result.HandleAfterSecondShow).IsEqualTo(result.Handle);
        await Assert.That(result.VisibleAfterSecondShow).IsTrue();
        await Assert.That(result.CloseStatus).IsEqualTo(0);
        await Assert.That(result.ExistsAfterClose).IsFalse();
        await Assert.That(result.HandleAfterClose).IsEqualTo(0L);
        await Assert.That(result.ShowAfterCloseStatus).IsEqualTo(-1);
    }

    /// <summary>Unknown window identities cannot be shown.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ShowPreparedRejectsUnknownIdentities()
    {
        SkipOffWindows();

        var result = await RunOnDedicatedThread(static () =>
        {
            using var backend = new WindowsNativeWindowBackend();
            return (Zero: backend.ShowPrepared(0), Unknown: backend.ShowPrepared(ulong.MaxValue));
        });

        await Assert.That(result.Zero).IsEqualTo(-1);
        await Assert.That(result.Unknown).IsEqualTo(-1);
    }

    /// <summary>Records the native window state at each lifecycle stage.</summary>
    /// <returns>The recorded lifecycle observations.</returns>
    private static LifecycleObservation ObserveLifecycle()
    {
        const uint Width = 320;
        const uint Height = 200;
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Hidden window lifecycle"u8, Width, Height);
        var handle = backend.GetWindowHandle(identity);
        var existsBeforeShow = NativeMethods.IsWindow(handle) != 0;
        var visibleBeforeShow = NativeMethods.IsWindowVisible(handle) != 0;
        var firstShowStatus = backend.ShowPrepared(identity);
        var handleAfterShow = backend.GetWindowHandle(identity);
        var visibleAfterShow = NativeMethods.IsWindowVisible(handle) != 0;
        var secondShowStatus = backend.ShowPrepared(identity);
        var handleAfterSecondShow = backend.GetWindowHandle(identity);
        var visibleAfterSecondShow = NativeMethods.IsWindowVisible(handle) != 0;
        var closeStatus = backend.Close(identity);
        var existsAfterClose = NativeMethods.IsWindow(handle) != 0;
        var handleAfterClose = backend.GetWindowHandle(identity);
        var showAfterCloseStatus = backend.ShowPrepared(identity);

        return new(
            identity,
            handle.ToInt64(),
            existsBeforeShow,
            visibleBeforeShow,
            firstShowStatus,
            handleAfterShow.ToInt64(),
            visibleAfterShow,
            secondShowStatus,
            handleAfterSecondShow.ToInt64(),
            visibleAfterSecondShow,
            closeStatus,
            existsAfterClose,
            handleAfterClose.ToInt64(),
            showAfterCloseStatus);
    }

    /// <summary>Runs native window operations on their own thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>A task containing the result.</returns>
    private static Task<T> RunOnDedicatedThread<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.Start();
        return completion.Task;
    }

    /// <summary>Skips the native tests on other operating systems.</summary>
    private static void SkipOffWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        Skip.Test("The Win32 backend runs only on Windows.");
    }

    /// <summary>Calls the native window inspection functions.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Determines whether the handle names an existing window.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>Nonzero if the window exists.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsWindow(IntPtr handle);

        /// <summary>Determines whether the window is visible.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>Nonzero if the window is visible.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsWindowVisible(IntPtr handle);
    }

    /// <summary>Contains the observed native lifecycle states.</summary>
    /// <param name="Identity">The backend identity.</param>
    /// <param name="Handle">The initial native handle.</param>
    /// <param name="ExistsBeforeShow">Whether the window initially exists.</param>
    /// <param name="VisibleBeforeShow">Whether the window is initially visible.</param>
    /// <param name="FirstShowStatus">The first show result.</param>
    /// <param name="HandleAfterShow">The handle after showing.</param>
    /// <param name="VisibleAfterShow">Whether the window is visible after showing.</param>
    /// <param name="SecondShowStatus">The second show result.</param>
    /// <param name="HandleAfterSecondShow">The handle after showing again.</param>
    /// <param name="VisibleAfterSecondShow">Whether the window remains visible.</param>
    /// <param name="CloseStatus">The close result.</param>
    /// <param name="ExistsAfterClose">Whether the window exists after closing.</param>
    /// <param name="HandleAfterClose">The handle after closing.</param>
    /// <param name="ShowAfterCloseStatus">The result of showing after closing.</param>
    private sealed record LifecycleObservation(
        ulong Identity,
        long Handle,
        bool ExistsBeforeShow,
        bool VisibleBeforeShow,
        int FirstShowStatus,
        long HandleAfterShow,
        bool VisibleAfterShow,
        int SecondShowStatus,
        long HandleAfterSecondShow,
        bool VisibleAfterSecondShow,
        int CloseStatus,
        bool ExistsAfterClose,
        long HandleAfterClose,
        int ShowAfterCloseStatus);
}
