// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Windows.Threading;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Waits for session work without retaining a dispatcher frame past shutdown.</summary>
internal sealed partial class GtkDispatcherService
{
    /// <summary>Runs admitted native session work, retaining only its own caller mailbox after shutdown.</summary>
    /// <typeparam name="T">The operation result.</typeparam>
    /// <param name="callback">The GTK worker operation.</param>
    /// <param name="mailbox">The session's caller queue.</param>
    /// <param name="shutdown">An optional action invoked synchronously when caller shutdown begins.</param>
    /// <param name="cancel">Cancels the session if caller pumping fails.</param>
    /// <returns>The worker result after native cleanup.</returns>
    internal T InvokeSession<T>(Func<T> callback, GtkDialogCallerMailbox mailbox, Action<Task>? shutdown, Action cancel)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.VerifyProcessingEnabled();
        var admittedDuringShutdownHandler = PresentationRuntime.IsDispatcherStopping && !dispatcher.HasShutdownStarted;
        var outcome = new Outcome<T>();
        var worker = InvokeAsync(callback);
        var observation = outcome.Observe(worker);
        EventHandler stopping = (_, _) => shutdown?.Invoke(worker);
        if (shutdown is not null)
        {
            dispatcher.ShutdownStarted += stopping;
        }

        mailbox.EnterWait();
        var previousContext = SynchronizationContext.Current;
        try
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            return DrainSession(observation, outcome, dispatcher, mailbox, cancel, admittedDuringShutdownHandler);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
            mailbox.ExitWait();
            if (shutdown is not null)
            {
                dispatcher.ShutdownStarted -= stopping;
            }
        }
    }

    /// <summary>Cancels native work without losing the caller failure or a cancellation failure.</summary>
    /// <param name="failure">The latest caller failure.</param>
    /// <param name="previous">An earlier caller failure, if any.</param>
    /// <param name="cancel">The native session cancellation action.</param>
    /// <returns>The preserved exception information.</returns>
    private static ExceptionDispatchInfo CaptureSessionFailure(Exception failure, ExceptionDispatchInfo? previous, Action cancel)
    {
        var captured = previous is null ? failure : new AggregateException(previous.SourceException, failure);
        try
        {
            cancel();
        }
        catch (Exception cancellationFailure)
        {
            captured = new AggregateException(captured, cancellationFailure);
        }

        return ExceptionDispatchInfo.Capture(captured);
    }

    /// <summary>Retains worker ownership until initialization, callbacks and native cleanup finish.</summary>
    /// <typeparam name="T">The worker result type.</typeparam>
    /// <param name="observation">The complete worker outcome observation.</param>
    /// <param name="outcome">The observed result or failure.</param>
    /// <param name="dispatcher">The original caller dispatcher.</param>
    /// <param name="mailbox">The session caller queue.</param>
    /// <param name="cancel">The cancellation action after a caller failure.</param>
    /// <param name="admittedDuringShutdownHandler">Whether shutdown had entered a synchronous handler at admission.</param>
    /// <returns>The completed worker result.</returns>
    private T DrainSession<T>(Task observation, Outcome<T> outcome, Dispatcher dispatcher, GtkDialogCallerMailbox mailbox, Action cancel, bool admittedDuringShutdownHandler)
    {
        ExceptionDispatchInfo? callerFailure = null;
        while (!observation.IsCompleted)
        {
            try
            {
                GtkDialogCallerMailbox.DrainActive();
                if (callerFailure is null && !dispatcher.HasShutdownStarted &&
                    (!PresentationRuntime.IsDispatcherStopping || admittedDuringShutdownHandler))
                {
                    dispatcher.PumpNativeModalSlice(1);
                    pumpCaller();
                }
            }
            catch (Exception exception)
            {
                callerFailure = CaptureSessionFailure(exception, callerFailure, cancel);
            }

            if (!observation.IsCompleted)
            {
                mailbox.WaitForWork();
            }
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
    }
}
