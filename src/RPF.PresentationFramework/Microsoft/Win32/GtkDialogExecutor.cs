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

    /// <summary>The dedicated owner thread.</summary>
    private readonly Thread _thread;

    /// <summary>The single shutdown operation, once requested.</summary>
    private Task? _shutdown;

    /// <summary>Initializes a new instance of the <see cref="GtkDialogExecutor"/> class.</summary>
    /// <param name="initialize">The GTK initialization to perform on the worker.</param>
    private GtkDialogExecutor(Action initialize)
    {
        ArgumentNullException.ThrowIfNull(initialize);
        _initialize = initialize;
        _thread = new(Run) { IsBackground = true, Name = "RPF GTK dialog dispatcher" };
        _thread.Start();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Task shutdown;
        TaskCompletionSource? completion = null;
        lock (_gate)
        {
            if (_shutdown is null)
            {
                completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
                _shutdown = completion.Task;
            }

            shutdown = _shutdown;
        }

        if (completion is not null)
        {
            _ = StopAsync(completion);
        }

        return new(shutdown);
    }

    /// <summary>Starts a dedicated dispatcher and initializes GTK on its worker.</summary>
    /// <param name="initialize">The GTK initialization to perform on the worker.</param>
    /// <returns>The executor that owns the dispatcher.</returns>
    internal static GtkDialogExecutor Start(Action initialize) => new(initialize);

    /// <summary>Gets whether the current thread owns this executor.</summary>
    /// <returns>Whether the caller is the worker.</returns>
    internal bool CheckAccess() => ReferenceEquals(_thread, Thread.CurrentThread);

    /// <summary>Queues an operation on the GTK dispatcher.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="callback">The operation to execute.</param>
    /// <param name="cancellationToken">Cancels initialization waiting or queued work.</param>
    /// <returns>The operation result or its original failure.</returns>
    internal async Task<T> InvokeAsync<T>(Func<T> callback, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var dispatcher = await _ready.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        var invocation = new Invocation<T>(callback);
        Task<T> result;
        try
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_shutdown is not null, this);
            }

            result = dispatcher.InvokeAsync(invocation.Run, DispatcherPriority.Normal, cancellationToken).Task;
        }
        catch (Exception publicationFailure)
        {
            if (!invocation.TryAbandon())
            {
                var callbackFailure = await invocation.Completion.ConfigureAwait(false);
                if (callbackFailure is not null)
                {
                    throw new AggregateException(publicationFailure, callbackFailure);
                }
            }

            throw;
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
    /// <param name="completion">The shared shutdown completion published before shutdown begins.</param>
    /// <returns>The asynchronous shutdown completion publisher.</returns>
    private async Task StopAsync(TaskCompletionSource completion)
    {
        Exception? failure = null;
        try
        {
            var dispatcher = await _ready.Task.ConfigureAwait(false);
            dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        try
        {
            await _stopped.Task.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = failure is null || ReferenceEquals(failure, exception)
                ? exception
                : new AggregateException(failure, exception);
        }

        if (failure is null)
        {
            completion.SetResult();
        }
        else
        {
            completion.SetException(failure);
        }
    }

    /// <summary>Separates callback admission from dispatcher operation publication.</summary>
    /// <typeparam name="T">The callback result type.</typeparam>
    /// <param name="callback">The callback to admit or abandon.</param>
    private sealed class Invocation<T>(Func<T> callback)
    {
        /// <summary>Serializes callback entry against abandonment.</summary>
        private readonly Lock _admission = new();

        /// <summary>Reports callback completion independently of dispatcher publication.</summary>
        private readonly TaskCompletionSource<Exception?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The callback, released on entry or abandonment.</summary>
        private Func<T>? _callback = callback;

        /// <summary>Whether the callback has been admitted.</summary>
        private bool _entered;

        /// <summary>Gets completion and any callback failure.</summary>
        internal Task<Exception?> Completion => _completion.Task;

        /// <summary>Prevents callback entry if it has not already been admitted.</summary>
        /// <returns>Whether the invocation was abandoned before entry.</returns>
        internal bool TryAbandon()
        {
            lock (_admission)
            {
                if (_entered)
                {
                    return false;
                }

                _callback = null;
                return true;
            }
        }

        /// <summary>Runs the admitted callback or ignores an abandoned invocation.</summary>
        /// <returns>The callback result, or the default result after abandonment.</returns>
        internal T Run()
        {
            Func<T>? admitted;
            lock (_admission)
            {
                admitted = _callback;
                _callback = null;
                if (admitted is null)
                {
                    return default!;
                }

                _entered = true;
            }

            Exception? failure = null;
            try
            {
                return admitted();
            }
            catch (Exception exception)
            {
                failure = exception;
                throw;
            }
            finally
            {
                _ = _completion.TrySetResult(failure);
            }
        }
    }
}
