// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace System.Windows;

/// <summary>Separates dispatcher resource retirement from application-requested window close.</summary>
public partial class Window
{
    /// <summary>Retires native resources without raising managed Closing or Closed notifications.</summary>
    private void RetireForDispatcherShutdown()
    {
        VerifyAccess();
        if (_closeCompleted || _closeInProgress)
        {
            return;
        }

        _closed = true;
        _closeInProgress = true;
        _closedNotificationAttempted = true;
        ExceptionDispatchInfo? failure = null;
        try
        {
            foreach (Window owned in _ownedWindows.Snapshot())
            {
                CaptureCleanup(owned.RetireForDispatcherShutdown, ref failure);
            }

            var application = RetirePresentation(ref failure);
            CaptureCleanup(() => application?.UnregisterWindowForDispatcherShutdown(this), ref failure);
            _closeCompleted = true;
        }
        finally
        {
            _closeInProgress = false;
        }

        failure?.Throw();
    }

    /// <summary>Releases presentation ownership in the same order for close and dispatcher retirement.</summary>
    /// <param name="failure">The first lifecycle failure retained while cleanup continues.</param>
    /// <returns>The application whose window registration remains to be removed.</returns>
    private Application? RetirePresentation(ref ExceptionDispatchInfo? failure)
    {
        CaptureCleanup(ReleaseTaskbarItem, ref failure);
        NotifyNativeSourceRetiring(ref failure);
        CaptureCleanup(() => RPF.Presentation.BrowserRuntimeRegistry.For(Dispatcher).CloseWindow(this), ref failure);
        CaptureCleanup(UnregisterAutomationRoot, ref failure);
        _owner?._ownedWindows.Remove(this);
        _owner = null;
        var host = _host;
        _host = null;
        var retirePresentationSource = _retirePresentationSource;
        _retirePresentationSource = null;
        CaptureCleanup(() => retirePresentationSource?.Invoke(), ref failure);
        CaptureCleanup(UpdateIsVisibleCache, ref failure);
        DetachDispatcherShutdown();
        var application = _application;
        _application = null;
        CaptureCleanup(() => host?.Dispose(), ref failure);
        if (!_presentationDisconnectAttempted)
        {
            _presentationDisconnectAttempted = true;
            CaptureCleanup(() => SetPresentationConnected(false), ref failure);
        }

        return application;
    }

    /// <summary>Attempts every native lifetime notification before reclaiming the shared owner source.</summary>
    /// <param name="failure">The first failure retained while remaining observers are notified.</param>
    private void NotifyNativeSourceRetiring(ref ExceptionDispatchInfo? failure)
    {
        if (NativeSourceRetiring is not { } handlers)
        {
            return;
        }

        foreach (var subscriber in handlers.GetInvocationList())
        {
            var handler = (EventHandler)subscriber;
            CaptureCleanup(() => handler(this, EventArgs.Empty), ref failure);
        }
    }
}
