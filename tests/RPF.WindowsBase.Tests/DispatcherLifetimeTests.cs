// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks scoped dispatcher lifetime protection without changing queue processing.</summary>
public sealed class DispatcherLifetimeTests
{
    /// <summary>The maximum foreign-thread disposal scenario duration.</summary>
    private const int ForeignDisposalTimeoutSeconds = 3;

    /// <summary>Nested and repeated disposal cannot release another scope or cancel pending callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedScopesProtectShutdownAndPreserveQueueProcessing()
    {
        var dispatcher = new Dispatcher();
        using var outer = DispatcherLifetime.PreventShutdown(dispatcher);
        using var inner = DispatcherLifetime.PreventShutdown(dispatcher);
        var bothRejected = ShutdownIsRejected(dispatcher);
        inner.Dispose();
        inner.Dispose();
        var outerRejected = ShutdownIsRejected(dispatcher);
        var ran = false;
        var operation = dispatcher.BeginInvoke(() => ran = true);
        dispatcher.Pump();
        var completed = operation.Status;
        outer.Dispose();
        outer.Dispose();
        dispatcher.InvokeShutdown();
        var finished = dispatcher.HasShutdownFinished;
        await Assert.That(bothRejected).IsTrue();
        await Assert.That(outerRejected).IsTrue();
        await Assert.That(ran).IsTrue();
        await Assert.That(completed).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(finished).IsTrue();
    }

    /// <summary>Foreign-thread disposal leaves the scope available for its owner to release.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignDisposalDoesNotConsumeOwnerScope()
    {
        var dispatcher = new Dispatcher();
        using var scope = DispatcherLifetime.PreventShutdown(dispatcher);
        Exception? error = null;
        var worker = new Thread(() =>
        {
            try
            {
                scope.Dispose();
            }
            catch (Exception caught)
            {
                error = caught;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(ForeignDisposalTimeoutSeconds));
        var rejected = ShutdownIsRejected(dispatcher);
        scope.Dispose();
        dispatcher.InvokeShutdown();
        var finished = dispatcher.HasShutdownFinished;
        await Assert.That(joined).IsTrue();
        await Assert.That(error is InvalidOperationException).IsTrue();
        await Assert.That(rejected).IsTrue();
        await Assert.That(finished).IsTrue();
    }

    /// <summary>Rejected foreign acquisition cannot leave an unreleasable shutdown guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignAcquisitionDoesNotPreventOwnerShutdown()
    {
        var dispatcher = new Dispatcher();
        Exception? error = null;
        var worker = new Thread(() =>
        {
            try
            {
                using var scope = DispatcherLifetime.PreventShutdown(dispatcher);
            }
            catch (Exception caught)
            {
                error = caught;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(ForeignDisposalTimeoutSeconds));
        dispatcher.InvokeShutdown();
        var finished = dispatcher.HasShutdownFinished;
        await Assert.That(joined).IsTrue();
        await Assert.That(error is InvalidOperationException).IsTrue();
        await Assert.That(finished).IsTrue();
    }

    /// <summary>A stopped dispatcher cannot acquire a scope that would imply a live lifetime.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StoppedDispatcherRejectsNewScope()
    {
        var dispatcher = new Dispatcher();
        dispatcher.InvokeShutdown();
        var rejected = false;
        try
        {
            using var scope = DispatcherLifetime.PreventShutdown(dispatcher);
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        await Assert.That(rejected).IsTrue();
    }

    /// <summary>A shutdown-started handler cannot open a new guarded native operation reentrantly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartingShutdownRejectsReentrantScope()
    {
        var dispatcher = new Dispatcher();
        var rejected = false;
        dispatcher.ShutdownStarted += (_, _) =>
        {
            try
            {
                using var scope = DispatcherLifetime.PreventShutdown(dispatcher);
            }
            catch (InvalidOperationException)
            {
                rejected = true;
            }
        };

        dispatcher.InvokeShutdown();
        await Assert.That(rejected).IsTrue();
        await Assert.That(dispatcher.HasShutdownFinished).IsTrue();
    }

    /// <summary>Attempts shutdown while recording whether live owner work prevents it.</summary>
    /// <param name="dispatcher">The protected dispatcher.</param>
    /// <returns>Whether shutdown was rejected before commitment.</returns>
    private static bool ShutdownIsRejected(Dispatcher dispatcher)
    {
        try
        {
            dispatcher.InvokeShutdown();
            return false;
        }
        catch (InvalidOperationException)
        {
            return !dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished;
        }
    }
}
