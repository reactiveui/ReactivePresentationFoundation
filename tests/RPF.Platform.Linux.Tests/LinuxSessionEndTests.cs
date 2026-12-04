// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using TUnit.Core.Enums;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies how the login manager and the session manager of a Linux desktop reach <c>Application.SessionEnding</c>.</summary>
public sealed class LinuxSessionEndTests
{
    /// <summary>The name that the checks give the application.</summary>
    private const string Who = "rpf-checks";

    /// <summary>The identifier of the application that the checks use.</summary>
    private const string ApplicationId = "rpf-checks.desktop";

    /// <summary>The startup identifier of the checks.</summary>
    private const string StartupId = "startup-1";

    /// <summary>The message of a bus that cannot be reached.</summary>
    private const string NoBus = "No bus.";

    /// <summary>The time in milliseconds between two looks at a condition.</summary>
    private const int PollMilliseconds = 10;

    /// <summary>The number of times the event is raised in the checks that raise it twice.</summary>
    private const int Twice = 2;

    /// <summary>The number of times the event is raised in the checks that raise it three times.</summary>
    private const int ThreeTimes = 3;

    /// <summary>How long a check waits for the bus.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(15);

    /// <summary>A query before any announcement is a logoff, and a canceled query is asked again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryIsALogoffAndACanceledQueryIsAskedAgain()
    {
        List<ReasonSessionEnding> reasons = [];
        var allow = false;
        LinuxSessionEndCoordinator coordinator = new(reason =>
        {
            reasons.Add(reason);
            return allow;
        });

        var first = coordinator.QueryEndSession();
        allow = true;
        var second = coordinator.QueryEndSession();
        var third = coordinator.QueryEndSession();

        await Assert.That(first).IsFalse();
        await Assert.That(second).IsTrue();
        await Assert.That(third).IsTrue();
        await Assert.That(reasons.Count).IsEqualTo(Twice);
        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Logoff);
    }

    /// <summary>A shutdown announced first makes the query a shutdown, and the event is raised once for the two.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownAndQueryRaiseTheEventOnce()
    {
        List<ReasonSessionEnding> reasons = [];
        LinuxSessionEndCoordinator coordinator = new(reason =>
        {
            reasons.Add(reason);
            return true;
        });

        _ = coordinator.PrepareForShutdown(true);
        _ = coordinator.QueryEndSession();
        _ = coordinator.PrepareForShutdown(true);

        await Assert.That(reasons.Count).IsEqualTo(1);
        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Shutdown);
    }

    /// <summary>A query that was answered keeps a later shutdown announcement from raising the event again, and a canceled shutdown starts over.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanceledShutdownAndCancelEndSessionStartOver()
    {
        List<ReasonSessionEnding> reasons = [];
        LinuxSessionEndCoordinator coordinator = new(reason =>
        {
            reasons.Add(reason);
            return true;
        });

        _ = coordinator.QueryEndSession();
        _ = coordinator.PrepareForShutdown(true);
        _ = coordinator.PrepareForShutdown(false);
        _ = coordinator.PrepareForShutdown(true);
        coordinator.CancelEndSession();
        _ = coordinator.QueryEndSession();

        await Assert.That(reasons.Count).IsEqualTo(ThreeTimes);
        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Logoff);
        await Assert.That(reasons[1]).IsEqualTo(ReasonSessionEnding.Shutdown);
        await Assert.That(reasons[Twice]).IsEqualTo(ReasonSessionEnding.Logoff);
    }

    /// <summary>The login manager is asked for a delay inhibitor, the shutdown raises the event, and the inhibitor is let go of afterwards.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task LoginManagerShutdownRaisesTheEventAndReleasesTheInhibitor()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var fakes = await LinuxSessionEndFakes.StartAsync(daemon.Address, login: true, session: false);
        List<ReasonSessionEnding> reasons = [];
        using var watcher = Create(daemon, reasons, true);
        watcher.Start();
        await watcher.Completion.WaitAsync(Deadline);

        await Assert.That(watcher.HoldsInhibitor).IsTrue();
        await Assert.That(fakes.Inhibits.Count).IsEqualTo(1);
        await Assert.That(fakes.Inhibits[0]).IsEqualTo($"shutdown|{Who}|{LinuxSessionEndMessages.InhibitReason}|delay");

        fakes.SendPrepareForShutdown(true);
        await WaitUntilAsync(() => reasons.Count == 1 && !watcher.HoldsInhibitor);
        var read = await fakes.InhibitorPipe.ReadAsync(new byte[1]).AsTask().WaitAsync(Deadline);

        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Shutdown);
        await Assert.That(read).IsEqualTo(0);
    }

    /// <summary>A shutdown that was canceled takes the inhibitor again, and the next shutdown raises the event again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task CanceledShutdownTakesTheInhibitorAgain()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var fakes = await LinuxSessionEndFakes.StartAsync(daemon.Address, login: true, session: false);
        List<ReasonSessionEnding> reasons = [];
        using var watcher = Create(daemon, reasons, true);
        watcher.Start();
        await watcher.Completion.WaitAsync(Deadline);

        fakes.SendPrepareForShutdown(true);
        await WaitUntilAsync(() => reasons.Count == 1 && !watcher.HoldsInhibitor);
        fakes.SendPrepareForShutdown(false);
        await WaitUntilAsync(() => watcher.HoldsInhibitor);
        fakes.SendPrepareForShutdown(true);
        await WaitUntilAsync(() => reasons.Count == Twice && !watcher.HoldsInhibitor);

        await Assert.That(fakes.Inhibits.Count).IsEqualTo(Twice);
    }

    /// <summary>The application joins the session manager, and the answer to a query tells it whether a handler canceled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task SessionManagerQueryIsAnsweredAndCancelIsReported()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var fakes = await LinuxSessionEndFakes.StartAsync(daemon.Address, login: false, session: true);
        List<ReasonSessionEnding> reasons = [];
        var allow = false;
        using var watcher = Create(daemon, reasons, () => allow);
        watcher.Start();
        await watcher.Completion.WaitAsync(Deadline);

        await Assert.That(fakes.Registrations.Count).IsEqualTo(Twice);
        await Assert.That(fakes.Registrations[0]).IsEqualTo(ApplicationId);
        await Assert.That(fakes.Registrations[1]).IsEqualTo(StartupId);
        await Assert.That(watcher.ClientPath).IsEqualTo(LinuxSessionEndFakes.ClientPath);

        fakes.SendClientSignal(LinuxSessionEndMessages.QueryEndSession, true);
        await WaitUntilAsync(() => fakes.Responses.Count == 1);
        allow = true;
        fakes.SendClientSignal(LinuxSessionEndMessages.QueryEndSession, true);
        await WaitUntilAsync(() => fakes.Responses.Count == Twice);
        fakes.SendClientSignal(LinuxSessionEndMessages.EndSession, true);
        await WaitUntilAsync(() => fakes.Responses.Count == ThreeTimes);

        await Assert.That(fakes.Responses[0].Ready).IsFalse();
        await Assert.That(fakes.Responses[0].Reason).IsEqualTo(LinuxSessionEndMessages.CancelReason);
        await Assert.That(fakes.Responses[1].Ready).IsTrue();
        await Assert.That(fakes.Responses[Twice].Ready).IsTrue();
        await Assert.That(reasons.Count).IsEqualTo(Twice);
        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Logoff);
    }

    /// <summary>The application leaves the session manager when the watcher is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task DisposeUnregistersTheClient()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var fakes = await LinuxSessionEndFakes.StartAsync(daemon.Address, login: false, session: true);
        List<ReasonSessionEnding> reasons = [];
        var watcher = Create(daemon, reasons, true);
        watcher.Start();
        await watcher.Completion.WaitAsync(Deadline);
        watcher.Dispose();
        await WaitUntilAsync(() => fakes.Unregistrations.Count == 1);

        await Assert.That(fakes.Unregistrations[0]).IsEqualTo(LinuxSessionEndFakes.ClientPath);
    }

    /// <summary>When both managers report the same end of the session the application is told once, as a shutdown if the login manager spoke first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task BothManagersRaiseTheEventOnce()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        using var fakes = await LinuxSessionEndFakes.StartAsync(daemon.Address, login: true, session: true);
        List<ReasonSessionEnding> reasons = [];
        using var watcher = Create(daemon, reasons, true);
        watcher.Start();
        await watcher.Completion.WaitAsync(Deadline);

        fakes.SendPrepareForShutdown(true);
        await WaitUntilAsync(() => reasons.Count == 1 && !watcher.HoldsInhibitor);
        fakes.SendClientSignal(LinuxSessionEndMessages.QueryEndSession, true);
        await WaitUntilAsync(() => fakes.Responses.Count == 1);

        await Assert.That(reasons.Count).IsEqualTo(1);
        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Shutdown);
        await Assert.That(fakes.Responses[0].Ready).IsTrue();
    }

    /// <summary>A desktop with neither service, or with no bus, leaves the watcher idle and the application untouched.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task MissingServicesAndBusesAreLeftOut()
    {
        using var daemon = await PrivateBusDaemon.StartAsync();
        List<ReasonSessionEnding> reasons = [];
        using var bare = Create(daemon, reasons, true);
        bare.Start();
        await bare.Completion.WaitAsync(Deadline);

        using LinuxSessionEndWatcher broken = new(
            Who,
            ApplicationId,
            StartupId,
            static _ => throw new InvalidOperationException(NoBus),
            static _ => throw new InvalidOperationException(NoBus),
            new(static _ => true));
        broken.Start();
        await broken.Completion.WaitAsync(Deadline);

        await Assert.That(bare.HoldsInhibitor).IsFalse();
        await Assert.That(bare.ClientPath).IsNull();
        await Assert.That(broken.HoldsInhibitor).IsFalse();
        await Assert.That(reasons.Count).IsEqualTo(0);
    }

    /// <summary>The backend listens while the application has a handler and stops when the last handler is removed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackendListensOnlyWhileWanted()
    {
        var created = 0;
        using LinuxSessionEndingBackend backend = new(() =>
        {
            created++;
            return new(
                Who,
                ApplicationId,
                StartupId,
                static _ => throw new InvalidOperationException(NoBus),
                static _ => throw new InvalidOperationException(NoBus),
                new(static _ => true));
        });

        backend.Listen(true);
        backend.Listen(true);
        var listening = backend.Watcher is not null;
        backend.Listen(false);

        await Assert.That(listening).IsTrue();
        await Assert.That(backend.Watcher).IsNull();
        await Assert.That(created).IsEqualTo(1);
    }

    /// <summary>Waits until a condition holds.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The asynchronous wait.</returns>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(PollMilliseconds));
        var started = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(started) > Deadline)
            {
                throw new TimeoutException("The condition did not hold in time.");
            }

            _ = await timer.WaitForNextTickAsync();
        }
    }

    /// <summary>Creates a watcher whose application answers with a fixed answer.</summary>
    /// <param name="daemon">The private bus that serves as both buses.</param>
    /// <param name="reasons">Receives the reasons the application is told.</param>
    /// <param name="allow">The answer.</param>
    /// <returns>The watcher.</returns>
    private static LinuxSessionEndWatcher Create(PrivateBusDaemon daemon, List<ReasonSessionEnding> reasons, bool allow) => Create(daemon, reasons, () => allow);

    /// <summary>Creates a watcher whose application answers as a function says.</summary>
    /// <param name="daemon">The private bus that serves as both buses.</param>
    /// <param name="reasons">Receives the reasons the application is told.</param>
    /// <param name="allow">Tells the answer.</param>
    /// <returns>The watcher.</returns>
    private static LinuxSessionEndWatcher Create(PrivateBusDaemon daemon, List<ReasonSessionEnding> reasons, Func<bool> allow) => new(
        Who,
        ApplicationId,
        StartupId,
        token => OwnedBus.ConnectAsync(daemon.Address, token),
        token => OwnedBus.ConnectAsync(daemon.Address, token),
        new(reason =>
        {
            reasons.Add(reason);
            return allow();
        }));
}
