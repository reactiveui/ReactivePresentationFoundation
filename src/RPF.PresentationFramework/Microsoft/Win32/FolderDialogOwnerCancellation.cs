// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace Microsoft.Win32;

/// <summary>Signals a committed owner close for the lifetime of a platform folder dialog.</summary>
internal sealed class FolderDialogOwnerCancellation : IDisposable
{
    /// <summary>The managed owner.</summary>
    private readonly Window _owner;

    /// <summary>The cancellation source exposed to the platform service.</summary>
    private readonly CancellationTokenSource _source = new();

    /// <summary>Initializes a new instance of the <see cref="FolderDialogOwnerCancellation"/> class.</summary>
    /// <param name="owner">The owner to observe.</param>
    internal FolderDialogOwnerCancellation(Window owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        _owner = owner;
        owner.CloseCommitted += OnCloseCommitted;
        owner.NativeSourceRetiring += OnCloseCommitted;
        if (!owner.IsCloseCommitted)
        {
            return;
        }

        _source.Cancel();
    }

    /// <summary>Gets the token that signals committed closure.</summary>
    internal CancellationToken Token => _source.Token;

    /// <inheritdoc/>
    public void Dispose()
    {
        _owner.CloseCommitted -= OnCloseCommitted;
        _owner.NativeSourceRetiring -= OnCloseCommitted;
        _source.Dispose();
    }

    /// <summary>Signals closure without disposing native dialog objects inside the close callback.</summary>
    /// <param name="sender">The owner.</param>
    /// <param name="args">The event data.</param>
    private void OnCloseCommitted(object? sender, EventArgs args) => _source.Cancel();
}
