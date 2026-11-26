// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Pumps GTK events inside a real nested RPF dispatcher frame.</summary>
internal static class GtkDialogLoop
{
    /// <summary>The maximum native event burst before dispatcher work resumes.</summary>
    private const int EventBurst = 128;

    /// <summary>The event-pump timer interval in milliseconds.</summary>
    private const int PumpInterval = 10;

    /// <summary>The native response signal signature.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="response">The selected response.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void ResponseHandler(nint dialog, int response, nint data);

    /// <summary>Handles a native close request after GTK emits its dialog response.</summary>
    /// <param name="dialog">The emitting dialog.</param>
    /// <param name="nativeEvent">The native delete event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero to leave destruction to the owner.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DeleteHandler(nint dialog, nint nativeEvent, nint data);

    /// <summary>Waits for startup work while pumping owners and any already active GTK dialogs.</summary>
    /// <param name="completed">Checks completion without waiting or doing filesystem work.</param>
    /// <param name="lifetime">The owner lifetime that cancels the wait.</param>
    /// <returns>Whether the startup work completed before cancellation or shutdown.</returns>
    internal static bool WaitUntil(Func<bool> completed, GtkDialogOwnerLifetime lifetime)
    {
        var frame = new DispatcherFrame(exitWhenRequested: false, exitOnShutdown: true);
        lifetime.AddFrame(frame);
        var ready = false;
        var callbacks = new CallbackState(frame, Check);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += (_, _) => Pump(frame, lifetime, callbacks.Check);
        try
        {
            callbacks.Check();
            if (CanContinue(frame, lifetime))
            {
                timer.Start();
                Dispatcher.PushFrame(frame);
            }

            callbacks.ThrowIfFailed();
            return ready && !lifetime.IsCancelled && !frame.Dispatcher.HasShutdownStarted;
        }
        finally
        {
            timer.Stop();
            lifetime.RemoveFrame(frame);
        }

        void Check()
        {
            if (!CanContinue(frame, lifetime) || !completed())
            {
                return;
            }

            ready = true;
            frame.Continue = false;
        }
    }

    /// <summary>Creates a caller exchange that keeps GTK responsive while application code runs.</summary>
    /// <param name="caller">The dispatcher owning the managed dialog.</param>
    /// <param name="lifetime">The GTK dialog lifetime.</param>
    /// <param name="mailbox">An optional caller queue retained through native cleanup.</param>
    /// <returns>The caller exchange.</returns>
    internal static GtkDialogCallerBridge CreateCallerBridge(Dispatcher caller, GtkDialogOwnerLifetime lifetime, GtkDialogCallerMailbox? mailbox = null) =>
        new(caller, () => lifetime.IsCancelled, completed => WaitUntil(completed, lifetime), DrainUntil, mailbox);

    /// <summary>Creates a caller exchange for cleanup that must outlive dialog cancellation.</summary>
    /// <param name="caller">The dispatcher owning the managed resource.</param>
    /// <param name="mailbox">An optional caller queue retained through native cleanup.</param>
    /// <returns>The cleanup exchange.</returns>
    internal static GtkDialogCallerBridge CreateCleanupCallerBridge(Dispatcher caller, GtkDialogCallerMailbox? mailbox = null) =>
        new(
            caller,
            static () => false,
            static completed =>
            {
                DrainUntil(completed);
                return true;
            },
            DrainUntil,
            mailbox);

    /// <summary>Pumps managed application windows on their own dispatcher.</summary>
    internal static void PumpCallerWindows()
    {
        if (Dispatcher.CurrentDispatcher.HasShutdownStarted)
        {
            return;
        }

        PumpWindows();
    }

