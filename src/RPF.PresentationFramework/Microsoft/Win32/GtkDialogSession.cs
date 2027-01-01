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

    /// <summary>Signals shutdown only for a dialog with an application owner.</summary>
    private readonly CancellationTokenSource _shutdownCancellation = new();

    /// <summary>The worker-owned close action while a chooser exists.</summary>
    private Action? _closePresentation;

    /// <summary>The Wayland export retained until the worker has destroyed its chooser.</summary>
    private GtkDialogParent? _parent;

    /// <summary>Initializes a new instance of the <see cref="GtkDialogSession"/> class.</summary>
    /// <param name="model">The caller-owned managed dialog.</param>
    internal GtkDialogSession(CommonItemDialog model)
    {
        Options = new(model);
        var owner = model.DialogOwner;
        Caller = Dispatcher.CurrentDispatcher;
        Mailbox = new(Caller);
        _owner = owner;
        _ownerCancellation = owner is null ? null : new(owner);
        var host = owner?.NativeHost;
        HasX11Parent = host is IX11DialogParentHost;
        HasWaylandParent = host is IWaylandDialogParentHost;
    }

    /// <summary>Gets the native options captured before the worker starts.</summary>
    internal GtkDialogOptions Options { get; }

    /// <summary>Gets the dispatcher owning the managed dialog.</summary>
    internal Dispatcher Caller { get; }

    /// <summary>Gets the caller queue retained until native cleanup has completed.</summary>
    internal GtkDialogCallerMailbox Mailbox { get; }

    /// <summary>Gets the Linux session channel, leaving other GTK backends on their dispatcher bridge.</summary>
    internal GtkDialogCallerMailbox? CallerMailbox => OperatingSystem.IsLinux() ? Mailbox : null;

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
                _shutdownCancellation.Dispose();
                Mailbox.Dispose();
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
        if (!OperatingSystem.IsLinux())
        {
            return RunWithDispatcher(callback, ownerToken);
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ownerToken, _shutdownCancellation.Token);
        return GtkSharedDispatcher.InvokeSession(() => callback(linked.Token), Mailbox, _owner is null ? null : Shutdown, _shutdownCancellation.Cancel);

        void Shutdown(Task worker)
        {
            if (Caller.FrameDepth != 0 || Caller.IsShutdownCompletionDeferred)
            {
                return;
            }

            _shutdownCancellation.Cancel();

            // A callback cannot join its own stack. Close presentation on GTK in that
            // case and retain its resources until the callback and worker unwind.
            var closed = Mailbox.IsInvoking || !Mailbox.IsInnermost
                ? GtkSharedDispatcher.InvokeAsync(ClosePresentation)
                : worker;
            WaitForWorker(closed);
            if (ReferenceEquals(closed, worker) || closed.Exception is not { } failure)
            {
                return;
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure.InnerException ?? failure).Throw();
        }
    }

    /// <summary>Runs additional GTK work from a session callback, including after dispatcher completion.</summary>
    /// <typeparam name="T">The worker result.</typeparam>
    /// <param name="callback">The worker operation.</param>
    /// <returns>The completed nested worker value.</returns>
    internal T InvokeWorker<T>(Func<T> callback) =>
        OperatingSystem.IsLinux()
            ? GtkSharedDispatcher.InvokeSession(callback, Mailbox, null, _shutdownCancellation.Cancel)
            : GtkSharedDispatcher.Invoke(callback);

    /// <summary>Updates the worker-owned presentation action without crossing caller-owned state.</summary>
    /// <param name="close">The close action, or null after native teardown.</param>
    internal void SetPresentationClose(Action? close) => _closePresentation = close;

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

    /// <summary>Preserves the existing dispatcher-retaining GTK path on other operating systems.</summary>
    /// <typeparam name="T">The native operation value.</typeparam>
    /// <param name="callback">The native work.</param>
    /// <param name="ownerToken">The managed owner lifetime.</param>
    /// <returns>The original dispatcher-based result.</returns>
    private static T RunWithDispatcher<T>(Func<CancellationToken, T> callback, CancellationToken ownerToken) =>
        GtkSharedDispatcher.Invoke(shutdown =>
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ownerToken, shutdown);
            return callback(linked.Token);
        });

    /// <summary>Removes native presentation without reclaiming a still-executing caller callback.</summary>
    /// <returns>True once the GTK close action has returned.</returns>
    private bool ClosePresentation()
    {
        _closePresentation?.Invoke();
        return true;
    }

    /// <summary>Joins native shutdown work without admitting unrelated dispatcher operations.</summary>
    /// <param name="completion">The worker completion.</param>
    private void WaitForWorker(Task completion)
    {
        while (!completion.IsCompleted)
        {
            GtkDialogCallerMailbox.DrainActive();
            if (!completion.IsCompleted)
            {
                Mailbox.WaitForWork();
            }
        }
    }
}
