// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Owns the dispatcher frame used while a native folder sheet is open.</summary>
internal sealed class FolderDialogSheetFrame : IDisposable
{
    /// <summary>The dispatcher that owns the frame.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogSheetFrame"/> class.</summary>
    internal FolderDialogSheetFrame()
    {
        Frame = new(exitWhenRequested: false);
        _dispatcher = Frame.Dispatcher;
        _dispatcher.ShutdownStarted += OnShutdown;
        if (!PresentationRuntime.IsDispatcherStopping)
        {
            return;
        }

        Frame.Continue = false;
    }

    /// <summary>Gets the native sheet's frame.</summary>
    internal DispatcherFrame Frame { get; }

    /// <inheritdoc />
    public void Dispose() => _dispatcher.ShutdownStarted -= OnShutdown;

    /// <summary>Begins a native sheet only while its owner and dispatcher are still available.</summary>
    /// <param name="begin">Starts the native sheet.</param>
    /// <param name="ownerClosed">Signals committed owner closure.</param>
    /// <returns>Whether the begin callback was invoked.</returns>
    internal bool TryBegin(Action begin, CancellationToken ownerClosed)
    {
        ArgumentNullException.ThrowIfNull(begin);
        _dispatcher.VerifyAccess();
        if (ownerClosed.IsCancellationRequested || !Frame.Continue || PresentationRuntime.IsDispatcherStopping)
        {
            return false;
        }

        begin();
        return true;
    }

    /// <summary>Starts the modal pump and enters the frame if the sheet is still active.</summary>
    /// <param name="timer">The timer that services native and managed panel work.</param>
    internal void Run(DispatcherTimer timer)
    {
        if (!Frame.Continue || _dispatcher.HasShutdownFinished)
        {
            return;
        }

        timer.Start();
        Dispatcher.PushFrame(Frame);
    }

    /// <summary>Stops the sheet when its dispatcher begins shutdown.</summary>
    /// <param name="sender">The dispatcher.</param>
    /// <param name="e">The event arguments.</param>
    private void OnShutdown(object? sender, EventArgs e) => Frame.Continue = false;
}
