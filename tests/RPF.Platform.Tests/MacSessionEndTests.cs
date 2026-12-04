// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the rules that map the termination query of macOS to the session ending event, which need no Cocoa APIs.</summary>
public sealed class MacSessionEndTests
{
    /// <summary>The number of queries in the check that asks twice.</summary>
    private const int Twice = 2;

    /// <summary>A query that no power off announcement preceded is a logoff, and the application may terminate when no handler cancels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task QueryWithoutAnnouncementIsALogoff()
    {
        List<ReasonSessionEnding> reasons = [];
        MacSessionEndQuery query = new(reason =>
        {
            reasons.Add(reason);
            return true;
        });

        var reason = query.Answer(out var reply);

        await Assert.That(reason).IsEqualTo(ReasonSessionEnding.Logoff);
        await Assert.That(reply).IsEqualTo(MacSessionEndQuery.TerminateNow);
        await Assert.That(reasons.Count).IsEqualTo(1);
    }

    /// <summary>The power off notification that arrives first makes the query a shutdown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnnouncedPowerOffIsAShutdown()
    {
        MacSessionEndQuery query = new(static _ => true);
        query.NotePowerOff();
        var announced = query.PowerOffAnnounced;

        var reason = query.Answer(out _);

        await Assert.That(announced).IsTrue();
        await Assert.That(reason).IsEqualTo(ReasonSessionEnding.Shutdown);
    }

    /// <summary>A handler that cancels makes the query answer cancel, and the next query needs a new announcement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CanceledQueryAnswersCancelAndForgetsTheAnnouncement()
    {
        List<ReasonSessionEnding> reasons = [];
        MacSessionEndQuery query = new(reason =>
        {
            reasons.Add(reason);
            return false;
        });
        query.NotePowerOff();

        _ = query.Answer(out var first);
        var afterwards = query.PowerOffAnnounced;
        _ = query.Answer(out _);

        await Assert.That(first).IsEqualTo(MacSessionEndQuery.TerminateCancel);
        await Assert.That(afterwards).IsFalse();
        await Assert.That(reasons.Count).IsEqualTo(Twice);
        await Assert.That(reasons[0]).IsEqualTo(ReasonSessionEnding.Shutdown);
        await Assert.That(reasons[1]).IsEqualTo(ReasonSessionEnding.Logoff);
    }
}
