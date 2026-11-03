// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Verifies native ownership through opaque Windows backend identities.</summary>
[NotInParallel]
public sealed partial class WindowsWindowOwnerBackendTests
{
    /// <summary>The skip reason for Windows-specific tests.</summary>
    private const string WindowsBackendRequired = "Requires the Windows native window backend.";

    /// <summary>The test window width.</summary>
    private const int WindowWidth = 80;

    /// <summary>The test window height.</summary>
    private const int WindowHeight = 60;

    /// <summary>The Win32 GW_OWNER command.</summary>
    private const uint GetOwner = 4;

    /// <summary>A nonzero error to leave before a successful native call.</summary>
    private const int AccessDenied = 5;

    /// <summary>Owners can be assigned, replaced and cleared, including when the previous owner is zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnersCanBeAssignedReplacedAndCleared()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (firstStatus, first, secondStatus, second, clearStatus, cleared, firstOwner, secondOwner) = ObserveOwners();
        await Assert.That(firstStatus).IsEqualTo(0);
        await Assert.That(first).IsEqualTo(firstOwner);
        await Assert.That(secondStatus).IsEqualTo(0);
        await Assert.That(second).IsEqualTo(secondOwner);
        await Assert.That(clearStatus).IsEqualTo(0);
        await Assert.That(cleared).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Unknown and destroyed identities cannot be used to set ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableIdentityIsRejected()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (unknown, destroyed, retired) = ObserveUnavailableIdentity();
        await Assert.That(unknown).IsEqualTo(-1);
        await Assert.That(destroyed).IsEqualTo(-1);
        await Assert.That(retired).IsEqualTo(-1);
    }

    /// <summary>A hidden owned window has its native owner immediately after creation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenWindowReceivesOwnerAtCreation()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (expected, actual) = ObserveOwnedCreation();
        await Assert.That(expected).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(actual).IsEqualTo(expected);
    }

    /// <summary>Runs all operations on the thread that created the windows.</summary>
    /// <returns>The status and HWND observations.</returns>
    private static (int FirstStatus, nint First, int SecondStatus, nint Second, int ClearStatus, nint Cleared, nint FirstOwner, nint SecondOwner) ObserveOwners()
    {
        using var backend = new WindowsNativeWindowBackend();
        var window = backend.CreateHidden("owned"u8, WindowWidth, WindowHeight);
        var firstOwner = backend.CreateHidden("first owner"u8, WindowWidth, WindowHeight);
        var secondOwner = backend.CreateHidden("second owner"u8, WindowWidth, WindowHeight);
        var handle = backend.GetWindowHandle(window);
        var firstHandle = backend.GetWindowHandle(firstOwner);
        var secondHandle = backend.GetWindowHandle(secondOwner);
        Marshal.SetLastPInvokeError(AccessDenied);
        var firstStatus = backend.SetOwner(window, firstHandle);
        var first = NativeMethods.GetWindow(handle, GetOwner);
        var secondStatus = backend.SetOwner(window, secondHandle);
        var second = NativeMethods.GetWindow(handle, GetOwner);
        var clearStatus = backend.SetOwner(window, 0);
        var cleared = NativeMethods.GetWindow(handle, GetOwner);
        return (firstStatus, first, secondStatus, second, clearStatus, cleared, firstHandle, secondHandle);
    }

    /// <summary>Creates windows on the calling thread and observes the owner.</summary>
    /// <returns>The expected and actual owner handles.</returns>
    private static (nint Expected, nint Actual) ObserveOwnedCreation()
    {
        using var backend = new WindowsNativeWindowBackend();
        var owner = backend.CreateHidden("owner"u8, WindowWidth, WindowHeight);
        var ownerHandle = backend.GetWindowHandle(owner);
        var window = backend.CreateHiddenOwned("owned"u8, WindowWidth, WindowHeight, ownerHandle);
        var actual = NativeMethods.GetWindow(backend.GetWindowHandle(window), GetOwner);
        _ = backend.Close(window);
        return (ownerHandle, actual);
    }

    /// <summary>Tests missing, externally destroyed and closed backend identities.</summary>
    /// <returns>The three status codes.</returns>
    private static (int Unknown, int Destroyed, int Retired) ObserveUnavailableIdentity()
    {
        using var backend = new WindowsNativeWindowBackend();
        var unknown = backend.SetOwner(ulong.MaxValue, 0);
        var window = backend.CreateHidden("destroyed"u8, WindowWidth, WindowHeight);
        _ = NativeMethods.DestroyWindow(backend.GetWindowHandle(window));
        var destroyed = backend.SetOwner(window, 0);
        _ = backend.Close(window);
        return (unknown, destroyed, backend.SetOwner(window, 0));
    }

    /// <summary>Win32 test observations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Gets a related HWND.</summary>
        /// <param name="window">The window to inspect.</param>
        /// <param name="command">The relationship to inspect.</param>
        /// <returns>The related HWND, or zero.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint GetWindow(nint window, uint command);

        /// <summary>Destroys a window.</summary>
        /// <param name="window">The HWND to destroy.</param>
        /// <returns>Whether destruction succeeded.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DestroyWindow(nint window);
    }
}
