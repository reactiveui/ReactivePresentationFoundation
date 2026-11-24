// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using WindowNativeMethods = Microsoft.Win32.NativeMethods;

namespace Microsoft.Win32;

/// <summary>Owns a hidden top-level HWND without consuming other windows' messages.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe partial class WindowsParkingWindow
{
    /// <summary>The managed message handler.</summary>
    private readonly Func<uint, nuint, nint, (bool Handled, nint Result)> _callback;

    /// <summary>Notifies the application when the native owner is destroyed.</summary>
    private readonly Action<nint> _destroyed;

    /// <summary>The managed thread that owns the window.</summary>
    private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;

    /// <summary>The managed root retained by the native subclass.</summary>
    private GCHandle _root;

    /// <summary>The first deferred callback failure.</summary>
    private ExceptionDispatchInfo? _failure;

    /// <summary>The number of active native callbacks.</summary>
    private int _callbackDepth;

    /// <summary>Whether destruction was requested.</summary>
    private bool _disposeRequested;

    /// <summary>Whether native destruction is in progress.</summary>
    private bool _destroying;

    /// <summary>Whether WM_NCDESTROY has been received.</summary>
    private bool _nativeDestroyed;

    /// <summary>Initializes a new instance of the <see cref="WindowsParkingWindow"/> class.</summary>
    /// <param name="callback">The managed native-message handler.</param>
    /// <param name="destroyed">Receives the HWND after native destruction.</param>
    internal WindowsParkingWindow(Func<uint, nuint, nint, (bool Handled, nint Result)> callback, Action<nint> destroyed)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ArgumentNullException.ThrowIfNull(destroyed);
        _callback = callback;
        _destroyed = destroyed;
        Handle = WindowNativeMethods.CreateDialogOwner();
        if (Handle == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not create the parking window.");
        }

        try
        {
            _root = GCHandle.Alloc(this);
            if (NativeMethods.SetWindowSubclass(Handle, &WindowProcedure, 1, (nuint)GCHandle.ToIntPtr(_root)) == 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not install the parking window message handler.");
            }
        }
        catch
        {
            if (_root.IsAllocated)
            {
                _root.Free();
            }

            _ = WindowNativeMethods.DestroyDialogOwner(Handle);
            Handle = 0;
            throw;
        }
    }

    /// <summary>Gets the HWND, retained throughout managed message callbacks.</summary>
    internal nint Handle { get; private set; }

    /// <summary>Processes only queued messages for this HWND on its owning thread.</summary>
    internal void Pump()
    {
        VerifyAccess();
        const int BurstLimit = 64;
        const uint QuitMessage = 0x12;
        for (var count = 0; count < BurstLimit && !_disposeRequested && Handle != 0; count++)
        {
            // WM_QUIT is returned irrespective of the HWND filter. Leave it for the owning loop.
            var window = Handle;
            if (NativeMethods.PeekMessage(out var message, window, 0, 0, 0) == 0 || message.Message == QuitMessage ||
                _disposeRequested || Handle != window || NativeMethods.PeekMessage(out message, window, 0, 0, 1) == 0)
            {
                break;
            }

            _ = NativeMethods.DispatchMessage(in message);
            if (_failure is not null)
            {
                break;
            }
        }
    }

    /// <summary>Rethrows the first callback failure with its original stack.</summary>
    internal void ThrowPendingFailure()
    {
        var failure = _failure;
        _failure = null;
        failure?.Throw();
    }

    /// <summary>Destroys the HWND on its owning thread after active callbacks return.</summary>
    internal void Close()
    {
        VerifyAccess();
        _disposeRequested = true;
        if (_callbackDepth != 0)
        {
            return;
        }

        Destroy();
    }

    /// <summary>Ensures native operations occur on the owning thread.</summary>
    private void VerifyAccess()
    {
        if (_ownerThreadId == Environment.CurrentManagedThreadId)
        {
            return;
        }

        throw new InvalidOperationException("The parking window must be used on its owning thread.");
    }

    /// <summary>Destroys the native window unless destruction is already underway.</summary>
    private void Destroy()
    {
        if (Handle == 0 || _destroying)
        {
            return;
        }

        _destroying = true;
        try
        {
            if (WindowNativeMethods.DestroyDialogOwner(Handle) == 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not destroy the parking window.");
            }
        }
        finally
        {
            _destroying = false;
        }
    }

    /// <summary>Invokes the managed handler and completes deferred destruction.</summary>
    /// <param name="window">The native window.</param>
    /// <param name="message">The message identifier.</param>
    /// <param name="wordParameter">The first message argument.</param>
    /// <param name="longParameter">The second message argument.</param>
    /// <returns>The native message result.</returns>
    private nint ProcessMessage(nint window, uint message, nuint wordParameter, nint longParameter)
    {
        _callbackDepth++;
        try
        {
            var result = InvokeCallback(message, wordParameter, longParameter);
            if (result.Handled)
            {
                return result.Result;
            }

            // A failed session-ending handler must never approve shutdown.
            return _nativeDestroyed || (message == 0x11 && _failure is not null)
                ? 0
                : NativeMethods.DefSubclassProc(window, message, wordParameter, longParameter);
        }
        finally
        {
            CompleteCallback(message);
        }
    }

    /// <summary>Invokes a managed message handler and captures its failure.</summary>
    /// <param name="message">The message identifier.</param>
    /// <param name="wordParameter">The first message argument.</param>
    /// <param name="longParameter">The second message argument.</param>
    /// <returns>The managed result, or an unhandled result.</returns>
    private (bool Handled, nint Result) InvokeCallback(uint message, nuint wordParameter, nint longParameter)
    {
        if (_disposeRequested || _failure is not null || message == 0x82)
        {
            return default;
        }

        try
        {
            return _callback(message, wordParameter, longParameter);
        }
        catch (Exception error)
        {
            _failure ??= ExceptionDispatchInfo.Capture(error);
            return default;
        }
    }

    /// <summary>Releases the native root or completes deferred destruction after callbacks return.</summary>
    /// <param name="message">The completed message identifier.</param>
    private void CompleteCallback(uint message)
    {
        _callbackDepth--;
        if (message == 0x82)
        {
            _nativeDestroyed = true;
        }

        if (_nativeDestroyed && _callbackDepth == 0)
        {
            var window = Handle;
            Handle = 0;
            _root.Free();
            _destroyed(window);
        }
        else if (_disposeRequested && _callbackDepth == 0)
        {
            Destroy();
        }
    }
}