    /// <summary>Shows a GTK dialog without blocking managed timers or window repainting.</summary>
    /// <param name="dialog">The native dialog.</param>
    /// <param name="checkCallback">Checks for errors captured by native callbacks.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <param name="pumpCallback">Owner-thread work allowed only while the dialog is active.</param>
    /// <param name="responseFilter">Owner-thread response filter that can defer acceptance.</param>
    /// <param name="completedResponse">Checks for deferred completion without blocking.</param>
    /// <param name="acceptance">Application acceptance and deferred response ownership.</param>
    /// <returns>The selected response identifier.</returns>
    internal static int Run(
        nint dialog,
        Action? checkCallback = null,
        GtkDialogOwnerLifetime? lifetime = null,
        Action? pumpCallback = null,
        Func<int, bool>? responseFilter = null,
        Func<int?>? completedResponse = null,
        GtkDialogAcceptance? acceptance = null)
    {
        var frame = new DispatcherFrame(exitWhenRequested: false, exitOnShutdown: true);
        lifetime?.AddFrame(frame);
        var state = new ResponseState(frame, responseFilter, acceptance?.AcceptResponse);
        ResponseHandler handler = (_, value, _) => state.OnResponse(value);
        var signal = NativeMethods.Connect(dialog, "response", Marshal.GetFunctionPointerForDelegate(handler), 0, 0, 0);
        DeleteHandler preventDestroy = static (_, _, _) => 1;
        var deleteSignal = NativeMethods.Connect(dialog, "delete-event", Marshal.GetFunctionPointerForDelegate(preventDestroy), 0, 0, 0);
        var callbacks = new CallbackState(frame, Check);
        var nestedCallbacks = new CallbackState(frame, () => CheckFailures(state, checkCallback));
        var completion = new CallbackState(frame, () => CompleteWhenReady(frame, lifetime, state, completedResponse));
        using var completionSource = new CompletionSource(completion.Check, nestedCallbacks.Check, completion.Fail);
        state.WaitForNestedResponse = finished => WaitForNestedResponse(
            frame,
            lifetime,
            callbacks.Check,
            completionSource.Schedule,
            () => finished() || acceptance?.ResponsePending?.Invoke() == false);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += (_, _) => Pump(frame, lifetime, callbacks.Check, completedResponse is null ? null : completionSource.Schedule);
        try
        {
            if (!CanContinue(frame, lifetime) || !Present(dialog, Check, frame, lifetime))
            {
                return state.Response;
            }

            timer.Start();
            Dispatcher.PushFrame(frame);
            callbacks.ThrowIfFailed();
            nestedCallbacks.ThrowIfFailed();
            completion.ThrowIfFailed();
            state.ThrowIfFailed();
            return state.Response;
        }
        finally
        {
            timer.Stop();
            completionSource.Dispose();
            NativeMethods.Disconnect(dialog, deleteSignal);
            NativeMethods.Disconnect(dialog, signal);
            lifetime?.RemoveFrame(frame);
            GC.KeepAlive(handler);
            GC.KeepAlive(preventDestroy);
        }

        void Check() => CheckActiveCallbacks(state, checkCallback, frame, lifetime, pumpCallback);
    }

    /// <summary>Checks native failures before running work belonging to an active modal invocation.</summary>
    /// <param name="state">The connected response state.</param>
    /// <param name="checkCallback">The native callback failure check.</param>
    /// <param name="frame">The active modal frame.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <param name="pumpCallback">The work permitted while the invocation remains active.</param>
    private static void CheckActiveCallbacks(
        ResponseState state,
        Action? checkCallback,
        DispatcherFrame frame,
        GtkDialogOwnerLifetime? lifetime,
        Action? pumpCallback)
    {
        CheckFailures(state, checkCallback);
        if (!CanContinue(frame, lifetime))
        {
            return;
        }

        pumpCallback?.Invoke();
    }

    /// <summary>Finishes a reentrant native response before returning to its application callback.</summary>
    /// <param name="ownerFrame">The modal frame that owns the response connection.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <param name="checkCallbacks">Checks captured callback failures.</param>
    /// <param name="scheduleCompletion">Schedules validation behind native input.</param>
    /// <param name="finished">Checks whether this response has completed or been superseded.</param>
    private static void WaitForNestedResponse(
        DispatcherFrame ownerFrame,
        GtkDialogOwnerLifetime? lifetime,
        Action checkCallbacks,
        Action scheduleCompletion,
        Func<bool> finished)
    {
        var frame = new DispatcherFrame(exitWhenRequested: false, exitOnShutdown: true);
        lifetime?.AddFrame(frame);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += (_, _) => Pump(frame, lifetime, Check, scheduleCompletion);
        try
        {
            Check();
            if (!CanContinue(frame, lifetime))
            {
                return;
            }

            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
            lifetime?.RemoveFrame(frame);
        }

        void Check()
        {
            checkCallbacks();
            frame.Continue = frame.Continue && CanContinue(ownerFrame, lifetime) && !finished();
        }
    }

    /// <summary>Drains an in-flight callback without ending early on owner cancellation or worker shutdown.</summary>
    /// <param name="completed">Checks whether the callback has completed.</param>
    private static void DrainUntil(Func<bool> completed) => GtkDialogDrainLoop.Run(completed, () =>
    {
        for (var count = 0; count < EventBurst && !completed() && NativeMethods.EventsPending() != 0; count++)
        {
            _ = NativeMethods.Iterate(0);
        }
    });

    /// <summary>Checks errors from native response and chooser callbacks.</summary>
    /// <param name="state">The current response state.</param>
    /// <param name="checkCallback">The chooser's captured-error check.</param>
    private static void CheckFailures(ResponseState state, Action? checkCallback)
    {
        state.ThrowIfFailed();
        checkCallback?.Invoke();
    }

