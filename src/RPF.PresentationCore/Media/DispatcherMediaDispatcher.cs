// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.Media;

/// <summary>Bridges awaited bounded delivery to the owning WPF dispatcher.</summary>
/// <param name="dispatcher">The owning dispatcher.</param>
internal sealed class DispatcherMediaDispatcher(Dispatcher dispatcher) : IMediaDispatcher
{
    /// <summary>Occurs when the owner must cancel idle sessions.</summary>
    public event EventHandler ShutdownStarted
    {
        add => dispatcher.ShutdownStarted += value;
        remove => dispatcher.ShutdownStarted -= value;
    }

    /// <summary>Gets whether the owning dispatcher has begun shutdown.</summary>
    public bool HasShutdownStarted => dispatcher.HasShutdownStarted;

    /// <summary>Requires the creating dispatcher thread.</summary>
    public void VerifyAccess() => dispatcher.VerifyAccess();

    /// <summary>Awaits a bounded callback on the owner dispatcher.</summary>
    /// <param name="action">The action value.</param>
    /// <param name="cancellationToken">The cancellationToken value.</param>
    /// <returns>Completion of the callback or cancellation of dispatcher delivery.</returns>
    public async ValueTask InvokeAsync(Action action, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DispatcherOperation operation;
        try
        {
            operation = dispatcher.InvokeAsync(action, DispatcherPriority.Render, cancellationToken);
        }
        catch (InvalidOperationException) when (dispatcher.HasShutdownStarted)
        {
            throw new OperationCanceledException("The media dispatcher has shut down.", cancellationToken);
        }

        try
        {
            await operation.Task.ConfigureAwait(false);
        }
        catch (Exception) when (operation.Task.IsFaulted)
        {
            // The operation retains its fault for normal dispatcher diagnostics.
            // A user handler throwing must not be translated into MediaFailed.
        }
    }
}
