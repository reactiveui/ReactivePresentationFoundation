// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace Microsoft.Win32;

/// <summary>Orders active recent-folder commits during a bounded, responsive identity wait.</summary>
/// <remarks>All methods run on the single GTK dispatcher. No work survives the owning modal call.</remarks>
internal sealed class GtkRecentLaunchCommit
{
    /// <summary>Bounds retained paths even when applications open dialogs reentrantly.</summary>
    internal const int MaximumPendingFolders = 64;

    /// <summary>Bounds optional identity preparation after the first accepted selection.</summary>
    internal static readonly TimeSpan IdentityWait = TimeSpan.FromMilliseconds(250);

    /// <summary>The only dispatcher allowed to register GTK history.</summary>
    private readonly Thread _thread = Thread.CurrentThread;

    /// <summary>The single background identity reader.</summary>
    private readonly GtkRecentLaunchPreparation _preparation;

    /// <summary>The synchronous owner-thread registration operation.</summary>
    private readonly Action<string[], string[]?> _register;

    /// <summary>The monotonic clock, replaceable in deterministic tests.</summary>
    private readonly TimeProvider _time;

    /// <summary>Accepted selections in their original acceptance order.</summary>
    private readonly LinkedList<Ticket> _pending = [];

    /// <summary>The number of retained paths.</summary>
    private int _pendingFolders;

    /// <summary>Stops further waits after this reader exceeded the time or capacity bound.</summary>
    private bool _fallback;

    /// <summary>The identity attempt whose fallback decision is cached.</summary>
    private long _attempt;

    /// <summary>The latest acceptance order identifier.</summary>
    private long _sequence;

    /// <summary>An overflow acceptance owned by its active <see cref="Begin"/> call.</summary>
    private Ticket? _reservation;

