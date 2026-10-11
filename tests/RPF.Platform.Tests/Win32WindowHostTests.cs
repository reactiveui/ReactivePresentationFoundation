// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Checks the optional borrowed HWND contract and opaque backend identity translation.</summary>
[NotInParallel]
public sealed partial class Win32WindowHostTests
{
    /// <summary>The skip reason for tests that require the Windows backend.</summary>
    private const string WindowsBackendRequired = "Requires the Windows native window backend.";

    /// <summary>The test window width.</summary>
    private const int WindowWidth = 80;

    /// <summary>The test window height.</summary>
    private const int WindowHeight = 60;

    /// <summary>A host without a Windows-capable backend exposes no HWND before or after disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedBackendHasNoWindowHandle()
    {
        var host = new PlatformWpfWindow(new Window(), InertWindowBackend.Instance);
        var capability = (IWin32WindowHost)host;
        var before = capability.WindowHandle;
        host.Dispose();
        var after = capability.WindowHandle;

        await Assert.That(before).IsEqualTo(IntPtr.Zero);
        await Assert.That(after).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>The Windows backend resolves identities to actual HWNDs and forgets them when closed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsBackendTranslatesOpaqueIdentityForItsLifetime()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (identity, handle, valid, missing, closed) = ReadBackendLifetime();
        await Assert.That(handle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(handle).IsNotEqualTo(checked((nint)identity));
        await Assert.That(valid).IsTrue();
        await Assert.That(missing).IsEqualTo(IntPtr.Zero);
        await Assert.That(closed).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>The Windows host exposes its HWND only between successful show and disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsHostExposesHandleOnlyWhileOpen()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (before, shown, valid, closed) = ReadHostLifetime();
        await Assert.That(before).IsEqualTo(IntPtr.Zero);
        await Assert.That(shown).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(valid).IsTrue();
        await Assert.That(closed).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Preparing a Windows host leaves the same HWND hidden until Show and destroys it on disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreparedWindowsHostIsHiddenUntilShownAndReusesHandle()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (prepared, open, hidden, afterPump, shown, visible, closed) = ReadPreparedHostLifetime();
        await Assert.That(prepared).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(open).IsTrue();
        await Assert.That(hidden).IsTrue();
        await Assert.That(afterPump).IsEqualTo(prepared);
        await Assert.That(shown).IsEqualTo(prepared);
        await Assert.That(visible).IsTrue();
        await Assert.That(closed).IsFalse();
    }

    /// <summary>Unsupported backends decline hidden host creation without allocating a host.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedBackendDeclinesHiddenHost()
    {
        var factory = new PlatformWpfBootstrap.RustPresentationHostFactory(InertWindowBackend.Instance);
        var host = factory.CreateHidden(new());
        await Assert.That(host).IsNull();
    }

    /// <summary>Native destruction outside backend.Close retires the borrowed HWND immediately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeDestructionRetiresBorrowedHandle()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsBackendRequired);
            return;
        }

        var (destroyed, handle, open, closed) = ReadNativeDestruction();
        await Assert.That(destroyed).IsTrue();
        await Assert.That(handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(open).IsEqualTo(0U);
        await Assert.That(closed).IsEqualTo(0);
    }

    /// <summary>Destroys the HWND directly and observes WM_NCDESTROY bookkeeping before backend retirement.</summary>
    /// <returns>The native destruction and subsequent backend lifecycle observations.</returns>
    private static (bool Destroyed, IntPtr Handle, uint Open, int Closed) ReadNativeDestruction()
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.Create("RPF HWND native destruction"u8, WindowWidth, WindowHeight);
        var destroyed = NativeMethods.DestroyWindow(backend.GetWindowHandle(identity));
        var handle = backend.GetWindowHandle(identity);
        _ = backend.Poll(identity, out var state);
        return (destroyed, handle, state.Open, backend.Close(identity));
    }

    /// <summary>Observes native identity translation synchronously on the creating thread.</summary>
    /// <returns>The backend identity and handle lifecycle observations.</returns>
    private static (ulong Identity, IntPtr Handle, bool Valid, IntPtr Missing, IntPtr Closed) ReadBackendLifetime()
    {
        using var backend = new WindowsNativeWindowBackend();
        var missing = backend.GetWindowHandle(ulong.MaxValue);
        var identity = backend.Create("RPF HWND translation"u8, WindowWidth, WindowHeight);
        var handle = backend.GetWindowHandle(identity);
        var valid = NativeMethods.IsWindow(handle);
        _ = backend.Close(identity);
        return (identity, handle, valid, missing, backend.GetWindowHandle(identity));
    }

    /// <summary>Observes the complete host lifecycle before asynchronous assertions can change threads.</summary>
    /// <returns>The host handle lifecycle observations.</returns>
    private static (IntPtr Before, IntPtr Shown, bool Valid, IntPtr Closed) ReadHostLifetime()
    {
        using var backend = new WindowsNativeWindowBackend();
        using var host = new PlatformWpfWindow(new Window { Width = WindowWidth, Height = WindowHeight }, backend);
        var capability = (IWin32WindowHost)host;
        var before = capability.WindowHandle;
        host.Show();
        var shown = capability.WindowHandle;
        var valid = NativeMethods.IsWindow(shown);
        host.Dispose();
        return (before, shown, valid, capability.WindowHandle);
    }

    /// <summary>Observes preparation, pumping, show, and disposal on the creating thread.</summary>
    /// <returns>The native handle and visibility observations.</returns>
    private static (IntPtr Prepared, bool Open, bool Hidden, IntPtr AfterPump, IntPtr Shown, bool Visible, bool Closed) ReadPreparedHostLifetime()
    {
        using var backend = new WindowsNativeWindowBackend();
        var factory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
        using var host = factory.CreateHidden(new Window { Width = WindowWidth, Height = WindowHeight })!;
        var capability = (IWin32WindowHost)host;
        var prepared = capability.WindowHandle;
        var open = host.IsOpen;
        var hidden = !NativeMethods.IsWindowVisible(prepared);
        host.Pump();
        var afterPump = capability.WindowHandle;
        host.Show();
        var shown = capability.WindowHandle;
        var visible = NativeMethods.IsWindowVisible(shown);
        host.Dispose();
        return (prepared, open, hidden, afterPump, shown, visible, NativeMethods.IsWindow(prepared));
    }

    /// <summary>Native window operations used by the tests.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Determines whether a handle identifies an existing window.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>Whether the handle identifies a window.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindow(IntPtr handle);

        /// <summary>Determines whether a window has its visible style.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>Whether the window is visible.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool IsWindowVisible(IntPtr handle);

        /// <summary>Destroys a window.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>Whether the window was destroyed.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DestroyWindow(IntPtr handle);
    }
}