    /// <summary>Completes a validated response while the modal frame remains active.</summary>
    /// <param name="frame">The active frame.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <param name="state">The response state.</param>
    /// <param name="completedResponse">The nonblocking completion check.</param>
    private static void CompleteWhenReady(DispatcherFrame frame, GtkDialogOwnerLifetime? lifetime, ResponseState state, Func<int?>? completedResponse)
    {
        if (!CanContinue(frame, lifetime) || completedResponse?.Invoke() is not int response)
        {
            return;
        }

        state.Accept(response);
    }

    /// <summary>Shows and presents a dialog while honoring reentrant owner closure.</summary>
    /// <param name="dialog">The native chooser.</param>
    /// <param name="check">The owner-thread callback check.</param>
    /// <param name="frame">The active modal frame.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <returns>Whether presentation completed with the frame still active.</returns>
    private static bool Present(nint dialog, Action check, DispatcherFrame frame, GtkDialogOwnerLifetime? lifetime)
    {
        NativeMethods.ShowAll(dialog);
        check();
        if (!CanContinue(frame, lifetime))
        {
            return false;
        }

        NativeMethods.Present(dialog);
        check();
        return CanContinue(frame, lifetime);
    }

    /// <summary>Checks whether the modal frame can continue processing events.</summary>
    /// <param name="frame">The nested dispatcher frame.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <returns>Whether the frame and owner remain active.</returns>
    private static bool CanContinue(DispatcherFrame frame, GtkDialogOwnerLifetime? lifetime) =>
        frame.Continue && !PresentationRuntime.IsDispatcherStopping && lifetime?.IsCancelled != true;

    /// <summary>Processes a bounded native event burst until the modal frame ends.</summary>
    /// <param name="frame">The nested dispatcher frame.</param>
    /// <param name="lifetime">The optional owner lifetime.</param>
    /// <param name="checkCallback">Checks for failures from native callbacks.</param>
    /// <param name="scheduleCompletion">Schedules completion behind native input events.</param>
    private static void Pump(DispatcherFrame frame, GtkDialogOwnerLifetime? lifetime, Action? checkCallback, Action? scheduleCompletion = null)
    {
        checkCallback?.Invoke();
        if (!CanContinue(frame, lifetime))
        {
            return;
        }

        PumpWindows();
        if (!CanContinue(frame, lifetime))
        {
            return;
        }

        scheduleCompletion?.Invoke();
        for (var count = 0; count < EventBurst && CanContinue(frame, lifetime) && NativeMethods.EventsPending() != 0; count++)
        {
            _ = NativeMethods.Iterate(0);
            checkCallback?.Invoke();
        }
    }

    /// <summary>Repaints managed windows on their application thread.</summary>
    private static void PumpWindows()
    {
        if (Application.CurrentOrNull is not { } app || !app.CheckAccess())
        {
            return;
        }

        app.PumpWindows();
    }

    /// <summary>Owns one idle check at a time for a modal invocation.</summary>
    private sealed class CompletionSource : IDisposable
    {
        /// <summary>The priority used by normal GTK input sources.</summary>
        private const int DefaultSourcePriority = 0;

        /// <summary>The rooted native callback.</summary>
        private readonly IdleHandler _handler;

        /// <summary>The pending source identifier, or zero.</summary>
        private uint _source;

        /// <summary>Whether this modal invocation has ended.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="CompletionSource"/> class.</summary>
        /// <param name="check">The exception-capturing completion check.</param>
        /// <param name="checkCallbacks">Checks native callback failures after a nested event iteration.</param>
        /// <param name="fail">Captures failures before returning across the native callback boundary.</param>
        internal CompletionSource(Action check, Action checkCallbacks, Action<Exception> fail)
        {
            _handler = _ =>
            {
                try
                {
                    if (!_disposed)
                    {
                        // Give native input another dispatch opportunity after GLib's outer readiness check.
                        _ = NativeMethods.Iterate(0);
                        if (!_disposed)
                        {
                            checkCallbacks();
                        }
                    }

                    if (!_disposed && NativeMethods.GdkEventsPending() != 0)
                    {
                        return 1;
                    }

                    _source = 0;
                    if (!_disposed)
                    {
                        check();
                    }
                }
                catch (Exception exception)
                {
                    _source = 0;
                    fail(exception);
                }

                return 0;
            };
        }

        /// <summary>The GLib idle callback signature.</summary>
        /// <param name="data">The unused callback data.</param>
        /// <returns>Zero to remove this one-shot source.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int IdleHandler(nint data);