    /// <summary>Initializes a new instance of the <see cref="GtkRecentLaunchCommit"/> class.</summary>
    /// <param name="preparation">The nonblocking identity reader.</param>
    /// <param name="register">Registers a selection once on the GTK thread.</param>
    /// <param name="time">The optional monotonic clock.</param>
    internal GtkRecentLaunchCommit(GtkRecentLaunchPreparation preparation, Action<string[], string[]?> register, TimeProvider? time = null)
    {
        _preparation = preparation;
        _register = register;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Starts one acceptance transaction, flushing older work before exceeding capacity.</summary>
    /// <param name="names">The accepted folder paths.</param>
    /// <param name="isCancelled">Checks owner closure and dispatcher shutdown without blocking.</param>
    /// <returns>The ticket completed by this call or a later modal poll.</returns>
    internal Ticket Begin(string[] names, Func<bool> isCancelled)
    {
        VerifyAccess();
        CompleteReservation();
        RemoveCancelled();
        var state = _preparation.GetState();
        if (_attempt != state.Attempt)
        {
            _attempt = state.Attempt;
            _fallback = false;
        }

        if (names.Length == 0 || isCancelled())
        {
            Poll();
            return new([], isCancelled, 0, _attempt, 0) { IsCompleted = true, IsCommitted = names.Length == 0 && !isCancelled() };
        }

        _sequence = unchecked(_sequence + 1);
        var ticket = new Ticket((string[])names.Clone(), isCancelled, _time.GetTimestamp(), _attempt, _sequence);
        if (names.Length > MaximumPendingFolders - _pendingFolders)
        {
            _reservation = ticket;
            try
            {
                CompleteReservation();
            }
            finally
            {
                if (ReferenceEquals(_reservation, ticket))
                {
                    _reservation = null;
                }
            }

            return ticket;
        }

        ticket.Node = _pending.AddLast(ticket);
        _pendingFolders += names.Length;
        Poll();
        return ticket;
    }

    /// <summary>Completes ready work in FIFO order without waiting or calling GTK from a worker.</summary>
    internal void Poll()
    {
        VerifyAccess();
        Drain(null);
    }

    /// <summary>Detaches a cancelled or unwinding modal call without leaving delayed writes.</summary>
    /// <param name="ticket">The acceptance transaction.</param>
    internal void Cancel(Ticket ticket)
    {
        VerifyAccess();
        if (ticket.Node is not { } node)
        {
            return;
        }

        _pending.Remove(node);
        _pendingFolders -= ticket.Names.Length;
        ticket.Node = null;
        ticket.IsCompleted = true;
    }

    /// <summary>Settles an active overflow acceptance before a reentrant acceptance can overtake it.</summary>
    private void CompleteReservation()
    {
        var reservation = _reservation;
        if (reservation is null)
        {
            return;
        }

        _fallback = true;
        if (_pending.Last is { } boundary)
        {
            Drain(boundary.Value);
        }

        if (!ReferenceEquals(_reservation, reservation))
        {
            return;
        }

        _reservation = null;
        reservation.IsCompleted = true;
        Complete(reservation, _preparation.GetState().Prefix);
    }

    /// <summary>Settles eligible tickets in order, refreshing identity after each callback.</summary>
    /// <param name="boundary">The last ticket to settle immediately for a capacity fallback, or null for normal polling.</param>
    private void Drain(Ticket? boundary)
    {
        ExceptionDispatchInfo? failure = null;
        while (TryTakeEligible(boundary, out var ticket, out var prefix))
        {
            try
            {
                Complete(ticket!, prefix);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
    }

    /// <summary>Detaches the next eligible ticket using the latest identity state.</summary>
    /// <param name="boundary">The optional capacity-flush boundary.</param>
    /// <param name="ticket">The detached ticket.</param>
    /// <param name="prefix">The identity to use for its registration.</param>
    /// <returns>Whether a ticket is ready.</returns>
    private bool TryTakeEligible(Ticket? boundary, out Ticket? ticket, out string[]? prefix)
    {
        RemoveCancelled();
        var state = _preparation.GetState();
        if (_attempt != state.Attempt)
        {
            _attempt = state.Attempt;
            _fallback = false;
        }

        ticket = _pending.First?.Value;
        prefix = state.Prefix;

        // Compare relative order across wraparound; live tickets cannot span half the sequence space.
        if (ticket is null || (boundary is not null && unchecked(ticket.Sequence - boundary.Sequence) > 0))
        {
            return false;
        }

        if (boundary is not null)
        {
            prefix = null;
        }
        else if (!CanSettle(ticket, state))
        {
            return false;
        }

        Cancel(ticket);
        return true;
    }

    /// <summary>Checks the head deadline without timing out a newer reader.</summary>
    /// <param name="ticket">The oldest pending acceptance.</param>
    /// <param name="state">The current reader state.</param>
    /// <returns>Whether the ticket can be registered now.</returns>
    private bool CanSettle(Ticket ticket, (string[]? Prefix, bool IsPending, long Attempt) state)
    {
        if (state.Prefix is not null || _fallback)
        {
            return true;
        }

        if (!state.IsPending)
        {
            _fallback = true;
            return true;
        }

        if (_time.GetElapsedTime(ticket.Started) < IdentityWait)
        {
            return false;
        }

        _fallback = ticket.Attempt == state.Attempt;
        return true;
    }

    /// <summary>Removes cancelled tickets before checking capacity or selecting a head.</summary>
    private void RemoveCancelled()
    {
        var node = _pending.First;
        while (node is not null)
        {
            var next = node.Next;
            if (node.Value.IsCancelled())
            {
                Cancel(node.Value);
            }

            node = next;
        }
    }

    /// <summary>Attempts one live registration without retaining it for a later rewrite.</summary>
    /// <param name="ticket">The detached acceptance transaction.</param>
    /// <param name="prefix">The settled identity or fallback.</param>
    private void Complete(Ticket ticket, string[]? prefix)
    {
        if (ticket.IsCancelled())
        {
            return;
        }

        _register(ticket.Names, prefix);
        ticket.IsCommitted = true;
    }

    /// <summary>Rejects a different dispatcher thread before any history registration.</summary>
    private void VerifyAccess()
    {
        if (_thread == Thread.CurrentThread)
        {
            return;
        }

        throw new InvalidOperationException("GTK recent history must share the file-dialog UI thread.");
    }

    /// <summary>Tracks one active modal call without retaining it after completion.</summary>
    /// <param name="names">A snapshot of the accepted paths.</param>
    /// <param name="isCancelled">The owner's cancellation check.</param>
    /// <param name="started">The acceptance timestamp.</param>
    /// <param name="attempt">The identity attempt at acceptance.</param>
    /// <param name="sequence">The acceptance order identifier.</param>
    internal sealed class Ticket(string[] names, Func<bool> isCancelled, long started, long attempt, long sequence)
    {
        /// <summary>Gets the accepted paths.</summary>
        internal string[] Names { get; } = names;

        /// <summary>Gets the cancellation check.</summary>
        internal Func<bool> IsCancelled { get; } = isCancelled;

        /// <summary>Gets the acceptance timestamp.</summary>
        internal long Started { get; } = started;

        /// <summary>Gets the identity attempt at acceptance.</summary>
        internal long Attempt { get; } = attempt;

        /// <summary>Gets the acceptance order identifier.</summary>
        internal long Sequence { get; } = sequence;

        /// <summary>Gets or sets this ticket's pending queue node.</summary>
        internal LinkedListNode<Ticket>? Node { get; set; }

        /// <summary>Gets or sets whether this call can leave its modal wait.</summary>
        internal bool IsCompleted { get; set; }

        /// <summary>Gets or sets whether history registration was attempted before cancellation.</summary>
        internal bool IsCommitted { get; set; }
    }
}
