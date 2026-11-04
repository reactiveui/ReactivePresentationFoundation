// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Tracks an owner through the complete lifetime of a GTK dialog.</summary>
internal sealed class GtkDialogOwnerLifetime : IDisposable
{
    /// <summary>The observed owner, if supplied.</summary>
    private readonly Window? _owner;

    /// <summary>The nested frames to stop after close.</summary>
    private readonly List<DispatcherFrame> _frames = [];

    /// <summary>Initializes a new instance of the <see cref="GtkDialogOwnerLifetime"/> class.</summary>
    /// <param name="owner">The managed owner.</param>
    internal GtkDialogOwnerLifetime(Window? owner)
    {
        _owner = owner;
        if (owner is null)
        {
            return;
        }

        owner.CloseCommitted += OnOwnerClose;
        IsCancelled = owner.IsCloseCommitted;
    }

    /// <summary>Gets whether owner close has committed.</summary>
    internal bool IsCancelled { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_owner is null)
        {
            return;
        }

        _owner.CloseCommitted -= OnOwnerClose;
    }

    /// <summary>Registers a frame for cancellation.</summary>
    /// <param name="frame">The frame to stop.</param>
    internal void AddFrame(DispatcherFrame frame)
    {
        _frames.Add(frame);
        if (!IsCancelled)
        {
            return;
        }

        frame.Continue = false;
    }

    /// <summary>Removes a finished frame.</summary>
    /// <param name="frame">The finished frame.</param>
    internal void RemoveFrame(DispatcherFrame frame) => _frames.Remove(frame);

    /// <summary>Stops all active frames without destroying native widgets in the callback.</summary>
    internal void Cancel()
    {
        IsCancelled = true;
        foreach (var frame in _frames)
        {
            frame.Continue = false;
        }
    }

    /// <summary>Cancels the dialog after its managed owner commits to closing.</summary>
    /// <param name="sender">The owner.</param>
    /// <param name="args">The event data.</param>
    private void OnOwnerClose(object? sender, EventArgs args) => Cancel();
}
