// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks bounded, ordered recent-history settlement without filesystem or native timing.</summary>
public sealed class GtkRecentLaunchCommitTests
{
    /// <summary>The oldest accepted path.</summary>
    private const string First = "/first";

    /// <summary>The next accepted path.</summary>
    private const string Second = "/second";

    /// <summary>The reentrant accepted path.</summary>
    private const string Third = "/third";

    /// <summary>A single accepted test path.</summary>
    private const string Folder = "/folder";

    /// <summary>The label used when launch identity is unavailable.</summary>
    private const string Fallback = "fallback";

    /// <summary>The expected ordered fallback and successful retry.</summary>
    private const string RetryWrites = "/first:fallback,/second:/app";

    /// <summary>The expected order of three accepted selections.</summary>
    private const string OrderedWrites = "/first,/second,/third";

    /// <summary>A modal poll uses identity completed after acceptance, on the original owner thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletionBeforeDeadlineRegistersOnceOnOwner()
    {
        var writes = new List<string>();
        var threads = new List<int>();
        var ownerThread = 0;
        var pendingBeforeRead = false;
        var committed = false;
        Run(time =>
        {
            ownerThread = Environment.CurrentManagedThreadId;
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/usr/bin/dotnet", "/app.dll"], work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, prefix) =>
                {
                    writes.Add($"{names[0]}:{prefix![1]}");
                    threads.Add(Environment.CurrentManagedThreadId);
                },
                time);
            var names = new[] { Folder };
            var ticket = commit.Begin(names, static () => false);
            pendingBeforeRead = !ticket.IsCompleted && writes.Count == 0;
            names[0] = "/changed";
            read!();
            commit.Poll();
            commit.Poll();
            commit.Cancel(ticket);
            committed = ticket.IsCommitted;
        });
        await Assert.That(pendingBeforeRead).IsTrue();
        await Assert.That(committed).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/folder:/app.dll");
        await Assert.That(threads.Count).IsEqualTo(1);
        await Assert.That(threads[0]).IsEqualTo(ownerThread);
    }

    /// <summary>A stalled reader settles once at the deadline and never rewrites that registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TimeoutUsesFallbackWithoutLateRewrite()
    {
        var writes = new List<string>();
        var pendingBeforeDeadline = false;
        var settledAtDeadline = false;
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (names, prefix) => writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}"), time);
            var ticket = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait - TimeSpan.FromTicks(1));
            commit.Poll();
            pendingBeforeDeadline = !ticket.IsCompleted;
            time.Advance(TimeSpan.FromTicks(1));
            commit.Poll();
            settledAtDeadline = ticket.IsCommitted;
            _ = commit.Begin([Second], static () => false);
            read!();
            commit.Poll();
            _ = commit.Begin([Third], static () => false);
        });
        await Assert.That(pendingBeforeDeadline).IsTrue();
        await Assert.That(settledAtDeadline).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first:fallback,/second:fallback,/third:/app");
    }

    /// <summary>Nested acceptances settle in acceptance order and each path is recorded only once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantAcceptancesPreserveFifoOrder()
    {
        var writes = new List<string>();
        var bothCommitted = false;
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work => read = work);
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    _ = commit!.Begin([Third], static () => false);
                },
                time);
            var first = commit.Begin([First], static () => false);
            var second = commit.Begin([Second], static () => false);
            read!();
            commit.Poll();
            commit.Poll();
            bothCommitted = first.IsCommitted && second.IsCommitted;
        });
        await Assert.That(bothCommitted).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo(OrderedWrites);
    }

    /// <summary>Owner cancellation and a modal unwind remove pending work before identity completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledAndUnwoundCallsLeaveNoDelayedWrites()
    {
        var writes = new List<string>();
        var cancelled = false;
        var completedWithoutCommit = false;
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (names, _) => writes.Add(names[0]), time);
            var first = commit.Begin(["/cancelled"], () => cancelled);
            var second = commit.Begin(["/unwound"], static () => false);
            commit.Cancel(second);
            cancelled = true;
            commit.Poll();
            read!();
            commit.Poll();
            completedWithoutCommit = first.IsCompleted && !first.IsCommitted && second.IsCompleted && !second.IsCommitted;
        });
        await Assert.That(completedWithoutCommit).IsTrue();
        await Assert.That(writes.Count).IsEqualTo(0);
    }

    /// <summary>Capacity exhaustion flushes older work in order and handles oversized batches immediately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapacityUsesFallbackWithoutDroppingFolders()
    {
        const int ExtraFolders = 2;
        var writes = new List<string>();
        var settled = false;
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (names, _) => writes.AddRange(names), time);
            var names = new string[GtkRecentLaunchCommit.MaximumPendingFolders];
            for (var index = 0; index < names.Length; index++)
            {
                names[index] = $"/{index}";
            }

            var first = commit.Begin(names, static () => false);
            var second = commit.Begin(["/overflow"], static () => false);
            var largeNames = new string[GtkRecentLaunchCommit.MaximumPendingFolders + 1];
            Array.Fill(largeNames, "/large");
            var large = commit.Begin(largeNames, static () => false);
            settled = first.IsCommitted && second.IsCommitted && large.IsCommitted;
        });
        await Assert.That(settled).IsTrue();
        await Assert.That(writes.Count).IsEqualTo((GtkRecentLaunchCommit.MaximumPendingFolders * ExtraFolders) + ExtraFolders);
        await Assert.That(writes[0]).IsEqualTo("/0");
        await Assert.That(writes[GtkRecentLaunchCommit.MaximumPendingFolders]).IsEqualTo("/overflow");
        await Assert.That(writes[^1]).IsEqualTo("/large");
    }

    /// <summary>A nested acceptance cannot overtake the acceptance that triggered a capacity flush.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapacityFlushPreservesReentrantAcceptanceOrder()
    {
        var writes = new List<string>();
        var overflow = new[] { Second };
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    overflow[0] = "/changed";
                    _ = commit!.Begin([Third], static () => false);
                },
                time);
            var full = new string[GtkRecentLaunchCommit.MaximumPendingFolders];
            Array.Fill(full, First);
            _ = commit.Begin(full, static () => false);
            _ = commit.Begin(overflow, static () => false);
        });
        await Assert.That(string.Join(',', writes)).IsEqualTo(OrderedWrites);
    }

    /// <summary>An already-ready selection cannot be overtaken during a later acceptance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadyAcceptancePreservesReentrantOrder()
    {
        var writes = new List<string>();
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work => read = work);
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    _ = commit!.Begin([Third], static () => false);
                },
                time);
            _ = commit.Begin([First], static () => false);
            read!();
            _ = commit.Begin([Second], static () => false);
        });
        await Assert.That(string.Join(',', writes)).IsEqualTo(OrderedWrites);
    }

    /// <summary>A cancelled capacity reservation is not registered when a callback reenters.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledCapacityReservationDoesNotRegister()
    {
        var writes = new List<string>();
        var cancelled = false;
        var committed = true;
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    cancelled = true;
                    _ = commit!.Begin([Third], static () => false);
                },
                time);
            var full = new string[GtkRecentLaunchCommit.MaximumPendingFolders];
            Array.Fill(full, First);
            _ = commit.Begin(full, static () => false);
            var reservation = commit.Begin([Second], () => cancelled);
            committed = reservation.IsCommitted;
        });
        await Assert.That(committed).IsFalse();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first,/third");
    }

    /// <summary>Reentrant capacity settlement drains all older selections before the reserved selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CapacityReservationFollowsAllOlderSelections()
    {
        const string Fourth = "/fourth";
        const int Batches = 2;
        var writes = new List<string>();
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    _ = commit!.Begin([Fourth], static () => false);
                },
                time);
            var first = new string[GtkRecentLaunchCommit.MaximumPendingFolders / Batches];
            var second = new string[first.Length];
            Array.Fill(first, First);
            Array.Fill(second, Second);
            _ = commit.Begin(first, static () => false);
            _ = commit.Begin(second, static () => false);
            _ = commit.Begin([Third], static () => false);
        });
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first,/second,/third,/fourth");
    }

    /// <summary>Cancellation of the flush boundary does not let the reservation overtake older live selections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledCapacityBoundaryDoesNotSkipOlderSelections()
    {
        const string Fourth = "/fourth";
        const int Parts = 3;
        var writes = new List<string>();
        var cancelled = false;
        var cancelledCommitted = true;
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    cancelled |= names[0] == First;
                },
                time);
            const int Size = GtkRecentLaunchCommit.MaximumPendingFolders / Parts;
            var first = new string[Size];
            var second = new string[Size];
            var boundary = new string[GtkRecentLaunchCommit.MaximumPendingFolders - Size - Size];
            Array.Fill(first, First);
            Array.Fill(second, Second);
            Array.Fill(boundary, Third);
            _ = commit.Begin(first, static () => false);
            _ = commit.Begin(second, static () => false);
            var removed = commit.Begin(boundary, () => cancelled);
            _ = commit.Begin([Fourth], static () => false);
            cancelledCommitted = removed.IsCommitted;
        });
        await Assert.That(cancelledCommitted).IsFalse();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first,/second,/fourth");
    }

    /// <summary>A reentrant acceptance follows all live selections when the capacity boundary is cancelled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledCapacityBoundaryPreservesReentrantOrder()
    {
        const string Fourth = "/fourth";
        const string Fifth = "/fifth";
        const int Parts = 3;
        const int Size = GtkRecentLaunchCommit.MaximumPendingFolders / Parts;
        var writes = new List<string>();
        var cancelled = false;
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    cancelled = true;
                    _ = commit!.Begin([Fifth], static () => false);
                },
                time);
            var first = new string[Size];
            var second = new string[Size];
            var boundary = new string[GtkRecentLaunchCommit.MaximumPendingFolders - Size - Size];
            Array.Fill(first, First);
            Array.Fill(second, Second);
            Array.Fill(boundary, Third);
            _ = commit.Begin(first, static () => false);
            _ = commit.Begin(second, static () => false);
            _ = commit.Begin(boundary, () => cancelled);
            _ = commit.Begin([Fourth], static () => false);
        });
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first,/second,/fourth,/fifth");
    }

    /// <summary>A failed capacity flush releases its reservation before another acceptance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedCapacityFlushReleasesReservation()
    {
        var writes = new List<string>();
        Exception? failure = null;
        Run(time =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], static _ => { });
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, prefix) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    throw new InvalidOperationException("registration failed");
                },
                time);
            var full = new string[GtkRecentLaunchCommit.MaximumPendingFolders];
            Array.Fill(full, First);
            _ = commit.Begin(full, static () => false);
            try
            {
                _ = commit.Begin([Second], static () => false);
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            _ = commit.Begin([Third], static () => false);
        });
        await Assert.That(failure).IsNotNull();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first,/third");
    }

    /// <summary>A reader started from registration resets the previous attempt's fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationCanStartAnotherIdentityAttempt()
    {
        var writes = new List<string>();
        var retryPending = false;
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts == 1 ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, prefix) =>
                {
                    writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}");
                    if (names[0] != First)
                    {
                        return;
                    }

                    read!();
                    preparation.Start();
                },
                time);
            _ = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait);
            commit.Poll();
            var retry = commit.Begin([Second], static () => false);
            retryPending = !retry.IsCompleted;
            read!();
            commit.Poll();
        });
        await Assert.That(retryPending).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo(RetryWrites);
    }

    /// <summary>A failed identity read immediately settles every active acceptance with fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedIdentityDoesNotWaitForDeadline()
    {
        var fallback = false;
        var settled = false;
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => throw new IOException(), work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (_, prefix) => fallback = prefix is null, time);
            var ticket = commit.Begin([Folder], static () => false);
            read!();
            commit.Poll();
            settled = ticket.IsCommitted;
        });
        await Assert.That(fallback).IsTrue();
        await Assert.That(settled).IsTrue();
    }

    /// <summary>A later identity retry gets its own bounded wait after an earlier read failed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetryAfterFailedIdentityCanCompleteBeforeFallback()
    {
        var writes = new List<string>();
        var retryPending = false;
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts == 1 ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (names, prefix) => writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}"), time);
            _ = commit.Begin([First], static () => false);
            read!();
            commit.Poll();
            preparation.Start();
            var retry = commit.Begin([Second], static () => false);
            retryPending = !retry.IsCompleted;
            read!();
            commit.Poll();
        });
        await Assert.That(retryPending).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo(RetryWrites);
    }

    /// <summary>A new reader gets a bounded wait after a timed-out reader later fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetryAfterTimedOutIdentityCanCompleteBeforeFallback()
    {
        var writes = new List<string>();
        var retryPending = false;
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts == 1 ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (names, prefix) => writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}"), time);
            _ = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait);
            commit.Poll();
            read!();
            preparation.Start();
            var retry = commit.Begin([Second], static () => false);
            retryPending = !retry.IsCompleted;
            read!();
            commit.Poll();
        });
        await Assert.That(retryPending).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo(RetryWrites);
    }

    /// <summary>A nested retry keeps its own deadline when an older acceptance expires.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedRetryDoesNotInheritOlderDeadline()
    {
        var writes = new List<string>();
        var olderCompleted = false;
        var retryPending = false;
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts == 1 ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (names, prefix) => writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}"), time);
            var older = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait - TimeSpan.FromTicks(1));
            read!();
            preparation.Start();
            var retry = commit.Begin([Second], static () => false);
            time.Advance(TimeSpan.FromTicks(1));
            commit.Poll();
            olderCompleted = older.IsCommitted;
            retryPending = !retry.IsCompleted;
            read!();
            commit.Poll();
        });
        await Assert.That(olderCompleted).IsTrue();
        await Assert.That(retryPending).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo(RetryWrites);
    }

    /// <summary>An identity completed during older registration is used by the waiting retry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetryIdentityCompletesDuringOlderRegistration()
    {
        var writes = new List<string>();
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts == 1 ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, prefix) =>
                {
                    writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}");
                    if (names[0] != First)
                    {
                        return;
                    }

                    time.Advance(GtkRecentLaunchCommit.IdentityWait);
                    read!();
                },
                time);
            _ = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait - TimeSpan.FromTicks(1));
            read!();
            preparation.Start();
            _ = commit.Begin([Second], static () => false);
            time.Advance(TimeSpan.FromTicks(1));
            commit.Poll();
        });
        await Assert.That(string.Join(',', writes)).IsEqualTo(RetryWrites);
    }

    /// <summary>A reentrant new attempt cannot inherit an older callback's identity snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantAttemptUsesCurrentIdentity()
    {
        const int SuccessfulAttempt = 3;
        var writes = new List<string>();
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts < SuccessfulAttempt ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            GtkRecentLaunchCommit? commit = null;
            commit = new(
                preparation,
                (names, prefix) =>
                {
                    writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}");
                    if (names[0] != First)
                    {
                        return;
                    }

                    read!();
                    preparation.Start();
                    _ = commit!.Begin([Third], static () => false);
                },
                time);
            _ = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait - TimeSpan.FromTicks(1));
            read!();
            preparation.Start();
            _ = commit.Begin([Second], static () => false);
            time.Advance(TimeSpan.FromTicks(1));
            commit.Poll();
            read!();
            commit.Poll();
        });
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first:fallback,/second:/app,/third:/app");
    }

    /// <summary>A failed older registration leaves the newer retry available for settlement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OlderRegistrationFailureDoesNotDiscardRetry()
    {
        Exception? failure = null;
        var retryCommitted = false;
        var writes = new List<string>();
        Run(time =>
        {
            Action? read = null;
            var attempts = 0;
            var preparation = new GtkRecentLaunchPreparation(
                () =>
                {
                    attempts++;
                    return attempts == 1 ? null : ["/app"];
                },
                work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, prefix) =>
                {
                    if (names[0] == First)
                    {
                        throw new InvalidOperationException("older registration failed");
                    }

                    writes.Add($"{names[0]}:{prefix?[0] ?? Fallback}");
                },
                time);
            _ = commit.Begin([First], static () => false);
            time.Advance(GtkRecentLaunchCommit.IdentityWait - TimeSpan.FromTicks(1));
            read!();
            preparation.Start();
            var retry = commit.Begin([Second], static () => false);
            time.Advance(TimeSpan.FromTicks(1));
            try
            {
                commit.Poll();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            read!();
            commit.Poll();
            retryCommitted = retry.IsCommitted;
        });
        await Assert.That(failure).IsNotNull();
        await Assert.That(retryCommitted).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/second:/app");
    }

    /// <summary>One registration failure cannot strand another active modal acceptance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationFailureStillSettlesRemainingTickets()
    {
        var writes = new List<string>();
        Exception? failure = null;
        var secondCommitted = false;
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(
                preparation,
                (names, _) =>
                {
                    writes.Add(names[0]);
                    if (names[0] != First)
                    {
                        return;
                    }

                    throw new InvalidOperationException("registration failed");
                },
                time);
            _ = commit.Begin([First], static () => false);
            var second = commit.Begin([Second], static () => false);
            read!();
            try
            {
                commit.Poll();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception;
            }

            commit.Poll();
            secondCommitted = second.IsCommitted;
        });
        await Assert.That(failure).IsNotNull();
        await Assert.That(secondCommitted).IsTrue();
        await Assert.That(string.Join(',', writes)).IsEqualTo("/first,/second");
    }

    /// <summary>A different dispatcher thread is rejected before history can be registered.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OtherDispatcherThreadCannotRegisterHistory()
    {
        GtkRecentLaunchCommit? commit = null;
        var writes = 0;
        var owner = new Thread(() =>
        {
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"]);
            commit = new(preparation, (_, _) => writes++);
        });
        owner.Start();
        owner.Join();
        await Assert.That(() => commit!.Begin([Folder], static () => false)).Throws<InvalidOperationException>();
        await Assert.That(writes).IsEqualTo(0);
    }

    /// <summary>Shutdown cancellation detaches every outstanding ticket before a late completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownLeavesNoDelayedRegistration()
    {
        var writes = 0;
        var stopped = false;
        var settledWithoutCommit = false;
        Run(time =>
        {
            Action? read = null;
            var preparation = new GtkRecentLaunchPreparation(static () => ["/app"], work => read = work);
            preparation.Start();
            var commit = new GtkRecentLaunchCommit(preparation, (_, _) => writes++, time);
            var first = commit.Begin([First], () => stopped);
            var second = commit.Begin([Second], () => stopped);
            stopped = true;
            commit.Poll();
            read!();
            commit.Poll();
            var afterShutdown = commit.Begin([Third], () => stopped);
            settledWithoutCommit = first.IsCompleted && second.IsCompleted && afterShutdown.IsCompleted &&
                !first.IsCommitted && !second.IsCommitted && !afterShutdown.IsCommitted;
        });
        await Assert.That(settledWithoutCommit).IsTrue();
        await Assert.That(writes).IsEqualTo(0);
    }

    /// <summary>Runs an owner-thread scenario with a manually advanced monotonic clock.</summary>
    /// <param name="scenario">The synchronous acceptance scenario.</param>
    private static void Run(Action<ManualTime> scenario) => scenario(new());

    /// <summary>Advances only when a test explicitly reaches a timing boundary.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>The current monotonic timestamp.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Moves the monotonic clock forward.</summary>
        /// <param name="elapsed">The elapsed virtual duration.</param>
        internal void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }
}
