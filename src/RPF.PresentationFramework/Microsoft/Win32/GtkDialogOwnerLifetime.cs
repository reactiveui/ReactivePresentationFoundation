// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Tracks an owner through the complete lifetime of a GTK dialog.</summary>
internal sealed class GtkDialogOwnerLifetime : IDisposable
{
    /// <summary>Serializes cancellation with frame registration and removal.</summary>
    private readonly Lock _gate = new();

    /// <summary>The observed owner, if supplied.</summary>
    private readonly Window? _owner;

    /// <summary>The external cancellation registration, if supplied.</summary>
    private readonly CancellationTokenRegistration _registration;

    /// <summary>The nested frames to stop after close.</summary>
    private readonly List<DispatcherFrame> _frames = [];

    /// <summary>Whether cancellation has been published.</summary>
    private bool _cancelled;

    /// <summary>Initializes a new instance of the <see cref="GtkDialogOwnerLifetime"/> class.</summary>
    /// <param name="owner">The managed owner.</param>
    internal GtkDialogOwnerLifetime(Window? owner)
        : this(owner, CancellationToken.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkDialogOwnerLifetime"/> class.</summary>
    /// <param name="owner">The managed owner, observed on its owning dispatcher.</param>
    /// <param name="cancellationToken">The signal that cancels the dialog from another dispatcher.</param>
    internal GtkDialogOwnerLifetime(Window? owner, CancellationToken cancellationToken)
    {
        _owner = owner;
        if (owner is not null)
        {
            owner.CloseCommitted += OnOwnerClose;
            owner.NativeSourceRetiring += OnOwnerClose;
            if (owner.IsCloseCommitted)
            {
                Cancel();
            }
        }

        _registration = cancellationToken.UnsafeRegister(static state => ((GtkDialogOwnerLifetime)state!).Cancel(), this);
    }

    /// <summary>Gets whether owner close or external cancellation has committed.</summary>
    internal bool IsCancelled => Volatile.Read(ref _cancelled);

    /// <inheritdoc/>
    public void Dispose()
    {
        _registration.Dispose();
        if (_owner is null)
        {
            return;
        }

        _owner.CloseCommitted -= OnOwnerClose;
        _owner.NativeSourceRetiring -= OnOwnerClose;
    }

    /// <summary>Registers a frame for cancellation.</summary>
    /// <param name="frame">The frame to stop.</param>
    internal void AddFrame(DispatcherFrame frame)
    {
        bool cancelled;
        lock (_gate)
        {
            _frames.Add(frame);
            cancelled = _cancelled;
        }

        if (!cancelled)
        {
            return;
        }

        frame.Continue = false;
    }

    /// <summary>Removes a finished frame.</summary>
    /// <param name="frame">The finished frame.</param>
    internal void RemoveFrame(DispatcherFrame frame)
    {
        lock (_gate)
        {
            _ = _frames.Remove(frame);
        }
    }

    /// <summary>Stops all active frames without destroying native widgets in the callback.</summary>
    internal void Cancel()
    {
        lock (_gate)
        {
            if (_cancelled)
            {
                return;
            }

            Volatile.Write(ref _cancelled, true);

            // Continue only wakes the owning dispatcher; it does not run its callbacks here.
            // Keep the gate until all registered frames have been signalled.
            foreach (var frame in _frames)
            {
                frame.Continue = false;
            }
        }
    }

    /// <summary>Cancels the dialog after its managed owner commits to closing.</summary>
    /// <param name="sender">The owner.</param>
    /// <param name="args">The event data.</param>
    private void OnOwnerClose(object? sender, EventArgs args) => Cancel();
}
