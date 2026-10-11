// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Checks native message dispatch during window destruction.</summary>
[NotInParallel]
public sealed partial class WindowsWindowDestructionTests
{
    /// <summary>The title queried during destruction.</summary>
    private const string Title = "RPF destruction callback";

    /// <summary>The width of the test window in pixels.</summary>
    private const int WindowWidth = 80;

    /// <summary>The height of the test window in pixels.</summary>
    private const int WindowHeight = 60;

    /// <summary>The native window destruction message.</summary>
    private const uint WmDestroy = 0x0002;

    /// <summary>The native message that retrieves the title length.</summary>
    private const uint WmGetTextLength = 0x000E;

    /// <summary>The window whose disposal is reentered by the callback.</summary>
    private static WindowsWindow? _window;

    /// <summary>The title length returned during destruction.</summary>
    private static nint _observedLength;

    /// <summary>The native handle observed during destruction.</summary>
    private static nint _destroyHandle;

    /// <summary>Default dispatch uses the callback HWND while disposal is already in progress.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposeDispatchesReentrantMessagesToTheNativeWindow()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires the Windows native window backend.");

            return;
        }

        var (installed, handle, destroyHandle, length, isWindow, retired) = ObserveDestruction();
        await Assert.That(installed).IsTrue();
        await Assert.That(handle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(destroyHandle).IsEqualTo(handle);
        await Assert.That(length).IsEqualTo((nint)Title.Length);
        await Assert.That(isWindow).IsFalse();
        await Assert.That(retired).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Observes reentrant dispatch while the native window is destroyed.</summary>
    /// <returns>The subclass installation and destruction observations.</returns>
    private static unsafe (bool Installed, nint Handle, nint DestroyHandle, nint Length, bool IsWindow, nint Retired) ObserveDestruction()
    {
        using var window = WindowsWindow.Create(Title, WindowWidth, WindowHeight);
        var handle = window.Handle;
        _window = window;
        _observedLength = -1;
        _destroyHandle = 0;

        try
        {
            var callback = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint>)&SubclassProcedure;
            var installed = NativeMethods.SetWindowSubclass(handle, callback, 1, 0) != 0;
            window.Dispose();

            return (installed, handle, _destroyHandle, _observedLength, NativeMethods.IsWindow(handle) != 0, window.Handle);
        }
        finally
        {
            _window = null;
        }
    }

    /// <summary>Reenters disposal and queries the native title during destruction.</summary>
    /// <param name="window">The window receiving the message.</param>
    /// <param name="message">The native message identifier.</param>
    /// <param name="wordParameter">The message's first parameter.</param>
    /// <param name="longParameter">The message's second parameter.</param>
    /// <param name="subclassId">The identifier of the installed subclass.</param>
    /// <param name="referenceData">The application data supplied at installation.</param>
    /// <returns>The result of the next subclass procedure.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint SubclassProcedure(nint window, uint message, nuint wordParameter, nint longParameter, nuint subclassId, nuint referenceData)
    {
        if (message == WmDestroy)
        {
            _destroyHandle = window;
            _window?.Dispose();
            _observedLength = NativeMethods.SendMessage(window, WmGetTextLength, 0, 0);
        }

        return NativeMethods.DefSubclassProc(window, message, wordParameter, longParameter);
    }

    /// <summary>Native functions used to observe window destruction.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Installs a native window subclass.</summary>
        /// <param name="window">The window to subclass.</param>
        /// <param name="callback">The unmanaged subclass procedure address.</param>
        /// <param name="subclassId">The identifier for the subclass.</param>
        /// <param name="referenceData">Application data passed to the procedure.</param>
        /// <returns>Nonzero if the subclass was installed; otherwise zero.</returns>
        [LibraryImport("comctl32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SetWindowSubclass(nint window, nint callback, nuint subclassId, nuint referenceData);

        /// <summary>Passes a message to the next subclass procedure.</summary>
        /// <param name="window">The window receiving the message.</param>
        /// <param name="message">The native message identifier.</param>
        /// <param name="wordParameter">The message's first parameter.</param>
        /// <param name="longParameter">The message's second parameter.</param>
        /// <returns>The result of the next procedure.</returns>
        [LibraryImport("comctl32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint DefSubclassProc(nint window, uint message, nuint wordParameter, nint longParameter);

        /// <summary>Sends a message synchronously to a window.</summary>
        /// <param name="window">The destination window.</param>
        /// <param name="message">The native message identifier.</param>
        /// <param name="wordParameter">The message's first parameter.</param>
        /// <param name="longParameter">The message's second parameter.</param>
        /// <returns>The result returned by the window procedure.</returns>
        [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint SendMessage(nint window, uint message, nuint wordParameter, nint longParameter);

        /// <summary>Determines whether a handle identifies an existing window.</summary>
        /// <param name="window">The handle to check.</param>
        /// <returns>Nonzero if the handle identifies a window; otherwise zero.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int IsWindow(nint window);
    }
}
