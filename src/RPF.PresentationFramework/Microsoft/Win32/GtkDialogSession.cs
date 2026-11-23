// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Retains caller-owned state while a GTK item dialog runs on the shared worker.</summary>
internal sealed class GtkDialogSession : IDisposable
{
    /// <summary>The managed owner, accessed only on the caller dispatcher.</summary>
    private readonly Window? _owner;

    /// <summary>Signals committed owner closure from the caller dispatcher.</summary>
    private readonly FolderDialogOwnerCancellation? _ownerCancellation;

    /// <summary>Identifies cancellation originating from the native chooser itself.</summary>
    private readonly CancellationTokenSource _nativeCancellation = new();

    /// <summary>The Wayland export retained until the worker has destroyed its chooser.</summary>
    private GtkDialogParent? _parent;

    /// <summary>Initializes a new instance of the <see cref="GtkDialogSession"/> class.</summary>
    /// <param name="owner">The caller-owned dialog owner.</param>
    internal GtkDialogSession(Window? owner)
    {
        Caller = Dispatcher.CurrentDispatcher;
        _owner = owner;
        _ownerCancellation = owner is null ? null : new(owner);
        var host = owner?.NativeHost;
        HasX11Parent = host is IX11DialogParentHost;
        HasWaylandParent = host is IWaylandDialogParentHost;
    }

    /// <summary>Gets the dispatcher owning the managed dialog.</summary>
    internal Dispatcher Caller { get; }

    /// <summary>Gets whether the owner can provide an X11 parent.</summary>
    internal bool HasX11Parent { get; }

    /// <summary>Gets whether the owner can export a Wayland parent.</summary>
    internal bool HasWaylandParent { get; }

    /// <summary>Releases owner subscriptions and exports on the caller after native teardown.</summary>
    public void Dispose()
    {
        Caller.VerifyAccess();
        try
        {
            _parent?.Dispose();
        }
        finally
        {
            try
            {
                _ownerCancellation?.Dispose();
            }
            finally
            {
                _nativeCancellation.Dispose();
            }
        }
    }

    /// <summary>Creates an identifiable cancellation for native close or cancellation.</summary>
    /// <returns>The native cancellation exception.</returns>
    internal OperationCanceledException CreateNativeCancellation()
    {
        _nativeCancellation.Cancel();
        return new(_nativeCancellation.Token);
    }

    /// <summary>Checks whether an exception belongs to this dialog's cancellation.</summary>
    /// <param name="exception">The observed cancellation.</param>
    /// <param name="callerToken">The linked owner and dispatcher token.</param>
    /// <returns>Whether this dialog was cancelled.</returns>
    internal bool IsCancellation(OperationCanceledException exception, CancellationToken callerToken) =>
        (callerToken.IsCancellationRequested && exception.CancellationToken == callerToken) ||
        (_nativeCancellation.IsCancellationRequested && exception.CancellationToken == _nativeCancellation.Token);

    /// <summary>Runs a native operation with caller shutdown and owner-close cancellation.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The native operation.</param>
    /// <returns>The result.</returns>
    internal T Run<T>(Func<CancellationToken, T> callback)
    {
        Caller.VerifyAccess();
        var ownerToken = _ownerCancellation?.Token ?? CancellationToken.None;
        return GtkSharedDispatcher.Invoke(shutdown =>
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ownerToken, shutdown);
            return callback(linked.Token);
        });
    }

    /// <summary>Exports or snapshots a parent on the caller dispatcher.</summary>
    /// <param name="useX11">Whether the GTK display selected the X11 parent.</param>
    /// <param name="lifetime">The worker lifetime used to cancel a Wayland export.</param>
    /// <returns>The captured parent identity.</returns>
    internal GtkDialogParentInfo CaptureParent(bool useX11, GtkDialogOwnerLifetime lifetime)
    {
        Caller.VerifyAccess();
        if (useX11 && _owner?.NativeHost is IX11DialogParentHost x11)
        {
            return new(true, x11.X11WindowId, x11.X11DisplayName, null);
        }

        _parent = GtkDialogParent.TryCreateWithLifetime(_owner, lifetime);
        return new(false, 0, null, _parent);
    }
}
