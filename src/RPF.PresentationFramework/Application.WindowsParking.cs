// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Manages the hidden Windows owner available during a blocking application run.</summary>
public partial class Application
{
    /// <summary>The native parking window and its pending callback failure.</summary>
    private Microsoft.Win32.WindowsParkingWindow? _parkingOwner;

    /// <summary>Whether an accepted Windows session query has admitted deferred shutdown.</summary>
    private bool _parkingShutdownPending;

    /// <summary>The exit code retained when shutdown was admitted during a session query.</summary>
    private int _parkingShutdownExitCode;

    /// <summary>The nesting depth of Windows session-ending callbacks.</summary>
    private int _parkingSessionDepth;

    /// <summary>The hidden native window, owned by the application dispatcher thread.</summary>
    private nint _parkingWindow;

    /// <summary>Gets the borrowed parking HWND, including from a dialog on another thread.</summary>
    internal nint ParkingWindow => Volatile.Read(ref _parkingWindow);

    /// <summary>Gets whether application shutdown has been admitted.</summary>
    internal bool IsApplicationShutdownAdmitted => Volatile.Read(ref _shutdown) || Volatile.Read(ref _parkingShutdownPending);

    /// <summary>Routes a captured native callback failure through the dispatcher.</summary>
    internal void ThrowParkingFailure()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            _parkingOwner?.ThrowPendingFailure();
        }
        catch (Exception error)
        {
            Dispatcher.HandleUnhandledException(error);
        }
    }

    /// <summary>Creates the hidden owner before the application dispatcher begins running.</summary>
    private void CreateParkingWindow()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        _parkingOwner = new(ProcessParkingMessage, ParkingWindowDestroyed);
        Volatile.Write(ref _parkingWindow, _parkingOwner.Handle);
    }

    /// <summary>Unpublishes an owner destroyed outside application shutdown.</summary>
    /// <param name="window">The HWND that was destroyed.</param>
    private void ParkingWindowDestroyed(nint window) => _ = Interlocked.CompareExchange(ref _parkingWindow, 0, window);

    /// <summary>Destroys the owner after application exit handlers have completed.</summary>
    private void DestroyParkingWindow()
    {
        var handle = Interlocked.Exchange(ref _parkingWindow, 0);
        if (handle == 0 || !OperatingSystem.IsWindows())
        {
            return;
        }

        _parkingOwner?.Close();
    }

    /// <summary>Processes application messages delivered to the hidden owner.</summary>
    /// <param name="message">The Windows message identifier.</param>
    /// <param name="wordParameter">The activation state for activation messages.</param>
    /// <param name="longParameter">The session-ending flags for session queries.</param>
    /// <returns>Whether the message was handled and its result.</returns>
    private (bool Handled, nint Result) ProcessParkingMessage(uint message, nuint wordParameter, nint longParameter)
    {
        const uint ActivateApp = 0x001C;
        const uint QueryEndSession = 0x0011;
        const nuint EndSessionLogoff = 0x80000000;
        if (message == ActivateApp)
        {
            _isActive = wordParameter != 0;
            if (wordParameter == 0)
            {
                OnDeactivated(EventArgs.Empty);
            }
            else
            {
                OnActivated(EventArgs.Empty);
            }

            return (false, 0);
        }

        if (message == QueryEndSession)
        {
            var reason = ((nuint)longParameter & EndSessionLogoff) != 0 ? ReasonSessionEnding.Logoff : ReasonSessionEnding.Shutdown;
            return QueueParkingSessionEnding(reason) ? (false, 0) : (true, 0);
        }

        return (false, 0);
    }

    /// <summary>Raises a Windows session query and schedules accepted shutdown after the native message returns.</summary>
    /// <param name="reason">The session-ending reason.</param>
    /// <returns>Whether the request was accepted.</returns>
    private bool QueueParkingSessionEnding(ReasonSessionEnding reason)
    {
        SessionEndingCancelEventArgs arguments = new(reason);
        _parkingSessionDepth++;
        try
        {
            OnSessionEnding(arguments);
        }
        finally
        {
            _parkingSessionDepth--;
        }

        if (arguments.Cancel)
        {
            return false;
        }

        if (_shutdown || _parkingShutdownPending)
        {
            return true;
        }

        AdmitParkingShutdown(0);
        return true;
    }

    /// <summary>Admits shutdown and retains the first requested exit code.</summary>
    /// <param name="exitCode">The requested process exit code.</param>
    private void AdmitParkingShutdown(int exitCode)
    {
        SetExitCode(exitCode);
        _parkingShutdownExitCode = exitCode;
        Volatile.Write(ref _parkingShutdownPending, true);
        try
        {
            _ = Dispatcher.BeginInvoke(CompleteParkingShutdown);
        }
        catch
        {
            Volatile.Write(ref _parkingShutdownPending, false);
            throw;
        }
    }

    /// <summary>Completes an admitted session shutdown after the native callback returns.</summary>
    private void CompleteParkingShutdown()
    {
        if (!_parkingShutdownPending)
        {
            return;
        }

        try
        {
            ShutdownCore(_parkingShutdownExitCode);
        }
        finally
        {
            Volatile.Write(ref _parkingShutdownPending, false);
        }
    }

    /// <summary>Dispatches messages for the parking HWND during the regular application loop.</summary>
    private void PumpParkingWindow()
    {
        if (OperatingSystem.IsWindows())
        {
            _parkingOwner?.Pump();
        }

        ThrowParkingFailure();
    }
}
