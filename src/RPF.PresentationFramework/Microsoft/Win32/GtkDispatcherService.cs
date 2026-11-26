// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Runs GTK work on one dispatcher while synchronous callers continue processing their own work.</summary>
/// <param name="initialize">Initializes GTK on the worker before each operation.</param>
/// <param name="pumpCaller">Pumps caller-owned native windows during a synchronous wait.</param>
internal sealed partial class GtkDispatcherService(Action initialize, Action pumpCaller) : IAsyncDisposable
{
    /// <summary>The process-lifetime dispatcher; failed GTK initialization does not poison it.</summary>
    private readonly GtkDialogExecutor _executor = GtkDialogExecutor.Start(static () => { });

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _executor.DisposeAsync();

    /// <summary>Runs initialization or cleanup without cancelling it on caller shutdown.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The worker operation.</param>
    /// <returns>The result.</returns>
    internal T Invoke<T>(Func<T> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        return InvokeCore(_ => callback(), cancelOnShutdown: false);
    }

    /// <summary>Runs work with a token signaled when the caller dispatcher starts shutting down.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The worker operation.</param>
    /// <returns>The result.</returns>
    internal T Invoke<T>(Func<CancellationToken, T> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        return InvokeCore(callback, cancelOnShutdown: true);
    }

    /// <summary>Queues a GTK operation without blocking its caller.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The worker operation.</param>
    /// <returns>The operation task.</returns>
    internal Task<T> InvokeAsync<T>(Func<T> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        return _executor.InvokeAsync(() => Run(callback, culture, uiCulture));
    }

    /// <summary>Runs a worker operation with the submitting caller's culture.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The operation.</param>
    /// <param name="culture">The caller's culture.</param>
    /// <param name="uiCulture">The caller's UI culture.</param>
    /// <returns>The result.</returns>
    private T Run<T>(Func<T> callback, CultureInfo culture, CultureInfo uiCulture)
    {
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
            initialize();
            return callback();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    /// <summary>Waits for worker cleanup while processing the caller dispatcher.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="callback">The worker operation.</param>
    /// <param name="cancelOnShutdown">Whether caller shutdown cancels the operation.</param>
    /// <returns>The operation result.</returns>
    private T InvokeCore<T>(Func<CancellationToken, T> callback, bool cancelOnShutdown)
    {
        if (_executor.CheckAccess())
        {
            initialize();
            return callback(CancellationToken.None);
        }

        var dispatcher = Dispatcher.CurrentDispatcher;
        if (dispatcher.HasShutdownFinished)
        {
            throw new InvalidOperationException("The caller dispatcher has shut down.");
        }

        dispatcher.VerifyProcessingEnabled();
        dispatcher.DeferShutdownCompletion();

        T? result = default;
        ExceptionDispatchInfo? operationFailure = null;
        try
        {
            result = InvokeAdmitted(dispatcher, callback, cancelOnShutdown);
        }
        catch (Exception exception)
        {
            operationFailure = ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            dispatcher.ReleaseShutdownCompletion();
        }
        catch (Exception shutdownFailure) when (operationFailure is not null)
        {
            throw new AggregateException(operationFailure.SourceException, shutdownFailure);
        }

        operationFailure?.Throw();
        return result!;
    }

    /// <summary>Runs admitted work while the caller can service cleanup callbacks.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="dispatcher">The caller dispatcher.</param>
    /// <param name="callback">The worker operation.</param>
    /// <param name="cancelOnShutdown">Whether shutdown cancels the operation.</param>
    /// <returns>The worker result.</returns>
    private T InvokeAdmitted<T>(Dispatcher dispatcher, Func<CancellationToken, T> callback, bool cancelOnShutdown)
    {
        var admittedDuringShutdownHandler = PresentationRuntime.IsDispatcherStopping && !dispatcher.HasShutdownStarted;
        using var cancellation = new CancellationTokenSource();
        EventHandler shutdown = (_, _) => cancellation.Cancel();
        if (cancelOnShutdown)
        {
            dispatcher.ShutdownStarted += shutdown;
        }

        try
        {
            // A dialog opened from ShutdownStarted may run until that handler returns,
            // as on WPF. Operations admitted earlier are cancelled by the subscription.
            if (cancelOnShutdown && dispatcher.HasShutdownStarted)
            {
                cancellation.Cancel();
            }

            var outcome = new Outcome<T>();
            var observation = outcome.Observe(InvokeAsync(() => callback(cancellation.Token)));
            return DrainOutcome(observation, outcome, cancellation, dispatcher, admittedDuringShutdownHandler);
        }
        finally
        {
            if (cancelOnShutdown)
            {
                dispatcher.ShutdownStarted -= shutdown;
            }
        }
    }

    /// <summary>Retains caller and worker failures after worker cleanup has completed.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="observation">The worker outcome observation.</param>
    /// <param name="outcome">The captured worker result.</param>
    /// <param name="cancellation">The signal used to stop worker work after caller failure.</param>
    /// <param name="dispatcher">The caller dispatcher.</param>
    /// <param name="admittedDuringShutdownHandler">Whether the operation began inside the shutdown-started event.</param>
    /// <returns>The worker result.</returns>
    private T DrainOutcome<T>(Task observation, Outcome<T> outcome, CancellationTokenSource cancellation, Dispatcher dispatcher, bool admittedDuringShutdownHandler)
    {
        ExceptionDispatchInfo? callerFailure = null;
        try
        {
            GtkDialogDrainLoop.Run(() => observation.IsCompleted, PumpAdmittedCaller, cancellation.Cancel);
        }
        catch (Exception exception)
        {
            callerFailure = ExceptionDispatchInfo.Capture(exception);
        }

        T result;
        try
        {
            result = outcome.GetResult();
        }
        catch (Exception workerFailure) when (callerFailure is not null)
        {
            throw new AggregateException(callerFailure.SourceException, workerFailure);
        }

        callerFailure?.Throw();
        return result;

        void PumpAdmittedCaller()
        {
            if (PresentationRuntime.IsDispatcherStopping && (!admittedDuringShutdownHandler || dispatcher.HasShutdownStarted))
            {
                return;
            }

            pumpCaller();
        }
    }

    /// <summary>Captures a task result without blocking the caller thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    private sealed class Outcome<T>
    {
        /// <summary>The completed value.</summary>
        private T? _value;

        /// <summary>The original worker exception.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Captures completion without using a synchronous task wait.</summary>
        /// <param name="operation">The worker task.</param>
        /// <returns>The completion observation.</returns>
        internal async Task Observe(Task<T> operation)
        {
            try
            {
                _value = await operation.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _failure = ExceptionDispatchInfo.Capture(exception);
            }
        }

        /// <summary>Returns the observed result or rethrows the original failure.</summary>
        /// <returns>The worker result.</returns>
        internal T GetResult()
        {
            _failure?.Throw();
            return _value!;
        }
    }
}
