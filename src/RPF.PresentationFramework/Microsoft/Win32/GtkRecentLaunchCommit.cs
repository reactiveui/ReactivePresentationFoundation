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

    /// <summary>The first outstanding acceptance timestamp.</summary>
    private long _started;

    /// <summary>Stops further waits after this reader exceeded the time or capacity bound.</summary>
    private bool _fallback;

    /// <summary>The identity attempt whose fallback decision is cached.</summary>
    private long _attempt;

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
        Poll();
        if (names.Length == 0 || isCancelled())
        {
            return new([], isCancelled) { IsCompleted = true, IsCommitted = names.Length == 0 && !isCancelled() };
        }

        if (names.Length > MaximumPendingFolders - _pendingFolders)
        {
            _fallback = true;
            Flush(null);
        }

        var ticket = new Ticket((string[])names.Clone(), isCancelled);
        if (names.Length > MaximumPendingFolders)
        {
            ticket.IsCompleted = true;
            Complete(ticket, _preparation.GetState().Prefix);
            return ticket;
        }

        if (_pending.Count == 0)
        {
            _started = _time.GetTimestamp();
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

        var state = _preparation.GetState();
        if (_attempt != state.Attempt)
        {
            _attempt = state.Attempt;
            _fallback = false;
        }

        if (_pending.Count == 0)
        {
            return;
        }

        if (state.Prefix is null && state.IsPending && !_fallback && _time.GetElapsedTime(_started) < IdentityWait)
        {
            return;
        }

        _fallback |= state.Prefix is null;
        Flush(state.Prefix);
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

    /// <summary>Registers each live selection once, detaching it before any native reentry.</summary>
    /// <param name="prefix">The completed identity or the final fallback decision.</param>
    private void Flush(string[]? prefix)
    {
        ExceptionDispatchInfo? failure = null;
        while (_pending.First is { } node)
        {
            var ticket = node.Value;
            Cancel(ticket);
            try
            {
                Complete(ticket, prefix);
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        failure?.Throw();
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
    internal sealed class Ticket(string[] names, Func<bool> isCancelled)
    {
        /// <summary>Gets the accepted paths.</summary>
        internal string[] Names { get; } = names;

        /// <summary>Gets the cancellation check.</summary>
        internal Func<bool> IsCancelled { get; } = isCancelled;

        /// <summary>Gets or sets this ticket's pending queue node.</summary>
        internal LinkedListNode<Ticket>? Node { get; set; }

        /// <summary>Gets or sets whether this call can leave its modal wait.</summary>
        internal bool IsCompleted { get; set; }

        /// <summary>Gets or sets whether history registration was attempted before cancellation.</summary>
        internal bool IsCommitted { get; set; }
    }
}