        /// <summary>Removes pending work on the owner thread before native dialog teardown.</summary>
        public void Dispose()
        {
            _disposed = true;
            if (_source != 0)
            {
                _ = NativeMethods.RemoveSource(_source);
                _source = 0;
            }

            GC.KeepAlive(_handler);
        }

        /// <summary>Schedules with normal GTK input priority without waiting for idle sources.</summary>
        internal void Schedule()
        {
            if (_disposed || _source != 0)
            {
                return;
            }

            _source = NativeMethods.AddIdleWithPriority(DefaultSourcePriority, Marshal.GetFunctionPointerForDelegate(_handler), 0, 0);
        }
    }

    /// <summary>Captures a native callback failure until the modal frame unwinds.</summary>
    /// <param name="frame">The frame stopped after a failure.</param>
    /// <param name="check">The native callback failure check.</param>
    private sealed class CallbackState(DispatcherFrame frame, Action? check)
    {
        /// <summary>The first callback failure observed by this modal invocation.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Checks callbacks without routing their errors through a dispatcher timer.</summary>
        internal void Check()
        {
            if (_failure is not null)
            {
                return;
            }

            try
            {
                check?.Invoke();
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        /// <summary>Captures a callback failure and stops the owning frame.</summary>
        /// <param name="exception">The failure crossing the callback boundary.</param>
        internal void Fail(Exception exception)
        {
            _failure ??= ExceptionDispatchInfo.Capture(exception);
            frame.Continue = false;
        }

        /// <summary>Rethrows the original failure after leaving the nested frame.</summary>
        internal void ThrowIfFailed() => _failure?.Throw();
    }

    /// <summary>Retains the first response for one modal invocation.</summary>
    /// <param name="frame">The frame to stop after a response.</param>
    /// <param name="responseFilter">The optional deferred acceptance filter.</param>
    /// <param name="acceptResponse">The optional connected application acceptance callback.</param>
    private sealed class ResponseState(DispatcherFrame frame, Func<int, bool>? responseFilter, Func<int, bool>? acceptResponse)
    {
        /// <summary>The failure captured at the unmanaged response boundary.</summary>
        private ExceptionDispatchInfo? _failure;

        /// <summary>Whether a response has already been captured.</summary>
        private bool _hasResponse;

        /// <summary>Identifies the latest native response during nested application callbacks.</summary>
        private long _generation;

        /// <summary>Identifies the latest response whose application callback has returned.</summary>
        private long _completedGeneration;

        /// <summary>Counts application acceptance callbacks currently on the stack.</summary>
        private int _acceptanceDepth;

        /// <summary>Gets or sets the pump used to finish a response emitted inside an application callback.</summary>
        internal Action<Func<bool>>? WaitForNestedResponse { get; set; }

        /// <summary>Gets the first native response, or zero before a response.</summary>
        internal int Response { get; private set; }

        /// <summary>Rethrows a response callback failure on the owner thread.</summary>
        internal void ThrowIfFailed() => _failure?.Throw();

        /// <summary>Captures the first response and stops the modal frame.</summary>
        /// <param name="value">The native response.</param>
        internal void OnResponse(int value)
        {
            if (_hasResponse || _failure is not null)
            {
                return;
            }

            try
            {
                var generation = ++_generation;
                if (responseFilter?.Invoke(value) != false)
                {
                    Accept(value);
                }
                else if (_acceptanceDepth != 0)
                {
                    // A synchronous native response emitted from application code must finish its
                    // own callback before that native emission returns to the application.
                    WaitForNestedResponse?.Invoke(() => _hasResponse || _failure is not null ||
                        _generation != generation || _completedGeneration >= generation);
                }
            }
            catch (Exception exception)
            {
                _failure ??= ExceptionDispatchInfo.Capture(exception);
                frame.Continue = false;
            }
        }

        /// <summary>Invokes application acceptance without disconnecting reentrant native responses.</summary>
        /// <param name="value">The validated native response.</param>
        internal void Accept(int value)
        {
            if (_hasResponse || _failure is not null)
            {
                return;
            }

            var generation = _generation;
            _acceptanceDepth++;
            try
            {
                if (acceptResponse?.Invoke(value) != false)
                {
                    Complete(value);
                }
            }
            finally
            {
                _acceptanceDepth--;
                _completedGeneration = Math.Max(_completedGeneration, generation);
            }
        }

        /// <summary>Completes a response after optional asynchronous validation.</summary>
        /// <param name="value">The response to publish.</param>
        private void Complete(int value)
        {
            if (_hasResponse)
            {
                return;
            }

            _hasResponse = true;
            Response = value;
            frame.Continue = false;
        }
    }
}
