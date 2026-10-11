// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows;

/// <summary>Provides application shutdown behavior.</summary>
public partial class Application
{
    /// <summary>Closes application windows and releases the host after shutdown is admitted.</summary>
    /// <param name="exitCode">The admitted exit code.</param>
    private void ShutdownCore(int exitCode)
    {
        RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).VerifyNoPresentingDialogs(null);
        _deferredAutomaticShutdownWindow = null;
        Volatile.Write(ref _shutdown, true);
        SetExitCode(exitCode);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo failure = null;
        foreach (Window window in _windows.Snapshot())
        {
            try
            {
                window.CloseForShutdown();
            }
            catch (Exception exception)
            {
                failure ??= System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }
        }

        var exitArgs = new ExitEventArgs(_exitCode);
        try
        {
            CaptureCleanup(() => OnExit(exitArgs), ref failure);
        }
        finally
        {
            SetExitCode(exitArgs.ApplicationExitCode);
        }

        CaptureCleanup(DestroyParkingWindow, ref failure);
        CaptureCleanup(() => ThemeManager.OnApplicationExit(this), ref failure);
        CaptureCleanup(() => RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).Shutdown(), ref failure);
        if (_runOwnsDispatcher)
        {
            CaptureCleanup(Dispatcher.InvokeShutdown, ref failure);
        }

        failure?.Throw();
    }

    /// <summary>Updates the application and process exit codes when the value changes.</summary>
    /// <param name="exitCode">The requested code.</param>
    private void SetExitCode(int exitCode)
    {
        if (_exitCode == exitCode)
        {
            return;
        }

        _exitCode = exitCode;
        Environment.ExitCode = exitCode;
    }
}
