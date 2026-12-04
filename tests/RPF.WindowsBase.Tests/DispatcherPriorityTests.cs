// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Checks priority order and inactive queue behavior.</summary>
public sealed class DispatcherPriorityTests
{
    /// <summary>Runs higher priorities first and retains inactive operations until shutdown.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PumpOrdersPrioritiesAndRetainsInactiveWork()
    {
        var dispatcher = new Dispatcher();
        var log = new List<DispatcherPriority>();
        foreach (var priority in Enum.GetValues<DispatcherPriority>())
        {
            if (priority != DispatcherPriority.Invalid)
            {
                _ = dispatcher.BeginInvoke(() => log.Add(priority), priority);
            }
        }

        dispatcher.Pump();
        dispatcher.Pump();
        dispatcher.InvokeShutdown();
        await Assert.That(log).IsEquivalentTo(
            [
                DispatcherPriority.Send, DispatcherPriority.Normal, DispatcherPriority.DataBind,
                DispatcherPriority.Render, DispatcherPriority.Loaded, DispatcherPriority.Input,
                DispatcherPriority.Background, DispatcherPriority.ContextIdle,
                DispatcherPriority.ApplicationIdle, DispatcherPriority.SystemIdle,
            ],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Rejects priorities outside the native active and inactive range.</summary>
    /// <param name="priority">The invalid priority.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(DispatcherPriority.Invalid)]
    [Arguments((DispatcherPriority)42)]
    public async Task BeginInvokeRejectsInvalidPriority(DispatcherPriority priority)
    {
        var dispatcher = new Dispatcher();
        await Assert.That(() => dispatcher.BeginInvoke(static () => { }, priority)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new DispatcherTimer(priority, dispatcher)).Throws<System.ComponentModel.InvalidEnumArgumentException>();
        await Assert.That(() => new DispatcherSequencer(dispatcher, priority)).Throws<ArgumentOutOfRangeException>();
    }
}
