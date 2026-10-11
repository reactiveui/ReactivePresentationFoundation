// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Admits bounded managed work while the Shell owns the native modal message loop.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class WindowsDialogLoop : IDisposable
{
    /// <summary>The interval between managed-work slices in milliseconds.</summary>
    private const uint PumpInterval = 10;

    /// <summary>The maximum dispatcher operations admitted by one native callback.</summary>
    private const int OperationBurst = 64;

    /// <summary>The innermost dialog on this particular apartment thread.</summary>
    [ThreadStatic]
    private static WindowsDialogLoop? _current;

    /// <summary>The enclosing modal dialog, if managed work opened a nested picker.</summary>
    private readonly WindowsDialogLoop? _previous;

    /// <summary>The dispatcher belonging to the calling apartment thread.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The thread that owns the timer and borrowed dialog.</summary>
    private readonly int _ownerThreadId;

    /// <summary>The interface kept alive by WindowsFolderDialog.Show.</summary>
    private readonly nint _dialog;

    /// <summary>The first failure shared with Shell selection callbacks.</summary>
    private readonly WindowsFolderDialogCallbackState _callbacks;

    /// <summary>The identifier actually allocated by SetTimer, rather than a requested identifier.</summary>
    private nuint _timer;

    /// <summary>Whether this scope is currently executing a managed slice.</summary>
    private bool _pumping;

    /// <summary>Initializes a new instance of the <see cref="WindowsDialogLoop"/> class.</summary>
    /// <param name="dialog">The borrowed dialog interface.</param>
    /// <param name="callbacks">The shared callback failure state.</param>
    private WindowsDialogLoop(nint dialog, WindowsFolderDialogCallbackState callbacks)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _dialog = dialog;
        _callbacks = callbacks;
        _previous = _current;
    }

    /// <summary>Stops callbacks before the dialog reference or subscription can be released.</summary>
    public void Dispose()
    {
        _dispatcher.VerifyAccess();
        var timer = _timer;
        if (timer == 0)
        {
            return;
        }

        _timer = 0;
        _current = _previous;
        if (NativeMethods.KillTimer(0, timer) != 0)
        {
            return;
        }

        _callbacks.Capture(new Win32Exception(Marshal.GetLastPInvokeError(), "Could not remove the native modal dispatcher timer."));
    }

    /// <summary>Starts a thread timer immediately before entering IFileDialog.Show.</summary>
    /// <param name="dialog">The borrowed dialog interface.</param>
    /// <param name="callbacks">The shared callback failure state.</param>
    /// <returns>The fully initialized modal timer scope.</returns>
    internal static WindowsDialogLoop Start(nint dialog, WindowsFolderDialogCallbackState callbacks)
    {
        var scope = new WindowsDialogLoop(dialog, callbacks);
        scope._timer = NativeMethods.SetTimer(0, 0, PumpInterval, &TimerCallback);
        if (scope._timer == 0)
        {
            // Do not show an unpumpable dialog if USER cannot allocate the timer.
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not allocate the native modal dispatcher timer.");
        }

        _current = scope;
        return scope;
    }

    /// <summary>Runs only the innermost matching timer on its owning apartment.</summary>
    /// <param name="window">The timer window, always zero for this thread timer.</param>
    /// <param name="message">The native timer message.</param>
    /// <param name="timer">The timer identifier allocated by USER.</param>
    /// <param name="time">The native message timestamp.</param>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static void TimerCallback(nint window, uint message, nuint timer, uint time)
    {
        var scope = _current;
        if (scope is null || window != 0 || scope._timer != timer || timer == 0
            || scope._ownerThreadId != Environment.CurrentManagedThreadId || scope._pumping
            || scope._callbacks.Error is not null)
        {
            return;
        }

        scope._pumping = true;
        try
        {
            ThrowParkingFailure();

            // Leave Win32 queue dispatch and dialog preprocessing to the Shell.
            // Application.PumpWindows also drains that queue and must not run here.
            scope._dispatcher.PumpNativeModalSlice(OperationBurst);
            ThrowParkingFailure();
        }
        catch (Exception error)
        {
            scope._callbacks.Record(error, scope._dialog);
        }
        finally
        {
            scope._pumping = false;
        }
    }

    /// <summary>Checks a same-thread application's native callback failure without pumping Windows messages.</summary>
    private static void ThrowParkingFailure()
    {
        if (Application.CurrentOrNull is not { } application || !application.CheckAccess())
        {
            return;
        }

        application.ThrowParkingFailure();
    }
}
