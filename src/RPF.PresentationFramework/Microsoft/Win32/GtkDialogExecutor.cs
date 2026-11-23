// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace Microsoft.Win32;

/// <summary>Owns a dedicated dispatcher for serialized GTK operations.</summary>
/// <remarks>
/// Integration must use one process-wide GTK executor and keep managed window access and application callbacks on their
/// own dispatchers. Worker modal frames must end on dispatcher shutdown. A blocked initializer or callback can delay shutdown.
/// </remarks>
internal sealed class GtkDialogExecutor : IAsyncDisposable
{
    /// <summary>Serializes admission against shutdown.</summary>
    private readonly Lock _gate = new();

    /// <summary>Publishes the dispatcher after initialization completes.</summary>
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Publishes termination after the worker has unwound.</summary>
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The worker initialization, run before accepting operations.</summary>
    private readonly Action _initialize;

    /// <summary>The single shutdown operation, once requested.</summary>
    private Task? _shutdown;

    /// <summary>Initializes a new instance of the <see cref="GtkDialogExecutor"/> class.</summary>
    /// <param name="initialize">The GTK initialization to perform on the worker.</param>
    private GtkDialogExecutor(Action initialize)
    {
        ArgumentNullException.ThrowIfNull(initialize);
        _initialize = initialize;
        var thread = new Thread(Run) { IsBackground = true, Name = "RPF GTK dialog dispatcher" };
        thread.Start();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Task shutdown;
        lock (_gate)
        {
            shutdown = _shutdown ??= StopAsync();
        }

        return new(shutdown);
    }

    /// <summary>Starts a dedicated dispatcher and initializes GTK on its worker.</summary>
    /// <param name="initialize">The GTK initialization to perform on the worker.</param>
    /// <returns>The executor that owns the dispatcher.</returns>
    internal static GtkDialogExecutor Start(Action initialize) => new(initialize);

    /// <summary>Queues an operation on the GTK dispatcher.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="callback">The operation to execute.</param>
    /// <param name="cancellationToken">Cancels initialization waiting or queued work.</param>
    /// <returns>The operation result or its original failure.</returns>
    internal async Task<T> InvokeAsync<T>(Func<T> callback, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var dispatcher = await _ready.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        Task<T> result;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_shutdown is not null, this);
            result = dispatcher.InvokeAsync(callback, DispatcherPriority.Normal, cancellationToken).Task;
        }

        return await result.ConfigureAwait(false);
    }

    /// <summary>Runs initialization and the dispatcher until shutdown.</summary>
    private void Run()
    {
        Dispatcher? dispatcher = null;
        Exception? failure = null;
        try
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            _initialize();
            _ = _ready.TrySetResult(dispatcher);
            while (!dispatcher.HasShutdownStarted)
            {
                Dispatcher.Run();
            }
        }
        catch (Exception exception)
        {
            failure = exception;
            _ = _ready.TrySetException(exception);
        }
        finally
        {
            try
            {
                if (dispatcher?.HasShutdownStarted == false)
                {
                    dispatcher.InvokeShutdown();
                }
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }

            if (failure is null)
            {
                _ = _stopped.TrySetResult();
            }
            else
            {
                _ = _stopped.TrySetException(failure);
            }
        }
    }

    /// <summary>Requests dispatcher shutdown and awaits worker termination.</summary>
    /// <returns>The asynchronous shutdown operation.</returns>
    private async Task StopAsync()
    {
        try
        {
            var dispatcher = await _ready.Task.ConfigureAwait(false);
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        }
        finally
        {
            await _stopped.Task.ConfigureAwait(false);
        }
    }
}
