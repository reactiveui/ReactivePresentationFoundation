// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Tests the managed window lifecycle against real Win32 windows.</summary>
[NotInParallel]
public partial class WindowsEnsureHandleTests
{
    /// <summary>Ensuring a handle prepares a hidden HWND and showing retains it.</summary>
    /// <returns>A task that completes after the assertions.</returns>
    [Test]
    public async Task EnsureHandleCreatesHiddenWindowAndShowReusesIt()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Win32 backend runs only on Windows.");
        }

        var result = await Task.Run(ObserveWindowLifecycle);
        await Assert.That(result.Handle).IsNotEqualTo(0L);
        await Assert.That(result.InitializedHandle).IsEqualTo(result.Handle);
        await Assert.That(result.VisibleBeforeShow).IsFalse();
        await Assert.That(result.VisibleAfterShow).IsTrue();
        await Assert.That(result.HandleAfterShow).IsEqualTo(result.Handle);
        await Assert.That(result.ExistsAfterClose).IsFalse();
        await Assert.That(result.InitializedCount).IsEqualTo(1);
    }

    /// <summary>Runs the lifecycle on a single thread and captures native observations.</summary>
    /// <returns>The observations.</returns>
    private static WindowObservation ObserveWindowLifecycle()
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            var window = new Window();
            var helper = new WindowInteropHelper(window);
            var initializedHandle = 0L;
            var initializedCount = 0;
            window.SourceInitialized += (_, _) =>
            {
                initializedCount++;
                initializedHandle = helper.EnsureHandle().ToInt64();
            };
            var handle = helper.EnsureHandle();
            var visibleBeforeShow = NativeMethods.IsWindowVisible(handle) != 0;
            window.Show();
            var handleAfterShow = helper.Handle.ToInt64();
            var visibleAfterShow = NativeMethods.IsWindowVisible(handle) != 0;
            window.Close();
            return new(handle.ToInt64(), initializedHandle, visibleBeforeShow, visibleAfterShow, handleAfterShow, NativeMethods.IsWindow(handle) != 0, initializedCount);
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Contains Win32 window inspection functions.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Tests whether a window exists.</summary>
        /// <param name="handle">The native handle.</param>
        /// <returns>A nonzero value when it exists.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsWindow(IntPtr handle);

        /// <summary>Tests whether a window is visible.</summary>
        /// <param name="handle">The native handle.</param>
        /// <returns>A nonzero value when visible.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsWindowVisible(IntPtr handle);
    }

    /// <summary>Contains the observed native window states.</summary>
    /// <param name="Handle">The initially prepared handle.</param>
    /// <param name="InitializedHandle">The handle read during source initialization.</param>
    /// <param name="VisibleBeforeShow">Whether the native window was initially visible.</param>
    /// <param name="VisibleAfterShow">Whether the native window was visible after showing.</param>
    /// <param name="HandleAfterShow">The handle after showing.</param>
    /// <param name="ExistsAfterClose">Whether the native window survived close.</param>
    /// <param name="InitializedCount">The count of initialization notifications.</param>
    private sealed record WindowObservation(long Handle, long InitializedHandle, bool VisibleBeforeShow, bool VisibleAfterShow, long HandleAfterShow, bool ExistsAfterClose, int InitializedCount);
}
