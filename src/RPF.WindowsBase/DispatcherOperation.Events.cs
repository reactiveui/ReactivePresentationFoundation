// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Provides terminal notifications without fields on unsubscribed operations.</summary>
public partial class DispatcherOperation
{
    /// <summary>Occurs after the operation completes, including a faulted callback.</summary>
#nullable disable annotations
    public event EventHandler Completed
    {
#nullable restore annotations
        add => AddEventHandler(value, true);
        remove => RemoveEventHandler(value, true);
    }

    /// <summary>Occurs after cancellation wins before execution starts.</summary>
#nullable disable annotations
    public event EventHandler Aborted
    {
#nullable restore annotations
        add => AddEventHandler(value, false);
        remove => RemoveEventHandler(value, false);
    }

    /// <summary>Claims cancellation and freezes only the successful transition's subscribers.</summary>
    /// <param name="handlers">The immutable eligible snapshot.</param>
    /// <returns>Whether cancellation won.</returns>
    private bool TryAbortStatus(out EventHandler? handlers)
    {
        if (Volatile.Read(ref _completion) is EventState state)
        {
            lock (state.Gate)
            {
                if (!ClaimAbortedStatus())
                {
                    handlers = null;
                    return false;
                }

                state.FreezeIfTerminal(DispatcherOperationStatus.Aborted);
                handlers = state.TakeTerminalHandlers();
                return true;
            }
        }

        if (!ClaimAbortedStatus())
        {
            handlers = null;
            return false;
        }

        handlers = TakeRacingTerminalHandlers();
        return true;
    }

    /// <summary>Adds a persistent subscription before or after the terminal cutoff.</summary>
    /// <param name="handler">The optional subscriber.</param>
    /// <param name="completed">Whether this is the Completed event.</param>
    private void AddEventHandler(EventHandler? handler, bool completed)
    {
        if (handler is null)
        {
            return;
        }

        var state = GetEventState();
        lock (state.Gate)
        {
            state.FreezeIfTerminal(Status);
            if (completed)
            {
                state.Completed += handler;
            }
            else
            {
                state.Aborted += handler;
            }
        }
    }

    /// <summary>Removes a subscription without allocating a carrier for an ordinary operation.</summary>
    /// <param name="handler">The optional subscriber.</param>
    /// <param name="completed">Whether this is the Completed event.</param>
    private void RemoveEventHandler(EventHandler? handler, bool completed)
    {
        if (handler is null || Volatile.Read(ref _completion) is not EventState state)
        {
            return;
        }

        lock (state.Gate)
        {
            state.FreezeIfTerminal(Status);
            if (completed)
            {
                state.Completed -= handler;
            }
            else
            {
                state.Aborted -= handler;
            }
        }
    }

    /// <summary>Publishes one optional carrier while retaining the original completion source.</summary>
    /// <returns>The winning carrier.</returns>
    private EventState GetEventState()
    {
        var completion = Volatile.Read(ref _completion);
        if (completion is EventState state)
        {
            return state;
        }

        var candidate = new EventState(completion);
        return Interlocked.CompareExchange(ref _completion, candidate, completion) is EventState winner ? winner : candidate;
    }

    /// <summary>Freezes eligible completion handlers at the terminal status transition.</summary>
    /// <returns>The immutable eligible snapshot.</returns>
    private EventHandler? CompleteStatus()
    {
        if (Volatile.Read(ref _completion) is EventState state)
        {
            lock (state.Gate)
            {
                state.FreezeIfTerminal(DispatcherOperationStatus.Completed);
                Volatile.Write(ref _status, (int)DispatcherOperationStatus.Completed);
                return state.TakeTerminalHandlers();
            }
        }

        Volatile.Write(ref _status, (int)DispatcherOperationStatus.Completed);
        return TakeRacingTerminalHandlers();
    }

    /// <summary>Claims cancellation before an executing callback can own the operation.</summary>
    /// <returns>Whether this caller changed the status.</returns>
    private bool ClaimAbortedStatus()
    {
        var status = Interlocked.CompareExchange(ref _status, (int)DispatcherOperationStatus.Aborted, (int)DispatcherOperationStatus.Pending);
        return status == (int)DispatcherOperationStatus.Pending || (status == PriorityChanging && ClaimAfterPriorityChange());
    }

    /// <summary>Retries only a removed entry's short callback-free priority reservation.</summary>
    /// <returns>Whether cancellation won after the reservation finished.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private bool ClaimAfterPriorityChange()
    {
        // Only a removed, queued entry may be reserved. Its owner needs no event or registration gate.
        SpinWait spinner = default;
        int status;
        do
        {
            spinner.SpinOnce();
            status = Interlocked.CompareExchange(ref _status, (int)DispatcherOperationStatus.Aborted, (int)DispatcherOperationStatus.Pending);
        }
        while (status == PriorityChanging);

        return status == (int)DispatcherOperationStatus.Pending;
    }

    /// <summary>Finds a first carrier installed concurrently with the terminal transition.</summary>
    /// <returns>Only handlers that linearized before terminal status.</returns>
    private EventHandler? TakeRacingTerminalHandlers()
    {
        if (Volatile.Read(ref _completion) is not EventState state)
        {
            return null;
        }

        lock (state.Gate)
        {
            state.FreezeIfTerminal(Status);
            return state.TakeTerminalHandlers();
        }
    }

    /// <summary>Owns subscriptions only after the first nonnull subscriber.</summary>
    /// <param name="completion">The original completion source.</param>
    private sealed class EventState(object completion)
    {
        /// <summary>Records that later subscription changes cannot change the eligible snapshot.</summary>
        private bool _terminalCutoff;

        /// <summary>Retains only the terminal winner's immutable delivery snapshot.</summary>
        private EventHandler? _terminalHandlers;

        /// <summary>Gets the original completion source, never a replacement task.</summary>
        internal object Completion { get; } = completion;

        /// <summary>Gets the subscription and cutoff gate.</summary>
        internal Lock Gate { get; } = new();

        /// <summary>Gets or sets persistent completion subscribers.</summary>
        internal EventHandler? Completed { get; set; }

        /// <summary>Gets or sets persistent cancellation subscribers.</summary>
        internal EventHandler? Aborted { get; set; }

        /// <summary>Preserves eligible handlers before a late add or remove changes persistent storage.</summary>
        /// <param name="status">The terminal status, or a still-running status.</param>
        internal void FreezeIfTerminal(DispatcherOperationStatus status)
        {
            if (_terminalCutoff || status is not (DispatcherOperationStatus.Completed or DispatcherOperationStatus.Aborted))
            {
                return;
            }

            _terminalHandlers = status == DispatcherOperationStatus.Completed ? Completed : Aborted;
            _terminalCutoff = true;
        }

        /// <summary>Releases the temporary snapshot to its sole terminal winner.</summary>
        /// <returns>The eligible multicast delegate.</returns>
        internal EventHandler? TakeTerminalHandlers()
        {
            var handlers = _terminalHandlers;
            _terminalHandlers = null;
            return handlers;
        }
    }
}
